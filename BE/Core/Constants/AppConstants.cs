namespace SmartphoneStore.API.Core.Constants
{
    public static class AppRoles
    {
        public const string Admin = "Admin";
        public const string Customer = "Customer";
    }

    public static class OrderStatuses
    {
        public const string Pending = "Pending";
        public const string Processing = "Processing";
        public const string Shipping = "Shipping";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";
        public const string Refunded = "Refunded";

        public static readonly string[] All =
        {
            Pending,
            Processing,
            Shipping,
            Completed,
            Cancelled,
            Refunded
        };
    }

    public static class ReviewStatuses
    {
        public const string Pending = "Pending";
        public const string Approved = "Approved";
        public const string Rejected = "Rejected";
    }
}
