using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartphoneStore.API.Core.DTOs;
using SmartphoneStore.API.Core.Interfaces;

namespace SmartphoneStore.API.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class CartController : ControllerBase
    {
        private readonly ICartService _cartService;
        private readonly ICurrentUserService _currentUser;

        public CartController(ICartService cartService, ICurrentUserService currentUser)
        {
            _cartService = cartService;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<IActionResult> Get() =>
            Ok(await _cartService.GetUserCartAsync(_currentUser.GetUserId()));

        [HttpPost("sync")]
        public async Task<IActionResult> Sync([FromBody] List<OrderItemRequest> guestItems)
        {
            await _cartService.SyncCartAsync(_currentUser.GetUserId(), guestItems);
            return Ok(new { message = "Cart synced successfully." });
        }

        [HttpPost("add")]
        public async Task<IActionResult> Add([FromBody] AddCartItemRequest request)
        {
            var (success, message, item) = await _cartService.AddItemAsync(_currentUser.GetUserId(), request.ProductId, request.Quantity);
            if (!success) return BadRequest(new { message });
            return Ok(item);
        }

        [HttpPut("{cartItemId}")]
        public async Task<IActionResult> Update(int cartItemId, [FromBody] UpdateCartItemRequest request)
        {
            if (request.Quantity <= 0) return BadRequest(new { message = "Quantity must be greater than 0." });
            await _cartService.UpdateItemAsync(_currentUser.GetUserId(), cartItemId, request.Quantity);
            return Ok(new { message = "Cart updated." });
        }

        [HttpDelete("{cartItemId}")]
        public async Task<IActionResult> Remove(int cartItemId)
        {
            await _cartService.RemoveItemAsync(_currentUser.GetUserId(), cartItemId);
            return Ok(new { message = "Item removed from cart." });
        }
    }
}
