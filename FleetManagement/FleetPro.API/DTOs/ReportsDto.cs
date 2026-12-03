using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace FleetPro.API.DTOs
{
    public class AdvanceSalaryReportRequestDto
    {
        [Required(ErrorMessage = "FromDate is required.")]
        public DateTime? FromDate { get; set; }

        [Required(ErrorMessage = "ToDate is required.")]
        public DateTime? ToDate { get; set; }

        public Guid? VehicleId { get; set; }

        public int? UserId { get; set; }

    }

    public class AdvanceSalaryReportDto
    {
        public Guid AdvanceId { get; set; }
        public Guid AssignedId { get; set; }
        public Guid VehicleId { get; set; }
        public string VehicleNumber { get; set; } = string.Empty;
        public string? VehicleMake { get; set; }
        public string? VehicleModel { get; set; }
        public int? VehicleTypeId { get; set; }

        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string? UserPhoneNumber { get; set; }
        public string? UserEmail { get; set; }

        public int? RoleId { get; set; }
        public string? RoleName { get; set; }

        public Guid TenantId { get; set; }
        public string AdvanceAmount { get; set; } = string.Empty;
        public decimal AdvanceAmountValue => decimal.TryParse(AdvanceAmount, NumberStyles.Any, CultureInfo.InvariantCulture, out var val) ? val : 0m;

        public string SalaryAmount { get; set; } = string.Empty;
        public decimal SalaryAmountValue => decimal.TryParse(SalaryAmount, NumberStyles.Any, CultureInfo.InvariantCulture, out var val) ? val : 0m;

        public DateTime? AssignmentFromDate { get; set; }
        public DateTime? AssignmentToDate { get; set; }
        public bool AssignmentIsActive { get; set; }

        public bool IsActive { get; set; }
        public int? CreatedBy { get; set; }
        public DateTime? CreatedDate { get; set; }
        public int? UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }
    }

    public class AdvanceSalaryReportSummaryDto
    {
        public decimal TotalAdvanceAmount { get; set; }
        public decimal TotalSalaryAmount { get; set; }
        public int TotalRecords { get; set; }
        public List<AdvanceSalaryReportDto> Records { get; set; } = new();
    }

    public class DashboardReportRequestDto
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public Guid? VehicleId { get; set; }
    }

    public class VehicleAggregatesOverviewDto
    {
        public Guid VehicleId { get; set; }
        public string RegistrationNumber { get; set; } = string.Empty;
        public string DriverName { get; set; } = string.Empty;
        public decimal TotalDiesel { get; set; }
        public decimal TotalToll { get; set; }
        public decimal TotalWorkshop { get; set; }
        public decimal TotalInsurance { get; set; }
        public decimal TotalTyre { get; set; }
        public decimal TotalSalary { get; set; }
        public decimal TotalRTO { get; set; }
        public decimal TotalOther { get; set; }
        public decimal TotalSpend { get; set; }
        public decimal TotalReturns { get; set; }
        public decimal NetProfit { get; set; }
        public decimal TotalDieselLitres { get; set; }
        public decimal AverageMileage { get; set; }
        public int TripCount { get; set; }
    }

    public class DashboardFinancialTrendPointDto
    {
        public string Label { get; set; } = string.Empty;
        public decimal Spend { get; set; }
        public decimal Returns { get; set; }
        public decimal Profit { get; set; }
    }

    public class DashboardProfitDistributionDto
    {
        public string Label { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }

    public class DashboardReportSummaryDto
    {
        public int TotalVehicles { get; set; }
        public int ActiveVehicles { get; set; }
        public decimal TotalSpend { get; set; }
        public decimal TotalReturns { get; set; }
        public decimal NetProfit { get; set; }
        public decimal TotalDieselLitres { get; set; }
        public decimal AverageMileage { get; set; }
        public int TotalRecords { get; set; }
        public List<DashboardFinancialTrendPointDto> FinancialTrend { get; set; } = new();
        public List<DashboardProfitDistributionDto> ProfitDistribution { get; set; } = new();
        public List<VehicleAggregatesOverviewDto> VehicleSummaries { get; set; } = new();
        public List<VehicleAggregatesOverviewDto> Records => VehicleSummaries;
    }
}
