using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartphoneStore.API.Core.Interfaces;
using SmartphoneStore.API.Core.DTOs;

namespace SmartphoneStore.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _service;
        private readonly ICurrentUserService _currentUser;

        public AuthController(IAuthService service, ICurrentUserService currentUser)
        {
            _service = service;
            _currentUser = currentUser;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var res = await _service.LoginAsync(request);
            return res != null ? Ok(res) : Unauthorized(new { message = "Invalid username or password." });
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var (success, message) = await _service.RegisterAsync(request);
            return success ? Ok(new { message }) : BadRequest(new { message });
        }

        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userId = _currentUser.GetUserId();
            if (userId == 0) return Unauthorized();
            var profile = await _service.GetProfileAsync(userId);
            return profile != null ? Ok(profile) : NotFound();
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
        {
            var userId = _currentUser.GetUserId();
            if (userId == 0) return Unauthorized();
            var (success, message) = await _service.UpdateProfileAsync(userId, request);
            return success ? Ok(new { message }) : BadRequest(new { message });
        }
    }
}
