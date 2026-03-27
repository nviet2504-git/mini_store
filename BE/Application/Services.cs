using AutoMapper;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SmartphoneStore.API.Core.Constants;
using SmartphoneStore.API.Core.DTOs;
using SmartphoneStore.API.Core.Entities;
using SmartphoneStore.API.Core.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SmartphoneStore.API.Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;
        private readonly IConfiguration _config;

        public AuthService(IUserRepository userRepository, IMapper mapper, IConfiguration config)
        {
            _userRepository = userRepository;
            _mapper = mapper;
            _config = config;
        }

        public async Task<AuthResponse?> LoginAsync(LoginRequest request)
        {

            var user = await _userRepository.GetByUsernameAsync(request.Username);
            if (user == null || !user.IsActive || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash)) return null;

            return new AuthResponse { Token = GenerateToken(user.Username, user.Role, user.Id.ToString()), User = _mapper.Map<UserDto>(user) };
        }

        public async Task<(bool Success, string Message)> RegisterAsync(RegisterRequest request)
        {
            var validation = await ValidateUniqueUserAsync(request.Username, request.Email);
            if (!validation.Success) return validation;

            var user = new User
            {
                Username = request.Username,
                Email = request.Email,
                FullName = request.FullName,
                Phone = request.Phone,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = AppRoles.Customer
            };
            await _userRepository.AddAsync(user);
            return (true, "User registered successfully.");
        }

        public async Task<UserDto?> GetProfileAsync(int userId)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            return user == null ? null : _mapper.Map<UserDto>(user);
        }

        public async Task<(bool Success, string Message)> UpdateProfileAsync(int userId, UpdateProfileRequest request)
        {
            var user = await _userRepository.GetByIdAsync(userId);
            if (user == null) return (false, "User not found.");

            user.FullName = request.FullName;
            user.Email = request.Email;
            user.Phone = request.Phone;
            user.UpdatedAt = DateTime.UtcNow;

            if (!string.IsNullOrWhiteSpace(request.NewPassword))
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);

            await _userRepository.UpdateAsync(user);
            return (true, "Profile updated successfully.");
        }

        private string GenerateToken(string username, string role, string userId)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? "YourSecretKeyShouldBeVeryLongAndSecure123!"));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var claims = GenerateClaims(username, role, userId);
            var token = new JwtSecurityToken(_config["Jwt:Issuer"], _config["Jwt:Audience"], claims, expires: DateTime.Now.AddHours(8), signingCredentials: creds);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private Claim[] GenerateClaims(string username, string role, string userId)
        {
            return new[]
            {
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, role),
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim("sub", userId)
            };
        }

        private async Task<(bool Success, string Message)> ValidateUniqueUserAsync(string username, string email)
        {
            var existingByUsername = await _userRepository.GetByUsernameAsync(username);
            if (existingByUsername != null) return (false, "Username already exists.");

            var existingByEmail = await _userRepository.GetByEmailAsync(email);
            if (existingByEmail != null) return (false, "Email already registered.");

            return (true, string.Empty);
        }
    }

    public class ProductService : IProductService
    {
        private readonly IProductRepository _productRepo;
        private readonly IMapper _mapper;
        public ProductService(IProductRepository productRepo, IMapper mapper) { _productRepo = productRepo; _mapper = mapper; }

        public async Task<IEnumerable<ProductDto>> GetAllAsync(ProductFilterQuery? query = null, bool includeHidden = false)
        {
            IEnumerable<Product> products;
            if (query != null)
                products = await _productRepo.GetFilteredAsync(query, includeHidden);
            else
            {
                products = await _productRepo.GetAllAsync();
                if (!includeHidden) products = products.Where(p => !p.IsHidden && !p.IsDeleted);
                products = products.OrderByDescending(p => p.CreatedAt);
            }
            return _mapper.Map<IEnumerable<ProductDto>>(products);
        }

        public async Task<ProductDto?> GetByIdAsync(int id)
        {
            var product = await _productRepo.GetByIdAsync(id);
            if (product == null || product.IsDeleted) return null;
            return _mapper.Map<ProductDto>(product);
        }

        public async Task<IEnumerable<SearchSuggestionDto>> SearchSuggestionsAsync(string q)
        {
            var query = new ProductFilterQuery { Name = q };
            var products = await _productRepo.GetFilteredAsync(query, false);
            return products.Take(6).Select(p => new SearchSuggestionDto { Id = p.Id, Name = p.Name, Brand = p.Brand });
        }

        public async Task<IEnumerable<ProductDto>> GetRelatedAsync(int productId)
        {
            var product = await _productRepo.GetByIdAsync(productId);
            if (product == null) return Enumerable.Empty<ProductDto>();
            var related = await _productRepo.GetRelatedAsync(productId, product.Brand, 4);
            return _mapper.Map<IEnumerable<ProductDto>>(related);
        }

        public async Task<Product> AddAsync(CreateProductRequest request)
        {
            var product = MapRequestToProduct(request);
            product.CreatedAt = DateTime.UtcNow;
            product.UpdatedAt = DateTime.UtcNow;
            await _productRepo.AddAsync(product);
            return product;
        }

        public async Task UpdateAsync(int id, UpdateProductRequest request)
        {
            var existing = await _productRepo.GetByIdAsync(id);
            if (existing == null || existing.IsDeleted) throw new InvalidOperationException("Product not found.");

            var product = MapRequestToProduct(request, existing);
            product.Id = id;
            product.UpdatedAt = DateTime.UtcNow;
            await _productRepo.UpdateAsync(product);
        }

        public async Task DeleteAsync(int id)
        {
            var p = await _productRepo.GetByIdAsync(id);
            if (p != null) { p.IsDeleted = true; p.UpdatedAt = DateTime.UtcNow; await _productRepo.UpdateAsync(p); }
        }

        public async Task ToggleVisibilityAsync(int id)
        {
            var p = await _productRepo.GetByIdAsync(id);
            if (p != null) { p.IsHidden = !p.IsHidden; p.UpdatedAt = DateTime.UtcNow; await _productRepo.UpdateAsync(p); }
        }

        private static Product MapRequestToProduct(CreateProductRequest request, Product? product = null)
        {
            product ??= new Product();
            product.Name = request.Name;
            product.Brand = request.Brand;
            product.Description = request.Description;
            product.Price = request.Price;
            product.DiscountedPrice = request.DiscountedPrice;
            product.Stock = request.Stock;
            product.ImageUrls = request.ImageUrls;
            product.Colors = request.Colors;
            product.StorageOptions = request.StorageOptions;
            product.Specifications = request.Specifications;
            product.IsHidden = request.IsHidden;
            return product;
        }
    }
}
