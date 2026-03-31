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
        private readonly IPayOsService _payOsService;

        public OrdersController(IOrderService orderService, ICurrentUserService currentUser, IPayOsService payOsService)
        {
            _orderService = orderService;
            _currentUser = currentUser;
            _payOsService = payOsService;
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
            var (success, message) = await _orderService.UpdateStatusAsync(id, request.Status);
            return success ? Ok(new { message }) : BadRequest(new { message });
        }

        [HttpPost("{id}/payment-link")]
        public async Task<IActionResult> CreatePaymentLink(int id)
        {
            var userId = _currentUser.GetUserId();
            var order = await _orderService.GetOrderDetailAsync(id, userId, _currentUser.IsAdmin());
            if (order == null) return NotFound(new { message = "Order not found." });
            if (order.PaymentMethod != "QRCode") return BadRequest(new { message = "Order payment method is not QRCode." });

            try
            {
                var result = await _payOsService.CreatePaymentLinkAsync(id);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
