using FleetPro.API.DTOs;

namespace FleetPro.API.IRepository.IReports
{
    public interface IReportsRepository
    {
        Task<AdvanceSalaryReportSummaryDto> GetAdvanceSalaryReportAsync(Guid tenantId, AdvanceSalaryReportRequestDto request);
        Task<DashboardReportSummaryDto> GetDashboardReportAsync(Guid tenantId, DashboardReportRequestDto request);
    }
}
