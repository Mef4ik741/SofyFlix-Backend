using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using SofyFlix.Auth.API.Services.Interfaces;
using SofyFlix.Domain.DTOs;

namespace Sofira.Auth.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")] // Только администраторы могут управлять ролями
    public class RoleController : ControllerBase
    {
        private readonly IRoleService _roleService;

        public RoleController(IRoleService roleService)
        {
            _roleService = roleService;
        }

        [HttpGet("all/{page:int}/{pageSize:int}")]
        public async Task<IActionResult> GetAllRoles(int page, int pageSize)
        {
            var result = await _roleService.GetAllRolesAsync(page, pageSize);
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetRoleById(string id)
        {
            var result = await _roleService.GetRoleByIdAsync(id);
            if (!result.IsSuccess)
                return NotFound(result);

            return Ok(result);
        }

        [HttpPost("upsert")]
        public async Task<IActionResult> UpsertRole([FromBody] UpsertRoleRequestDto request)
        {
            var result = await _roleService.UpsertRoleAsync(request);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpDelete("remove")]
        public async Task<IActionResult> RemoveRole([FromBody] RemoveRoleRequestDto request)
        {
            var result = await _roleService.RemoveRoleAsync(request);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("assign")]
        public async Task<IActionResult> AssignRole([FromBody] UserRoleRequestDto request)
        {
            var result = await _roleService.AssignRoleAsync(request);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost("unassign")]
        public async Task<IActionResult> UnassignRole([FromBody] UserRoleRequestDto request)
        {
            var result = await _roleService.UnAssignRoleAsync(request);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
