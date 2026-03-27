using SmartphoneStore.API.Infrastructure.Data;
using SmartphoneStore.API.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace SmartphoneStore.API.Infrastructure.Data
{
    public static class DbInitializer
    {
        public static void Initialize(AppDbContext context)
        {
            context.Database.Migrate();

            if (!context.Products.Any())
            {
                var now = DateTime.UtcNow;
                var products = new List<Product>
            {
                new Product {
                    Name = "iPhone 15 Pro", Brand = "Apple", Price = 999, DiscountedPrice = 949,
                    Stock = 15, Description = "Titanium design with A17 Pro chip. Supercharged by the first 3nm chip in a smartphone.",
                    Colors = "[\"Natural Titanium\",\"Blue Titanium\",\"White Titanium\",\"Black Titanium\"]",
                    StorageOptions = "[\"128GB\",\"256GB\",\"512GB\",\"1TB\"]",
                    ImageUrls = "[\"https://images.unsplash.com/photo-1696446702183-c547a65bee4f?w=400\"]",
                    Specifications = "{\"Display\":\"6.1 LTPO Super Retina XDR OLED\",\"Processor\":\"Apple A17 Pro\",\"RAM\":\"8GB\",\"Camera\":\"48MP Main + 12MP Ultra Wide + 12MP Telephoto\",\"Battery\":\"3274mAh\",\"OS\":\"iOS 17\"}",
                    CreatedAt = now.AddDays(-10), UpdatedAt = now.AddDays(-10)
                },
                new Product {
                    Name = "Samsung Galaxy S24 Ultra", Brand = "Samsung", Price = 1199, DiscountedPrice = 1099,
                    Stock = 10, Description = "AI-powered smartphone with 200MP camera and built-in S Pen.",
                    Colors = "[\"Titanium Black\",\"Titanium Gray\",\"Titanium Violet\",\"Titanium Yellow\"]",
                    StorageOptions = "[\"256GB\",\"512GB\",\"1TB\"]",
                    ImageUrls = "[\"https://images.unsplash.com/photo-1707469529738-6d411b7e7c9d?w=400\"]",
                    Specifications = "{\"Display\":\"6.8 Dynamic AMOLED 2X 120Hz\",\"Processor\":\"Snapdragon 8 Gen 3\",\"RAM\":\"12GB\",\"Camera\":\"200MP + 12MP + 10MP + 50MP\",\"Battery\":\"5000mAh\",\"OS\":\"Android 14\"}",
                    CreatedAt = now.AddDays(-9), UpdatedAt = now.AddDays(-9)
                },
                new Product {
                    Name = "Google Pixel 8 Pro", Brand = "Google", Price = 899,
                    Stock = 5, Description = "Best computational photography powered by Google Tensor G3 and AI.",
                    Colors = "[\"Obsidian\",\"Porcelain\",\"Bay\"]",
                    StorageOptions = "[\"128GB\",\"256GB\",\"512GB\"]",
                    ImageUrls = "[\"https://images.unsplash.com/photo-1677493043770-f9a5ab6ad4b8?w=400\"]",
                    Specifications = "{\"Display\":\"6.7 LTPO OLED 120Hz\",\"Processor\":\"Google Tensor G3\",\"RAM\":\"12GB\",\"Camera\":\"50MP + 48MP Ultra Wide + 48MP Telephoto\",\"Battery\":\"5050mAh\",\"OS\":\"Android 14\"}",
                    CreatedAt = now.AddDays(-8), UpdatedAt = now.AddDays(-8)
                },
                new Product {
                    Name = "Xiaomi 14 Ultra", Brand = "Xiaomi", Price = 1099, DiscountedPrice = 999,
                    Stock = 8, Description = "Professional camera system co-engineered with Leica. Master the art of photography.",
                    Colors = "[\"Black\",\"White\"]",
                    StorageOptions = "[\"256GB\",\"512GB\"]",
                    ImageUrls = "[\"https://images.unsplash.com/photo-1598327105666-5b89351aff97?w=400\"]",
                    Specifications = "{\"Display\":\"6.73 LTPO AMOLED 120Hz\",\"Processor\":\"Snapdragon 8 Gen 3\",\"RAM\":\"16GB\",\"Camera\":\"50MP Leica 4x Optical Zoom + 50MP Ultra Wide + 200MP Periscope\",\"Battery\":\"5000mAh\",\"OS\":\"Android 14\"}",
                    CreatedAt = now.AddDays(-7), UpdatedAt = now.AddDays(-7)
                },
                new Product {
                    Name = "Sony Xperia 1 V", Brand = "Sony", Price = 1399,
                    Stock = 3, Description = "Professional videography with 4K 120fps. Cinema-inspired design for creators.",
                    Colors = "[\"Black\",\"Platinum Silver\",\"Khaki Green\"]",
                    StorageOptions = "[\"256GB\"]",
                    ImageUrls = "[\"https://images.unsplash.com/photo-1511707171634-5f897ff02aa9?w=400\"]",
                    Specifications = "{\"Display\":\"6.5 4K HDR OLED 120Hz\",\"Processor\":\"Snapdragon 8 Gen 2\",\"RAM\":\"12GB\",\"Camera\":\"52MP + 12MP + 12MP Zeiss Optics\",\"Battery\":\"5000mAh\",\"OS\":\"Android 13\"}",
                    CreatedAt = now.AddDays(-6), UpdatedAt = now.AddDays(-6)
                },
                new Product {
                    Name = "OnePlus 12", Brand = "OnePlus", Price = 799, DiscountedPrice = 749,
                    Stock = 12, Description = "Flagship performance at a competitive price. The fastest charging on any smartphone.",
                    Colors = "[\"Silky Black\",\"Flowy Emerald\"]",
                    StorageOptions = "[\"256GB\",\"512GB\"]",
                    ImageUrls = "[\"https://images.unsplash.com/photo-1574944985070-8f3ebc6b79d2?w=400\"]",
                    Specifications = "{\"Display\":\"6.82 LTPO3 AMOLED 120Hz\",\"Processor\":\"Snapdragon 8 Gen 3\",\"RAM\":\"12GB\",\"Camera\":\"50MP Hasselblad + 48MP + 64MP\",\"Battery\":\"5400mAh 100W SUPERVOOC\",\"OS\":\"Android 14\"}",
                    CreatedAt = now.AddDays(-5), UpdatedAt = now.AddDays(-5)
                }
            };

            context.Products.AddRange(products);
            context.SaveChanges();
            }

            if (!context.Users.Any(u => u.Role == "Admin"))
            {
                var admin = new User
                {
                    FullName = "System Admin",
                    Username = "admin",
                    Email = "admin@store.com",
                    Phone = "0123456789",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"),
                    Role = "Admin",
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                context.Users.Add(admin);
                context.SaveChanges();
            }

            if (!context.Brands.Any())
            {
                var brands = context.Products
                    .Select(p => p.Brand)
                    .Distinct()
                    .Where(b => !string.IsNullOrWhiteSpace(b))
                    .Select(b => new Brand
                    {
                        Name = b.Trim(),
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    })
                    .ToList();

                if (brands.Any())
                {
                    context.Brands.AddRange(brands);
                    context.SaveChanges();
                }
            }
        }
    }
}
