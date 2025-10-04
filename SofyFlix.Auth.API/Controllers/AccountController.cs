using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Cloudinary;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using SofyFlix.Auth.API.Services.Interfaces;
using SofyFlix.Data.Context;
using SofyFlix.Domain.DTOs;

namespace SofyFlix.Auth.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AccountController : ControllerBase
    {
        private readonly IAccountService _accountService;
        private readonly ICloudinaryService _cloudinaryService;
        private readonly AuthDbContext _auth;
        private readonly IRealtimeBridge _realtime;

        public AccountController(IAccountService accountService, ICloudinaryService cloudinaryService, AuthDbContext auth, IRealtimeBridge realtime)
        {
            _accountService = accountService;
            _cloudinaryService = cloudinaryService;
            _auth = auth;
            _realtime = realtime;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDTO registerDto)
        {
            var result = await _accountService.RegisterAsync(registerDto);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet("id-by-number")]
        [AllowAnonymous]
        public async Task<IActionResult> GetIdByNumber([FromQuery] string number)
        {
            var id = await _accountService.GetIdByNumberAsync(number);
            if (string.IsNullOrEmpty(id))
                return NotFound();

            return Ok(id);
        }

        [HttpPost("upload-image")]
        [AllowAnonymous]
        public async Task<ActionResult<VoiceUploadResponseDto>> UploadImage(IFormFile imageFile, [FromForm] string userId)
        {
            try
            {
                if (imageFile == null || imageFile.Length == 0)
                {
                    return BadRequest("Изображение не предоставлено");
                }

                if (string.IsNullOrWhiteSpace(userId))
                {
                    return BadRequest("UserId обязателен");
                }

                if (imageFile.Length > 10 * 1024 * 1024)
                {
                    return BadRequest("Размер изображения не должен превышать 10 МБ");
                }

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
                var fileExtension = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(fileExtension))
                {
                    return BadRequest("Поддерживаемые форматы: jpg, jpeg, png, webp, gif");
                }
                
                await using var stream = imageFile.OpenReadStream();
                var fileName = $"image_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid()}{fileExtension}";
                var fileUrl = await _cloudinaryService.UploadAsync(stream, fileName);

                if (string.IsNullOrEmpty(fileUrl))
                {
                    return StatusCode(500, "Ошибка загрузки изображения в облачное хранилище");
                }
                
                var user = await _auth.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (user != null)
                {
                    user.ImageProfileURL = fileUrl;
                    user.LastAvatarUploadAt = DateTime.UtcNow;
                    await _auth.SaveChangesAsync();
                    _ = _realtime.NotifyProfileUpdatedAsync(user.Id, user.Username);
                }

                return Ok(new VoiceUploadResponseDto(
                    true,
                    fileUrl,
                    imageFile.FileName,
                    "Аватар успешно обновлён"
                ));
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Ошибка сервера: {ex.Message}");
            }
        }
        
        [HttpPut("username")]
        [Authorize]
        public async Task<IActionResult> UpdateUsername([FromBody] UpdateUsernameRequestDTO request)
        {
            if (string.IsNullOrWhiteSpace(request?.UserId))
            {
                request = request with
                {
                    UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                             ?? User.FindFirst("sub")?.Value
                             ?? User.FindFirst("id")?.Value
                };
            }
            var result = await _accountService.UpdateUsernameAsync(request);
            if (!result.IsSuccess)
                return StatusCode(result.StatusCode, result);
            return Ok(result);
        }

        [HttpGet("profile")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProfile([FromQuery] string userId)
        {
            var result = await _accountService.GetProfileAsync(userId);
            if (!result.IsSuccess)
                return StatusCode(result.StatusCode, result);
            return Ok(result);
        }

        // Получение профиля по username
        [HttpGet("profile/by-username")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProfileByUsername([FromQuery] string username)
        {
            var result = await _accountService.GetProfileByUsernameAsync(username);
            if (!result.IsSuccess)
                return StatusCode(result.StatusCode, result);
            return Ok(result);
        }

        // Получение профилей по списку идентификаторов
        [HttpPost("profiles/by-ids")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProfilesByIds([FromBody] ProfilesByIdsRequestDTO request)
        {
            var result = await _accountService.GetProfilesByIdsAsync(request.UserIds);
            if (!result.IsSuccess)
                return StatusCode(result.StatusCode, result);
            return Ok(result);
        }
    }
}
