using Microsoft.EntityFrameworkCore;
using PayOS;
using PayOS.Models;
using PayOS.Models.V2.PaymentRequests;
using PayOS.Models.Webhooks;
using SmartphoneStore.API.Core.DTOs;
using SmartphoneStore.API.Core.Interfaces;
using SmartphoneStore.API.Infrastructure.Data;

namespace SmartphoneStore.API.Application.Services
{
    public class PayOsService : IPayOsService
    {
        private readonly PayOSClient _client;
        private readonly AppDbContext _context;
        private readonly IConfiguration _config;

        public PayOsService(AppDbContext context, IConfiguration config)
        {
            _context = context;
            _config = config;
            _client = new PayOSClient(
                config["PayOS:ClientId"]!,
                config["PayOS:ApiKey"]!,
                config["PayOS:ChecksumKey"]!
            );
        }

        public async Task<Core.DTOs.CreatePaymentLinkResponse> CreatePaymentLinkAsync(int orderId)
        {
            var order = await _context.Orders.FindAsync(orderId)
                ?? throw new Exception("Order not found.");

            var orderItems = await _context.OrderItems
                .Where(i => i.OrderId == orderId)
                .ToListAsync();

            // Generate unique orderCode for PayOS (must be a positive long)
            var orderCode = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // PayOS requires amount in VND (integer). Multiply by configured multiplier.
            var multiplier = _config.GetValue<int>("PayOS:CurrencyMultiplier", 1000);
            var amount = (int)Math.Round(order.TotalAmount * multiplier);
            if (amount < 1000) amount = 1000; // PayOS minimum

            var paymentItems = orderItems.Select(i => new PaymentLinkItem
            {
                Name = i.ProductName.Length > 50 ? i.ProductName[..50] : i.ProductName,
                Quantity = i.Quantity,
                Price = (int)Math.Round(i.UnitPrice * multiplier)
            }).ToList();

            var returnUrl = $"{_config["PayOS:ReturnUrl"]}?orderId={orderId}";
            var cancelUrl = $"{_config["PayOS:CancelUrl"]}?cancelled=true&orderId={orderId}";

            var request = new CreatePaymentLinkRequest
            {
                OrderCode = orderCode,
                Amount = amount,
                Description = $"Order #{orderId}",
                ReturnUrl = returnUrl,
                CancelUrl = cancelUrl,
                Items = paymentItems
            };

            var result = await _client.PaymentRequests.CreateAsync(request);

            order.PayOsOrderCode = orderCode;
            order.PaymentUrl = result.CheckoutUrl;
            order.PaymentStatus = "Pending";
            await _context.SaveChangesAsync();

            return new Core.DTOs.CreatePaymentLinkResponse
            {
                PaymentUrl = result.CheckoutUrl,
                QrCode = result.QrCode ?? string.Empty,
                OrderCode = orderCode
            };
        }

        public async Task HandleWebhookAsync(Webhook webhookBody)
        {
            WebhookData webhookData;
            try
            {
                webhookData = await _client.Webhooks.VerifyAsync(webhookBody);
            }
            catch
            {
                // Invalid signature - ignore
                return;
            }

            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.PayOsOrderCode == webhookData.OrderCode);

            if (order == null) return;

            if (webhookData.Code == "00") // Payment successful
            {
                order.PaymentStatus = "Paid";
                if (order.Status == "Pending") order.Status = "Processing";
                _context.OrderLogs.Add(new Core.Entities.OrderLog
                {
                    OrderId = order.Id,
                    Action = $"Payment received via PayOS. Ref: {webhookData.Reference}"
                });
            }
            else
            {
                order.PaymentStatus = "Failed";
                _context.OrderLogs.Add(new Core.Entities.OrderLog
                {
                    OrderId = order.Id,
                    Action = $"PayOS payment failed. Code: {webhookData.Code}"
                });
            }

            await _context.SaveChangesAsync();
        }
    }
}
