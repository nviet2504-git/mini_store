using SmartphoneStore.API.Core.Entities;
using SmartphoneStore.API.Core.DTOs;

namespace SmartphoneStore.API.Core.Interfaces
{
    public interface IBaseRepository<T> where T : class
    {
        Task<IEnumerable<T>> GetAllAsync();
        Task<T?> GetByIdAsync(int id);
        Task<T> AddAsync(T entity);
        Task UpdateAsync(T entity);
        Task DeleteAsync(int id);
    }

    public interface IProductRepository : IBaseRepository<Product>
    {
        Task<IEnumerable<Product>> GetByBrandAsync(string brand);
        Task<IEnumerable<Product>> GetFilteredAsync(ProductFilterQuery query, bool includeHidden = false);
        Task<IEnumerable<Product>> GetRelatedAsync(int excludeId, string brand, int count = 4);
    }

    public interface IUserRepository : IBaseRepository<User>
    {
        Task<User?> GetByUsernameAsync(string username);
        Task<User?> GetByEmailAsync(string email);
    }

    public interface IAuthService
    {
        Task<AuthResponse?> LoginAsync(LoginRequest request);
        Task<(bool Success, string Message)> RegisterAsync(RegisterRequest request);
        Task<UserDto?> GetProfileAsync(int userId);
        Task<(bool Success, string Message)> UpdateProfileAsync(int userId, UpdateProfileRequest request);
    }

    public interface IProductService
    {
        Task<IEnumerable<ProductDto>> GetAllAsync(ProductFilterQuery? query = null, bool includeHidden = false);
        Task<ProductDto?> GetByIdAsync(int id);
        Task<IEnumerable<SearchSuggestionDto>> SearchSuggestionsAsync(string q);
        Task<IEnumerable<ProductDto>> GetRelatedAsync(int productId);
        Task<Product> AddAsync(CreateProductRequest request);
        Task UpdateAsync(int id, UpdateProductRequest request);
        Task DeleteAsync(int id);
        Task ToggleVisibilityAsync(int id);
    }

    public interface ICartService
    {
        Task SyncCartAsync(int userId, List<OrderItemRequest> guestItems);
        Task<IEnumerable<CartItemDto>> GetUserCartAsync(int userId);
        Task<(bool Success, string Message, CartItem? Item)> AddItemAsync(int userId, int productId, int quantity);
        Task UpdateItemAsync(int userId, int cartItemId, int quantity);
        Task RemoveItemAsync(int userId, int cartItemId);
    }

    public interface IReviewService
    {
        Task<(bool Success, string Message)> AddReviewAsync(int userId, int productId, int rating, string content);
        Task<IEnumerable<Review>> GetApprovedReviewsAsync(int productId);
        Task<IEnumerable<Review>> GetAllReviewsAsync();
        Task ApproveReviewAsync(int reviewId);
        Task RejectReviewAsync(int reviewId);
        Task DeleteReviewAsync(int reviewId);
    }

    public interface IOrderService
    {
        Task<Order> CreateOrderAsync(int userId, CreateOrderRequest request);
        Task<OrderDetailDto?> GetOrderDetailAsync(int orderId, int userId, bool isAdmin = false);
        Task<IEnumerable<OrderDetailDto>> GetUserOrdersAsync(int userId);
        Task<IEnumerable<Order>> GetAllOrdersAsync();
        Task<(bool Success, string Message)> UpdateStatusAsync(int orderId, string status);
    }

    public interface IPayOsService
    {
        Task<CreatePaymentLinkResponse> CreatePaymentLinkAsync(int orderId);
        Task HandleWebhookAsync(PayOS.Models.Webhooks.Webhook webhookBody);
    }

    public interface IDashboardService
    {
        Task<DashboardStatsDto> GetStatsAsync();
        Task<IEnumerable<UserDto>> GetUsersAsync();
        Task<(bool Success, string Message)> UpdateUserAsync(int userId, AdminUpdateUserRequest request);
        Task<(bool Success, string Message)> ResetPasswordAsync(int userId, string newPassword);
        Task<IEnumerable<BrandDto>> GetBrandsAsync(bool includeInactive = true);
        Task<(bool Success, string Message)> CreateBrandAsync(string name);
        Task<(bool Success, string Message)> UpdateBrandAsync(int id, UpdateBrandRequest request);
        Task<(bool Success, string Message)> DeleteBrandAsync(int id);
    }

    public interface ICurrentUserService
    {
        int GetUserId();
        bool IsAdmin();
    }
}
