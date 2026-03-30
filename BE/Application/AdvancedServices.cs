using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SmartphoneStore.API.Core.Constants;
using SmartphoneStore.API.Core.DTOs;
using SmartphoneStore.API.Core.Entities;
using SmartphoneStore.API.Core.Interfaces;
using SmartphoneStore.API.Infrastructure.Data;

namespace SmartphoneStore.API.Application.Services
{
    public class CartService : ICartService
    {
        private readonly AppDbContext _context;
        public CartService(AppDbContext context) => _context = context;

        private async Task<Cart> EnsureCartAsync(int userId)
        {
            var cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart == null)
            {
                cart = new Cart { UserId = userId };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }
            return cart;
        }

        public async Task SyncCartAsync(int userId, List<OrderItemRequest> guestItems)
        {
            var cart = await EnsureCartAsync(userId);
            foreach (var item in guestItems)
            {
                var existing = await _context.CartItems.FirstOrDefaultAsync(i => i.CartId == cart.Id && i.ProductId == item.ProductId);
                if (existing != null) existing.Quantity += item.Quantity;
                else _context.CartItems.Add(new CartItem { CartId = cart.Id, ProductId = item.ProductId, Quantity = item.Quantity });
            }
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<CartItemDto>> GetUserCartAsync(int userId)
        {
            var cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart == null) return new List<CartItemDto>();

            return await _context.CartItems
                .Where(i => i.CartId == cart.Id)
                .Join(_context.Products, ci => ci.ProductId, p => p.Id, (ci, p) => new CartItemDto
                {
                    Id = ci.Id,
                    ProductId = p.Id,
                    ProductName = p.Name,
                    Price = p.Price,
                    DiscountedPrice = p.DiscountedPrice,
                    ImageUrls = p.ImageUrls,
                    Quantity = ci.Quantity
                })
                .ToListAsync();
        }

        public async Task<CartItem> AddItemAsync(int userId, int productId, int quantity)
        {
            var cart = await EnsureCartAsync(userId);
            var existing = await _context.CartItems.FirstOrDefaultAsync(i => i.CartId == cart.Id && i.ProductId == productId);
            if (existing != null)
            {
                existing.Quantity += quantity;
                await _context.SaveChangesAsync();
                return existing;
            }
            var item = new CartItem { CartId = cart.Id, ProductId = productId, Quantity = quantity };
            _context.CartItems.Add(item);
            await _context.SaveChangesAsync();
            return item;
        }

