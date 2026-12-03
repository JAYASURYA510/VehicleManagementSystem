using FleetPro.API.DTOs;
using FleetPro.API.IRepository.IReports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetPro.API.Controllers.Reports
{
    [Route("api/[controller]/{tenantId}")]
    [Authorize]
    [ApiController]
    public class ReportsController : ControllerBase
    {
        private readonly IReportsRepository ReportsRepository;

        public ReportsController(IReportsRepository ReportsRepository)
        {
            this.ReportsRepository = ReportsRepository;
        }

        [HttpPost("getAdvanceSalaryReport")]
        public async Task<IActionResult> GetAdvanceSalaryReport(Guid tenantId, [FromBody] AdvanceSalaryReportRequestDto request)
        {
            if (request == null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Request body is required."
                });
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid model state.",
                    errors = ModelState
                });
            }

            if (!request.FromDate.HasValue || !request.ToDate.HasValue)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "FromDate and ToDate are required."
                });
            }

            if (request.FromDate.Value > request.ToDate.Value)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "FromDate cannot be greater than ToDate."
                });
            }

            try
            {
                var result = await ReportsRepository.GetAdvanceSalaryReportAsync(tenantId, request);
                return Ok(new
                {
                    success = true,
                    message = "Advance and salary report retrieved successfully.",
                    totalAdvance = result.TotalAdvanceAmount,
                    totalSalary = result.TotalSalaryAmount,
                    totalRecords = result.TotalRecords,
                    data = result.Records
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpPost("getDashboardReport")]
        public async Task<IActionResult> GetDashboardReport(Guid tenantId, [FromBody] DashboardReportRequestDto? request)
        {
            try
            {
                var result = await ReportsRepository.GetDashboardReportAsync(tenantId, request ?? new DashboardReportRequestDto());
                return Ok(new
                {
                    success = true,
                    message = "Dashboard report retrieved successfully.",
                    totalVehicles = result.TotalVehicles,
                    activeVehicles = result.ActiveVehicles,
                    totalSpend = result.TotalSpend,
                    totalReturns = result.TotalReturns,
                    netProfit = result.NetProfit,
                    totalDieselLitres = result.TotalDieselLitres,
                    averageMileage = result.AverageMileage,
                    totalRecords = result.TotalRecords,
                    financialTrend = result.FinancialTrend,
                    profitDistribution = result.ProfitDistribution,
                    vehicleSummaries = result.VehicleSummaries,
                    // data = result.VehicleSummaries
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

    }
}
