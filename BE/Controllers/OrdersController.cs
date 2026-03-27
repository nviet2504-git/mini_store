using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartphoneStore.API.Core.Constants;
using SmartphoneStore.API.Core.DTOs;
using SmartphoneStore.API.Core.Interfaces;

namespace SmartphoneStore.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;
        private readonly ICurrentUserService _currentUser;

        public OrdersController(IOrderService orderService, ICurrentUserService currentUser)
        {
            _orderService = orderService;
            _currentUser = currentUser;
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateOrderRequest request)
        {
            var userId = _currentUser.GetUserId();
            if (userId == 0) return Unauthorized();
            var order = await _orderService.CreateOrderAsync(userId, request);
            return Ok(order);
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyOrders() =>
            Ok(await _orderService.GetUserOrdersAsync(_currentUser.GetUserId()));

        [HttpGet("{id}")]
        public async Task<IActionResult> GetDetail(int id)
        {
            var userId = _currentUser.GetUserId();
            var isAdmin = _currentUser.IsAdmin();
            var detail = await _orderService.GetOrderDetailAsync(id, userId, isAdmin);
            return detail != null ? Ok(detail) : NotFound(new { message = "Order not found." });
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpGet("all")]
        public async Task<IActionResult> GetAll() => Ok(await _orderService.GetAllOrdersAsync());

        [Authorize(Policy = "AdminOnly")]
        [HttpPost("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateOrderStatusRequest request)
        {
            if (!OrderStatuses.All.Contains(request.Status)) return BadRequest(new { message = "Invalid status." });
            await _orderService.UpdateStatusAsync(id, request.Status);
            return Ok(new { message = $"Order status updated to {request.Status}." });
        }
    }
}
