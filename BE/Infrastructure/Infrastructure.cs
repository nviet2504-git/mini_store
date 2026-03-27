using Microsoft.EntityFrameworkCore;
using SmartphoneStore.API.Core.DTOs;
using SmartphoneStore.API.Core.Entities;
using SmartphoneStore.API.Core.Interfaces;

namespace SmartphoneStore.API.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Product> Products { get; set; }
        public DbSet<Brand> Brands { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<OrderLog> OrderLogs { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Review> Reviews { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>().Property(p => p.Price).HasPrecision(18, 2);
            modelBuilder.Entity<Product>().Property(p => p.DiscountedPrice).HasPrecision(18, 2);
            modelBuilder.Entity<Order>().Property(o => o.TotalAmount).HasPrecision(18, 2);
            modelBuilder.Entity<OrderItem>().Property(i => i.UnitPrice).HasPrecision(18, 2);
            modelBuilder.Entity<Brand>().HasIndex(b => b.Name).IsUnique();
        }
    }
}

namespace SmartphoneStore.API.Infrastructure.Repositories
{
    public class BaseRepository<T> : IBaseRepository<T> where T : class
    {
        protected readonly Infrastructure.Data.AppDbContext _context;
        public BaseRepository(Infrastructure.Data.AppDbContext context) => _context = context;

        public async Task<IEnumerable<T>> GetAllAsync() => await _context.Set<T>().ToListAsync();
        public async Task<T?> GetByIdAsync(int id) => await _context.Set<T>().FindAsync(id);
        public async Task<T> AddAsync(T entity) { await _context.Set<T>().AddAsync(entity); await _context.SaveChangesAsync(); return entity; }
        public async Task UpdateAsync(T entity) { _context.Entry(entity).State = EntityState.Modified; await _context.SaveChangesAsync(); }
        public async Task DeleteAsync(int id) { var entity = await GetByIdAsync(id); if (entity != null) { _context.Set<T>().Remove(entity); await _context.SaveChangesAsync(); } }
    }

    public class ProductRepository : BaseRepository<Product>, IProductRepository
    {
        public ProductRepository(Data.AppDbContext context) : base(context) { }

        public async Task<IEnumerable<Product>> GetByBrandAsync(string brand) =>
            await _context.Products.Where(p => p.Brand == brand && !p.IsDeleted).ToListAsync();

        public async Task<IEnumerable<Product>> GetFilteredAsync(ProductFilterQuery query, bool includeHidden = false)
        {
            var q = _context.Products.Where(p => !p.IsDeleted);
            if (!includeHidden) q = q.Where(p => !p.IsHidden);
            if (!string.IsNullOrWhiteSpace(query.Name))
                q = q.Where(p => p.Name.ToLower().Contains(query.Name.ToLower()));
            if (!string.IsNullOrWhiteSpace(query.Brand))
                q = q.Where(p => p.Brand.ToLower() == query.Brand.ToLower());
            if (query.PriceMin.HasValue)
                q = q.Where(p => (p.DiscountedPrice ?? p.Price) >= query.PriceMin.Value);
            if (query.PriceMax.HasValue)
                q = q.Where(p => (p.DiscountedPrice ?? p.Price) <= query.PriceMax.Value);
            if (!string.IsNullOrWhiteSpace(query.Storage))
                q = q.Where(p => p.StorageOptions.Contains(query.Storage));
            q = query.Sort switch
            {
                "price_asc" => q.OrderBy(p => p.DiscountedPrice ?? p.Price),
                "price_desc" => q.OrderByDescending(p => p.DiscountedPrice ?? p.Price),
                "name" => q.OrderBy(p => p.Name),
                _ => q.OrderByDescending(p => p.CreatedAt) // newest
            };
            return await q.ToListAsync();
        }

        public async Task<IEnumerable<Product>> GetRelatedAsync(int excludeId, string brand, int count = 4) =>
            await _context.Products
                .Where(p => p.Id != excludeId && p.Brand == brand && !p.IsHidden && !p.IsDeleted)
                .Take(count)
                .ToListAsync();
    }

    public class UserRepository : BaseRepository<User>, IUserRepository
    {
        public UserRepository(Data.AppDbContext context) : base(context) { }

        public async Task<User?> GetByUsernameAsync(string username) =>
            await _context.Users.FirstOrDefaultAsync(u => u.Username.ToLower() == username.ToLower());

        public async Task<User?> GetByEmailAsync(string email) =>
            await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());
    }

    public class OrderRepository : BaseRepository<Order>
    {
        public OrderRepository(Data.AppDbContext context) : base(context) { }
    }
}
