using System.Security.Claims;
using System.Collections.Generic;
using System.Text;
using SofyFlix.Auth.API.Services.Interfaces;
using AutoMapper;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using SofyFlix.Data;
using SofyFlix.Data.Context;
using SofyFlix.Data.Models;
using SofyFlix.Domain.DTOs;
using SofyFlix.Domain.DTOs.Response;
using static BCrypt.Net.BCrypt;

namespace SofyFlix.Auth.API.Services.Classes;

public class AccountService : IAccountService
{
    private readonly AuthDbContext _context;
    private readonly IMapper _mapper;
    private readonly IWebHostEnvironment _env;
    private readonly ITokenService _tokenService;
    private readonly IRealtimeBridge _realtime;

    public AccountService(AuthDbContext context, IMapper mapper, IWebHostEnvironment env, 
        ITokenService tokenService, IRealtimeBridge realtime)
    {
        _context = context;
        _mapper = mapper;
        _env = env;
        _tokenService = tokenService;
        _realtime = realtime;
    }

    public async Task<Result> RegisterAsync(RegisterRequestDTO request)
    {
        // Используем транзакцию для обеспечения атомарности операций
        using var transaction = await _context.Database.BeginTransactionAsync();
        
        try
        {
            // Проверяем, существует ли пользователь с таким email
            var existingUser = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == request.Email);
                
            if (existingUser != null)
                return Result.Error("Пользователь с таким Email уже существует");

            // Проверяем, существует ли пользователь с таким именем пользователя
            var existingUsername = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Username == request.Username);
                
            if (existingUsername != null)
                return Result.Error("Пользователь с таким именем уже существует");

