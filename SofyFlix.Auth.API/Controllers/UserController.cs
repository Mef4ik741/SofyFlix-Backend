using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SofyFlix.Auth.API.Services.Interfaces;
using SofyFlix.Domain.DTOs;

namespace Sofira.Auth.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")] // Управление пользователями только для админов
    public class UserController : ControllerBase
    {
        private readonly IUserService _userService;

        public UserController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> GetUsers()
        {
            return await _userService.GetUsers();
        }

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            return await _userService.GetStats();
        }

        [HttpGet("roles")]
        public async Task<IActionResult> GetRoles()
        {
            return await _userService.GetRoles();
        }

        [HttpGet("search")]
        public async Task<IActionResult> SearchUsers([FromQuery] string query)
        {
            return await _userService.SearchUsers(query);
        }

        [HttpGet("search-by-username")]
        public async Task<IActionResult> SearchUsersByUsername([FromQuery] string username)
        {
            return await _userService.SearchUsersByUsername(username);
        }

        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
        {
            return await _userService.CreateUser(request);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(string id, [FromBody] UpdateUserRequest request)
        {
            return await _userService.UpdateUser(id, request);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            return await _userService.DeleteUser(id);
        }
    }
}
