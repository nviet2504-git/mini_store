using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartphoneStore.API.Core.DTOs;
using SmartphoneStore.API.Core.Interfaces;

namespace SmartphoneStore.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReviewsController : ControllerBase
    {
        private readonly IReviewService _reviewService;
        private readonly ICurrentUserService _currentUser;

        public ReviewsController(IReviewService reviewService, ICurrentUserService currentUser)
        {
            _reviewService = reviewService;
            _currentUser = currentUser;
        }

        [HttpGet("product/{productId}")]
        public async Task<IActionResult> GetByProduct(int productId) =>
            Ok(await _reviewService.GetApprovedReviewsAsync(productId));

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateReviewRequest request)
        {
            var userId = _currentUser.GetUserId();
            if (userId == 0) return Unauthorized();
            var (success, message) = await _reviewService.AddReviewAsync(userId, request.ProductId, request.Rating, request.Content);
            return success ? Ok(new { message }) : BadRequest(new { message });
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpGet("all")]
        public async Task<IActionResult> GetAll() => Ok(await _reviewService.GetAllReviewsAsync());

        [Authorize(Policy = "AdminOnly")]
        [HttpPost("{id}/approve")]
        public async Task<IActionResult> Approve(int id)
        {
            await _reviewService.ApproveReviewAsync(id);
            return Ok(new { message = "Review approved." });
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpPost("{id}/reject")]
        public async Task<IActionResult> Reject(int id)
        {
            await _reviewService.RejectReviewAsync(id);
            return Ok(new { message = "Review rejected." });
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _reviewService.DeleteReviewAsync(id);
            return Ok(new { message = "Review deleted." });
        }
    }

    public class CreateReviewRequest
    {
        public int ProductId { get; set; }
        public int Rating { get; set; }
        public string Content { get; set; } = "";
    }
}