            // Упрощенная валидация пароля
            if (request.Password != request.ConfirmPassword)
                return Result.Error("Пароли не совпадают");
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 4)
                return Result.Error("Пароль должен быть не менее 4 символов");
            
            // Маппинг DTO в сущность User
            var user = _mapper.Map<User>(request);
            
            // Хешируем пароль
            user.Password = HashPassword(user.Password);
            user.IsConfirmed = true; // Автоматически подтверждаем email
            user.CreatedAt = DateTime.UtcNow;

            // Находим или создаем роль пользователя по умолчанию
            // Используем FirstOrDefaultAsync с AsNoTracking для оптимизации
            var defaultRole = await _context.Roles
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Name == "User");
                
            if (defaultRole == null)
            {
                // Создаем роль, если она не существует
                defaultRole = new Role { 
                    Id = Guid.NewGuid().ToString(),
                    Name = "User",
                    CreatedAt = DateTime.UtcNow
                };
                
                _context.Roles.Add(defaultRole);
                await _context.SaveChangesAsync();
                
                // Отслеживаем сущность после сохранения
                _context.Entry(defaultRole).State = EntityState.Detached;
            }

            // Добавляем пользователя
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Назначаем роль пользователю
            var userRole = new UserRole
            {
                UserId = user.Id,
                RoleId = defaultRole.Id,
                CreatedAt = DateTime.UtcNow
            };
            
            _context.UserRoles.Add(userRole);
            await _context.SaveChangesAsync();

            // Фиксируем транзакцию
            await transaction.CommitAsync();

            // Логируем результат регистрации и входные данные
            Console.WriteLine($"Регистрация пользователя: Email={request.Email}, Username={request.Username}");
            Console.WriteLine($"Результат: Пользователь успешно зарегистрирован и авторизован.");
            return Result.Success("Пользователь успешно зарегистрирован и авторизован.");
        }
        catch (DbUpdateException dbEx)
        {
            // Откатываем транзакцию в случае ошибки
            await transaction.RollbackAsync();
            
            // Логируем детали ошибки
            Console.WriteLine($"Database error during registration: {dbEx.InnerException?.Message ?? dbEx.Message}");
            
            // Возвращаем более информативное сообщение об ошибке
            return Result.Error("Произошла ошибка при сохранении данных. Пожалуйста, попробуйте еще раз.");
        }
        catch (Exception ex)
        {
            // Откатываем транзакцию в случае ошибки
            await transaction.RollbackAsync();
            
            // Логируем ошибку
            Console.WriteLine($"Error during registration: {ex}");
            
            // Возвращаем общее сообщение об ошибке
            return Result.Error($"Ошибка при регистрации пользователя: {ex.Message}");
        }
    }

    public async Task<string> GetIdByNumberAsync(string number)
    {
        return await _context.Users
            .Where(u => u.Email == number)
            .Select(u => u.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<Result> UpdateUsernameAsync(UpdateUsernameRequestDTO request)
    {
        if (string.IsNullOrWhiteSpace(request?.UserId))
        {
            return Result.Error("UserId обязателен");
        }

        if (string.IsNullOrWhiteSpace(request.NewUsername))
        {
            return Result.Error("Никнейм не может быть пустым");
        }

        var newUsername = request.NewUsername.Trim();
        if (newUsername.Length < 3 || newUsername.Length > 30)
        {
            return Result.Error("Длина никнейма должна быть от 3 до 30 символов");
        }
        
        var usernamePattern = @"^[a-zA-Z0-9_\.]+$";
        
        if (!System.Text.RegularExpressions.Regex.IsMatch(newUsername, usernamePattern))
        {
            return Result.Error("Никнейм может содержать только латинские буквы, цифры, точки и подчёркивания");
        }
        
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == request.UserId);
        if (user == null)
        {
            return Result.Error("Пользователь не найден", 404);
        }
        
        // Проверка уникальности никнейма
        var exists = await _context.Users
            .AsNoTracking()
            .AnyAsync(u => u.Username == newUsername && u.Id != request.UserId);
        
        if (exists)
        {
            return Result.Error("Такой никнейм уже занят");
        }
        user.Username = newUsername;
        await _context.SaveChangesAsync();
        // realtime notify
        _ = _realtime.NotifyProfileUpdatedAsync(user.Id, user.Username);
        return Result.Success("Никнейм успешно обновлён");
    }
    
    public async Task<TypedResult<UserProfileResponseDTO>> GetProfileAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return TypedResult<UserProfileResponseDTO>.Error("UserId обязателен");
        }

        var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            return TypedResult<UserProfileResponseDTO>.Error("Пользователь не найден", 404);
        }
        
        var dto = new UserProfileResponseDTO(
            user.Id,
            user.Username,
            user.Email,
            user.Name,
            user.Surname,
            user.ImageProfileURL,
            user.CreatedAt
        );

        return TypedResult<UserProfileResponseDTO>.Success(dto, "Профиль получен");
    }

    public async Task<TypedResult<UserProfileResponseDTO>> GetProfileByUsernameAsync(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return TypedResult<UserProfileResponseDTO>.Error("Username обязателен");

        var uname = username.Trim();
        var user = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == uname);

        if (user == null)
            return TypedResult<UserProfileResponseDTO>.Error("Пользователь не найден", 404);

        var dto = new UserProfileResponseDTO(
            user.Id,
            user.Username,
            user.Email,
            user.Name,
            user.Surname,
            user.ImageProfileURL,
            user.CreatedAt
        );

        return TypedResult<UserProfileResponseDTO>.Success(dto, "Профиль получен");
    }

    public async Task<TypedResult<List<UserProfileResponseDTO>>> GetProfilesByIdsAsync(List<string> userIds)
    {
        var ids = (userIds ?? new List<string>())
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Distinct()
            .Take(100) // Ограничение на разумное количество
            .ToList();

        if (ids.Count == 0)
            return TypedResult<List<UserProfileResponseDTO>>.Error("Список идентификаторов пуст");

        var users = await _context.Users
            .AsNoTracking()
            .Where(u => ids.Contains(u.Id))
            .ToListAsync();

        var list = users.Select(user => new UserProfileResponseDTO(
            user.Id,
            user.Username,
            user.Email,
            user.Name,
            user.Surname,
            user.ImageProfileURL,
            user.CreatedAt
        )).ToList();

        return TypedResult<List<UserProfileResponseDTO>>.Success(list, "Профили получены");
    }
}