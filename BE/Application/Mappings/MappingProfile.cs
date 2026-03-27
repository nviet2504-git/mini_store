using AutoMapper;
using SmartphoneStore.API.Core.Entities;
using SmartphoneStore.API.Core.DTOs;

namespace SmartphoneStore.API.Application.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<Product, ProductDto>();
            CreateMap<Brand, BrandDto>();
            CreateMap<Product, LowStockProductDto>();
            CreateMap<Product, SearchSuggestionDto>();
            CreateMap<User, UserDto>();
            CreateMap<RegisterRequest, User>();
            CreateMap<OrderItem, OrderItemDto>();
        }
    }
}