        public async Task UpdateItemAsync(int userId, int cartItemId, int quantity)
        {
            var cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart == null) return;
            var item = await _context.CartItems.FirstOrDefaultAsync(i => i.Id == cartItemId && i.CartId == cart.Id);
            if (item != null) { item.Quantity = quantity; await _context.SaveChangesAsync(); }
        }

        public async Task RemoveItemAsync(int userId, int cartItemId)
        {
            var cart = await _context.Carts.FirstOrDefaultAsync(c => c.UserId == userId);
            if (cart == null) return;
            var item = await _context.CartItems.FirstOrDefaultAsync(i => i.Id == cartItemId && i.CartId == cart.Id);
            if (item != null) { _context.CartItems.Remove(item); await _context.SaveChangesAsync(); }
        }
    }

    public class ReviewService : IReviewService
    {
        private readonly AppDbContext _context;
        public ReviewService(AppDbContext context) => _context = context;

        public async Task<(bool Success, string Message)> AddReviewAsync(int userId, int productId, int rating, string content)
        {
            var hasPurchased = await _context.Orders
                .Join(_context.OrderItems, o => o.Id, i => i.OrderId, (o, i) => new { o, i })
                .AnyAsync(x => x.o.UserId == userId && x.i.ProductId == productId && x.o.Status == OrderStatuses.Completed);

            if (!hasPurchased) return (false, "Only customers who purchased this product can leave a review.");

            var review = new Review
            {
                UserId = userId,
                ProductId = productId,
                Rating = rating,
                Content = content,
                Status = ReviewStatuses.Pending,
                IsApproved = false
            };
            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();
            return (true, "Review submitted and pending approval.");
        }

        public async Task<IEnumerable<Review>> GetApprovedReviewsAsync(int productId) =>
            await _context.Reviews.Where(r => r.ProductId == productId && r.IsApproved).OrderByDescending(r => r.CreatedAt).ToListAsync();

        public async Task<IEnumerable<Review>> GetAllReviewsAsync() =>
            await _context.Reviews.OrderByDescending(r => r.CreatedAt).ToListAsync();

        public async Task ApproveReviewAsync(int reviewId)
        {
            var r = await _context.Reviews.FindAsync(reviewId);
            if (r != null) { r.IsApproved = true; r.Status = ReviewStatuses.Approved; await _context.SaveChangesAsync(); }
        }

        public async Task RejectReviewAsync(int reviewId)
        {
            var r = await _context.Reviews.FindAsync(reviewId);
            if (r != null) { r.IsApproved = false; r.Status = ReviewStatuses.Rejected; await _context.SaveChangesAsync(); }
        }

        public async Task DeleteReviewAsync(int reviewId)
        {
            var r = await _context.Reviews.FindAsync(reviewId);
            if (r != null) { _context.Reviews.Remove(r); await _context.SaveChangesAsync(); }
        }
    }

    public class OrderService : IOrderService
    {
        private readonly AppDbContext _context;
        private readonly IProductRepository _productRepo;
        public OrderService(AppDbContext context, IProductRepository productRepo) { _context = context; _productRepo = productRepo; }

        public async Task<Order> CreateOrderAsync(int userId, CreateOrderRequest request)
        {
            var order = new Order
            {
                UserId = userId,
                TotalAmount = 0,
                ShippingAddress = request.ShippingAddress,
                ContactNumber = request.ContactNumber,
                Notes = request.Notes,
                PaymentMethod = request.PaymentMethod,
                Status = OrderStatuses.Pending
            };
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            decimal total = 0;
            foreach (var item in request.Items)
            {
                var product = await _productRepo.GetByIdAsync(item.ProductId);
                if (product != null && product.Stock >= item.Quantity)
                {
                    var price = product.DiscountedPrice ?? product.Price;
                    _context.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        ProductName = product.Name,
                        Quantity = item.Quantity,
                        UnitPrice = price
                    });
                    product.Stock -= item.Quantity;
                    total += price * item.Quantity;
                }
            }
            order.TotalAmount = total;
            _context.OrderLogs.Add(new OrderLog { OrderId = order.Id, Action = $"Order Created - Status: {OrderStatuses.Pending}" });
            await _context.SaveChangesAsync();
            return order;
        }

        public async Task<OrderDetailDto?> GetOrderDetailAsync(int orderId, int userId, bool isAdmin = false)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null) return null;
            if (!isAdmin && order.UserId != userId) return null;

            var items = await _context.OrderItems.Where(i => i.OrderId == orderId).ToListAsync();
            return new OrderDetailDto
            {
                Id = order.Id, UserId = order.UserId, OrderDate = order.OrderDate,
                TotalAmount = order.TotalAmount, ShippingAddress = order.ShippingAddress,
                ContactNumber = order.ContactNumber, Status = order.Status,
                Notes = order.Notes, PaymentMethod = order.PaymentMethod,
                PaymentStatus = order.PaymentStatus, PaymentUrl = order.PaymentUrl,
                Items = items.Select(i => new OrderItemDto
                {
                    Id = i.Id, ProductId = i.ProductId, ProductName = i.ProductName,
                    Quantity = i.Quantity, UnitPrice = i.UnitPrice
                }).ToList()
            };
        }

        public async Task<IEnumerable<OrderDetailDto>> GetUserOrdersAsync(int userId)
        {
            var orders = await _context.Orders.Where(o => o.UserId == userId).OrderByDescending(o => o.OrderDate).ToListAsync();
            var result = new List<OrderDetailDto>();
            foreach (var o in orders)
            {
                var detail = await GetOrderDetailAsync(o.Id, userId);
                if (detail != null) result.Add(detail);
            }
            return result;
        }

        public async Task<IEnumerable<Order>> GetAllOrdersAsync() =>
            await _context.Orders.OrderByDescending(o => o.OrderDate).ToListAsync();

        public async Task UpdateStatusAsync(int orderId, string status)
        {
            var o = await _context.Orders.FindAsync(orderId);
            if (o != null)
            {
                o.Status = status;
                _context.OrderLogs.Add(new OrderLog { OrderId = orderId, Action = $"Status updated to {status}" });
                await _context.SaveChangesAsync();
            }
        }
    }
}
