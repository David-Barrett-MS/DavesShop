using DavesShopAPI.Models;

namespace DavesShopAPI.Interfaces
{
    public interface IReportService
    {
        Task<SalesReportSummary> GetSalesReportAsync(DateTime? fromDate, DateTime? toDate, string groupBy);
        Task<List<TopProductResponse>> GetTopProductsAsync(int limit, string orderBy);
        Task<List<TopCustomerResponse>> GetTopCustomersAsync(int limit, string orderBy);
    }
}
