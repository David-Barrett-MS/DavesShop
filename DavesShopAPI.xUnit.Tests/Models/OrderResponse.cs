namespace DavesShopAPI.xUnit.Tests.Models
{
    public class OrderResponse
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int Status { get; set; }
        public decimal TotalAmount { get; set; }
        public string? ShippingAddress { get; set; }
        public string? PaymentMethod { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public List<OrderItemResponse> Items { get; set; } = new List<OrderItemResponse>();

        public string StatusText => GetStatusText(Status);

        private static string GetStatusText(int status)
        {
            return status switch
            {
                0 => "Cart",
                1 => "Pending",
                2 => "Confirmed",
                3 => "Processing",
                4 => "Shipped",
                5 => "Delivered",
                6 => "Cancelled",
                _ => $"Unknown ({status})"
            };
        }
    }

    public class OrderItemResponse
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Subtotal { get; set; }
    }
}

