namespace DavesShopAPI.Models
{
    public class StockValidationError
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int RequestedQuantity { get; set; }
        public int AvailableStock { get; set; }
    }

    public class InsufficientStockException : Exception
    {
        public List<StockValidationError> StockErrors { get; }

        public InsufficientStockException(List<StockValidationError> stockErrors) 
            : base("Insufficient stock for one or more items")
        {
            StockErrors = stockErrors;
        }
    }
}
