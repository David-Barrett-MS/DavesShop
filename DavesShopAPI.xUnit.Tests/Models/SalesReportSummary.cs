namespace DavesShopAPI.xUnit.Tests.Models
{
    public class SalesReportResponse
    {
        public string Period { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AverageOrderValue { get; set; }
        public int TotalItemsSold { get; set; }
    }

    public class SalesReportSummary
    {
        public List<SalesReportResponse> Periods { get; set; } = new();
        public decimal GrandTotalRevenue { get; set; }
        public int GrandTotalOrders { get; set; }
        public decimal OverallAverageOrderValue { get; set; }
    }
}

