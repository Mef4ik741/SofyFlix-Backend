using Microsoft.EntityFrameworkCore;
using SofyFlix.Auth.API.Services.Interfaces;
using SofyFlix.Data.Context;
using SofyFlix.Domain.DTOs;
using SofyFlix.Domain.DTOs.Response;
using static BCrypt.Net.BCrypt;

namespace SofyFlix.Auth.API.Services.Classes;

public class AuthService : IAuthService
{
    private readonly AuthDbContext _context;
    private readonly ITokenService _tokenService;

    public AuthService(AuthDbContext context, ITokenService tokenService)
    {
        _context = context;
        _tokenService = tokenService;
    }

    public async Task<TypedResult<object>> LoginAsync(LoginRequestDTO request)
    {
        var user = _context.Users.FirstOrDefault(u => u.Email == request.Email);

        if (user == null || !Verify(request.Password, user.Password))
        {
            throw new ArgumentException("Invalid login credetials");
        }

        var userRoles = await _context.UserRoles.Include(ur => ur.Role)
            .Where(ur => ur.UserId == user.Id)
            .Select(r => r.Role.Name).ToListAsync();
        
        var accessToken = await _tokenService.CreateAccessTokenAsync(user, userRoles);

        return TypedResult<object>.Success(new
        {
            AccessToken = accessToken,
            User = new {
                Id = user.Id,
                Email = user.Email,
                Username = user.Username,
                ImageProfileURL = user.ImageProfileURL
            }
        });
    }

    public async Task<TypedResult<object>> LoginByUsernameAsync(LoginByUsernameRequestDTO request)
    {
        var user = _context.Users.FirstOrDefault(u => u.Username == request.Username);

        if (user == null || !Verify(request.Password, user.Password))
        {
            throw new ArgumentException("Invalid login credentials");
        }

        var userRoles = await _context.UserRoles.Include(ur => ur.Role)
            .Where(ur => ur.UserId == user.Id)
            .Select(r => r.Role.Name).ToListAsync();
        
        var accessToken = await _tokenService.CreateAccessTokenAsync(user, userRoles);

        return TypedResult<object>.Success(new
        {
            AccessToken = accessToken,
            User = new {
                Id = user.Id,
                Email = user.Email,
                Username = user.Username,
                ImageProfileURL = user.ImageProfileURL
            }
        });
    }
}