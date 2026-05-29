using DavesShopAPI.Interfaces;
using DavesShopAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DavesShopAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class ReportController : ControllerBase
    {
        private readonly IReportService _reportService;

        public ReportController(IReportService reportService)
        {
            _reportService = reportService;
        }

        /// <summary>
        /// Get sales report grouped by time period (Admin only)
        /// </summary>
        /// <param name="fromDate">Start date (optional, defaults to 12 months ago)</param>
        /// <param name="toDate">End date (optional, defaults to now)</param>
        /// <param name="groupBy">Grouping: day, month, or year (default: month)</param>
        [HttpGet("sales")]
        public async Task<ActionResult<SalesReportSummary>> GetSalesReport(
            [FromQuery] DateTime? fromDate,
            [FromQuery] DateTime? toDate,
            [FromQuery] string groupBy = "month")
        {
            try
            {
                var report = await _reportService.GetSalesReportAsync(fromDate, toDate, groupBy);
                return Ok(report);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        /// <summary>
        /// Get top products by sales, revenue, or order count (Admin only)
        /// </summary>
        /// <param name="limit">Number of products to return (1-100, default: 10)</param>
        /// <param name="orderBy">Sort by: totalsold, revenue, or orders (default: totalsold)</param>
        [HttpGet("products")]
        public async Task<ActionResult<List<TopProductResponse>>> GetTopProducts(
            [FromQuery] int limit = 10,
            [FromQuery] string orderBy = "totalsold")
        {
            try
            {
                var products = await _reportService.GetTopProductsAsync(limit, orderBy);
                return Ok(products);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        /// <summary>
        /// Get top customers by total spent, order count, or average order value (Admin only)
        /// </summary>
        /// <param name="limit">Number of customers to return (1-100, default: 10)</param>
        /// <param name="orderBy">Sort by: totalordervalue, orders, or averageorder (default: totalordervalue)</param>
        [HttpGet("customers")]
        public async Task<ActionResult<List<TopCustomerResponse>>> GetTopCustomers(
            [FromQuery] int limit = 10,
            [FromQuery] string orderBy = "totalordervalue")
        {
            try
            {
                var customers = await _reportService.GetTopCustomersAsync(limit, orderBy);
                return Ok(customers);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
