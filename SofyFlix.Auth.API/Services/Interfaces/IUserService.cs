using Microsoft.AspNetCore.Mvc;
using SofyFlix.Domain.DTOs;

namespace SofyFlix.Auth.API.Services.Interfaces;

public interface IUserService
{ 
    Task<IActionResult> GetUsers();
    Task<IActionResult> GetStats();
    Task<IActionResult> GetRoles();
    Task<IActionResult> SearchUsers(string query);
    Task<IActionResult> SearchUsersByUsername(string username);
    Task<IActionResult> CreateUser(CreateUserRequest request);
    Task<IActionResult> UpdateUser(string id, UpdateUserRequest request);
    Task<IActionResult> DeleteUser(string id);
}