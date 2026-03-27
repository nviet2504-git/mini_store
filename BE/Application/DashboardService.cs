using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SmartphoneStore.API.Core.Constants;
using SmartphoneStore.API.Core.DTOs;
using SmartphoneStore.API.Core.Entities;
using SmartphoneStore.API.Core.Interfaces;
using SmartphoneStore.API.Infrastructure.Data;

namespace SmartphoneStore.API.Application.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;
        public DashboardService(AppDbContext context, IMapper mapper) { _context = context; _mapper = mapper; }

        public async Task<DashboardStatsDto> GetStatsAsync()
        {
            var statuses = OrderStatuses.All;
            var orders = await _context.Orders.ToListAsync();
            var statusSummary = statuses.ToDictionary(s => s, s => orders.Count(o => o.Status == s));

            return new DashboardStatsDto
            {
                TotalOrders = orders.Count,
                TotalRevenue = orders.Where(o => o.Status == OrderStatuses.Completed).Sum(o => o.TotalAmount),
                TotalCustomers = await _context.Users.CountAsync(),
                LowStockItems = _mapper.Map<List<LowStockProductDto>>(
                    await _context.Products.Where(p => p.Stock < 5 && !p.IsDeleted).ToListAsync()),
                OrderStatusSummary = statusSummary
            };
        }

        public async Task<IEnumerable<UserDto>> GetUsersAsync()
        {
            var users = await _context.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
            return _mapper.Map<List<UserDto>>(users);
        }

        public async Task<(bool Success, string Message)> UpdateUserAsync(int userId, AdminUpdateUserRequest request)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return (false, "User not found.");

            if (request.Role != AppRoles.Admin && request.Role != AppRoles.Customer)
                return (false, "Invalid role.");

            var duplicateEmail = await _context.Users.AnyAsync(u => u.Id != userId && u.Email.ToLower() == request.Email.ToLower());
            if (duplicateEmail) return (false, "Email already in use.");

            user.FullName = request.FullName;
            user.Email = request.Email;
            user.Phone = request.Phone;
            user.IsActive = request.IsActive;
            user.Role = request.Role;
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return (true, "User updated successfully.");
        }

        public async Task<(bool Success, string Message)> ResetPasswordAsync(int userId, string newPassword)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return (false, "User not found.");
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                return (false, "Password must be at least 6 characters.");

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            user.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return (true, "Password reset successfully.");
        }

        public async Task<IEnumerable<BrandDto>> GetBrandsAsync(bool includeInactive = true)
        {
            var query = _context.Brands.AsQueryable();
            if (!includeInactive) query = query.Where(b => b.IsActive);
            var brands = await query.OrderBy(b => b.Name).ToListAsync();
            return _mapper.Map<List<BrandDto>>(brands);
        }

        public async Task<(bool Success, string Message)> CreateBrandAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return (false, "Brand name is required.");
            var normalized = name.Trim();

            var exists = await _context.Brands.AnyAsync(b => b.Name.ToLower() == normalized.ToLower());
            if (exists) return (false, "Brand already exists.");

            _context.Brands.Add(new Brand
            {
                Name = normalized,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
            return (true, "Brand created successfully.");
        }

        public async Task<(bool Success, string Message)> UpdateBrandAsync(int id, UpdateBrandRequest request)
        {
            var brand = await _context.Brands.FindAsync(id);
            if (brand == null) return (false, "Brand not found.");
            if (string.IsNullOrWhiteSpace(request.Name)) return (false, "Brand name is required.");

            var normalized = request.Name.Trim();
            var exists = await _context.Brands.AnyAsync(b => b.Id != id && b.Name.ToLower() == normalized.ToLower());
            if (exists) return (false, "Brand name already exists.");

            brand.Name = normalized;
            brand.IsActive = request.IsActive;
            brand.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return (true, "Brand updated successfully.");
        }

        public async Task<(bool Success, string Message)> DeleteBrandAsync(int id)
        {
            var brand = await _context.Brands.FindAsync(id);
            if (brand == null) return (false, "Brand not found.");

            var inUse = await _context.Products.AnyAsync(p => p.Brand.ToLower() == brand.Name.ToLower() && !p.IsDeleted);
            if (inUse) return (false, "Cannot delete brand that is used by products.");

            _context.Brands.Remove(brand);
            await _context.SaveChangesAsync();
            return (true, "Brand deleted successfully.");
        }
    }
}
