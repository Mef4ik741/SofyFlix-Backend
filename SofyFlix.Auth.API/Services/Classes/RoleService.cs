using Microsoft.EntityFrameworkCore;
using SofyFlix.Auth.API.Services.Interfaces;
using SofyFlix.Data.Context;
using SofyFlix.Data.Models;
using SofyFlix.Domain.DTOs;
using SofyFlix.Domain.DTOs.Response;

namespace SofyFlix.Auth.API.Services.Classes;

public class RoleService : IRoleService
{
    private readonly AuthDbContext _context;

    public RoleService(AuthDbContext context)
    {
        _context = context;
    }

    public async Task<PaginatedResult<object>> GetAllRolesAsync(int page, int contentPerPage)
    {
        var allResCount = await _context.Roles.CountAsync();

        var res = await _context.Roles
            .Skip((page - 1) * contentPerPage)
            .Take(contentPerPage)
            .Select(r => new { RoleId = r.Id, RoleName = r.Name })
            .ToListAsync();

        return PaginatedResult<object>.Success(res, allResCount);
    }

    public async Task<TypedResult<object>> GetRoleByIdAsync(string id)
    {
        Role role = await _context.Roles.FindAsync(id);

        return TypedResult<object>.Success(new
        {
            Id = role.Id,
            Name = role.Name
        });
    }

    public async Task<Result> UpsertRoleAsync(UpsertRoleRequestDto request)
    {
        string message; 
        var role = await _context.Roles.FindAsync(request.RoleId);

        if (request.RoleId != null && role != null)
        {
            role.Name = request.RoleName;
            message = "Role updated";
        }
        else
        {
            message = "Role added";
            await _context.Roles.AddAsync(new Role
            {
                Id = Guid.NewGuid().ToString(),
                Name = request.RoleName
            });
        }

        await _context.SaveChangesAsync();
        return Result.Success(message);
    }
    

    public async Task<Result> RemoveRoleAsync(RemoveRoleRequestDto request)
    {
        var role = await _context.Roles.FindAsync(request.RoleId);

        if (role == null)
        {
            throw new Exception("Role not found");
        }
        _context.Roles.Remove(role);
        await _context.SaveChangesAsync();
        
        return Result.Success();
    }

    public async Task<Result> AssignRoleAsync(UserRoleRequestDto request)
    {
        var role = await _context.Roles.FindAsync(request.RoleId);
        if (role == null)
            throw new Exception("Role not found");

        var user = await _context.Users.FindAsync(request.UserId);
        if (user == null)
            throw new Exception("User not found");

        await _context.UserRoles.AddAsync(new()
        {
            RoleId = role.Id,
            UserId = user.Id
        });

        await _context.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<Result> UnAssignRoleAsync(UserRoleRequestDto request)
    {
        var role = await _context.Roles.FindAsync(request.RoleId);
        if (role == null)
            throw new Exception("Role not found");

        var user = await _context.Users.FindAsync(request.UserId);
        if (user == null)
            throw new Exception("User not found");

        var userRole = await _context.UserRoles
            .FirstOrDefaultAsync(ur => ur.UserId == user.Id && ur.RoleId == role.Id);
        
        if (userRole == null)
        {
            throw new Exception("User does not hav this role");
        }
        _context.UserRoles.Remove(userRole);

        await _context.SaveChangesAsync();
        return Result.Success();
    }
}