using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartphoneStore.API.Core.DTOs;
using SmartphoneStore.API.Core.Interfaces;

namespace SmartphoneStore.API.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;
        public AdminController(IDashboardService dashboardService) => _dashboardService = dashboardService;

        [HttpGet("stats")]
        public async Task<IActionResult> GetStats() => Ok(await _dashboardService.GetStatsAsync());

        [HttpGet("users")]
        public async Task<IActionResult> GetUsers() 
        {
            var users = await _dashboardService.GetUsersAsync();
            return Ok(users);
        }

        [HttpPut("users/{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] AdminUpdateUserRequest request)
        {
            var (success, message) = await _dashboardService.UpdateUserAsync(id, request);
            return success ? Ok(new { message }) : BadRequest(new { message });
        }

        [HttpPost("users/{id}/reset-password")]
        public async Task<IActionResult> ResetPassword(int id, [FromBody] AdminResetPasswordRequest request)
        {
            var (success, message) = await _dashboardService.ResetPasswordAsync(id, request.NewPassword);
            return success ? Ok(new { message }) : BadRequest(new { message });
        }

        [HttpGet("brands")]
        public async Task<IActionResult> GetBrands([FromQuery] bool includeInactive = true)
        {
            var brands = await _dashboardService.GetBrandsAsync(includeInactive);
            return Ok(brands);
        }

        [HttpPost("brands")]
        public async Task<IActionResult> CreateBrand([FromBody] CreateBrandRequest request)
        {
            var (success, message) = await _dashboardService.CreateBrandAsync(request.Name);
            return success ? Ok(new { message }) : BadRequest(new { message });
        }

        [HttpPut("brands/{id}")]
        public async Task<IActionResult> UpdateBrand(int id, [FromBody] UpdateBrandRequest request)
        {
            var (success, message) = await _dashboardService.UpdateBrandAsync(id, request);
            return success ? Ok(new { message }) : BadRequest(new { message });
        }

        [HttpDelete("brands/{id}")]
        public async Task<IActionResult> DeleteBrand(int id)
        {
            var (success, message) = await _dashboardService.DeleteBrandAsync(id);
            return success ? Ok(new { message }) : BadRequest(new { message });
        }
    }
}
