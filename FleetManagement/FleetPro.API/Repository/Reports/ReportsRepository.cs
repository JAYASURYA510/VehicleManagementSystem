using AutoMapper;
using FleetPro.API.Data;
using FleetPro.API.DTOs;
using FleetPro.API.IRepository.IReports;
using Microsoft.EntityFrameworkCore;

namespace FleetPro.API.Repository.Reports
{
    public class ReportsRepository : IReportsRepository
    {
        private readonly ApplicationDbContext context;
        private readonly IMapper mapper;

        public ReportsRepository(ApplicationDbContext context, IMapper mapper)
        {
            this.context = context;
            this.mapper = mapper;
        }

        public async Task<AdvanceSalaryReportSummaryDto> GetAdvanceSalaryReportAsync(Guid tenantId, AdvanceSalaryReportRequestDto request)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request), "Request cannot be null.");
            }

            if (!request.FromDate.HasValue || !request.ToDate.HasValue)
            {
                throw new ArgumentException("FromDate and ToDate are required.");
            }

            if (request.FromDate.Value > request.ToDate.Value)
            {
                throw new ArgumentException("FromDate cannot be greater than ToDate.");
            }

            try
            {
                var fromDate = request.FromDate.Value.Date;
                var toDate = request.ToDate.Value.Date;

                // Use LINQ join feature to combine data for matched records
                var baseQuery = from adv in context.AdvanceSalaries.AsNoTracking()
                                where adv.TenantId == tenantId && adv.IsActive
                                &&  adv.CreatedDate.Value >= fromDate && adv.CreatedDate.Value <= toDate
                                join assign in context.VehicleUserAssignments.AsNoTracking()
                                    on adv.AssignedId equals assign.AssignmentId
                                where assign.TenantId == tenantId
                                join vehicle in context.VehicleMsts.AsNoTracking()
                                    on adv.VehicleId equals vehicle.VehicleId
                                where vehicle.TenantId == tenantId
                                join user in context.UserMaster.AsNoTracking()
                                    on adv.UserId equals user.userId
                                join role in context.RoleMsts.AsNoTracking()
                                    on assign.RoleId equals role.id into roleGroup
                                from role in roleGroup.DefaultIfEmpty()
                                select new
                                {
                                    adv,
                                    assign,
                                    vehicle,
                                    user,
                                    RoleName = role != null ? role.roleName : string.Empty
                                };

                if (request.VehicleId.HasValue && request.VehicleId.Value != Guid.Empty)
                {
                    baseQuery = baseQuery.Where(x => x.adv.VehicleId == request.VehicleId.Value);
                }

                if (request.UserId.HasValue && request.UserId.Value > 0)
                {
                    baseQuery = baseQuery.Where(x => x.adv.UserId == request.UserId.Value);
                }


                // Project directly into DTO to fetch only required fields from database
                var records = await baseQuery
                    .OrderByDescending(x => x.adv.CreatedDate ?? x.assign.FromDate)
                    .Select(x => new AdvanceSalaryReportDto
                    {
                        AdvanceId = x.adv.AdvanceId,
                        AssignedId = x.adv.AssignedId,
                        VehicleId = x.adv.VehicleId,
                        VehicleNumber = x.vehicle.RegistrationNumber,
                        VehicleMake = x.vehicle.Make,
                        VehicleModel = x.vehicle.Model,
                        VehicleTypeId = x.vehicle.VehicleTypeId,
                        UserId = x.adv.UserId,
                        UserName = x.user.fullName,
                        UserPhoneNumber = x.user.phoneNumber,
                        UserEmail = x.user.emailId,
                        RoleId = x.assign.RoleId,
                        RoleName = x.RoleName,
                        TenantId = x.adv.TenantId,
                        AdvanceAmount = x.adv.AdvanceAmount,
                        SalaryAmount = x.adv.SalaryAmount,
                        AssignmentFromDate = x.assign.FromDate,
                        AssignmentToDate = x.assign.ToDate,
                        AssignmentIsActive = x.assign.IsActive,
                        IsActive = x.adv.IsActive,
                        CreatedBy = x.adv.CreatedBy,
                        CreatedDate = x.adv.CreatedDate,
                        UpdatedBy = x.adv.UpdatedBy,
                        UpdatedDate = x.adv.UpdatedDate
                    })
                    .ToListAsync();

                var summary = new AdvanceSalaryReportSummaryDto
                {
                    TotalRecords = records.Count,
                    TotalAdvanceAmount = records.Sum(x => x.AdvanceAmountValue),
                    TotalSalaryAmount = records.Sum(x => x.SalaryAmountValue),
                    Records = records
                };

                return summary;
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while generating advance and salary report.", ex);
            }
        }

        public async Task<DashboardReportSummaryDto> GetDashboardReportAsync(Guid tenantId, DashboardReportRequestDto request)
        {
            request ??= new DashboardReportRequestDto();

            try
            {
                var fromDate = request.FromDate.Date;
                var toDate = request.ToDate.Date;
                var trackingQuery = context.DailyTrackingRecords.AsNoTracking()
                    .Where(x => x.TenantId == tenantId && x.IsDelete != true && x.TripDate >= fromDate && x.TripDate <= toDate);

                if (request.VehicleId.HasValue && request.VehicleId.Value != Guid.Empty)
                {
                    trackingQuery = trackingQuery.Where(x => x.VehicleId == request.VehicleId.Value);
                }


                // 1. Vehicle counts at DB level
                var totalVehicles = await context.VehicleMsts.AsNoTracking()
                    .Where(v => v.TenantId == tenantId)
                    .CountAsync();

                var activeVehicles = await context.VehicleMsts.AsNoTracking()
                    .Where(v => v.TenantId == tenantId && v.IsAvailable)
                    .CountAsync();

                // 2. High-level KPI aggregations calculated directly in database
                var kpiSummary = await trackingQuery
                    .GroupBy(x => 1)
                    .Select(g => new
                    {
                        TotalSpend = g.Sum(x => (x.DieselCost ?? 0m)
                                              + (x.TollCharges ?? 0m)
                                              + (x.WorkshopExpenses ?? 0m)
                                              + (x.TyreMaintenance ?? 0m)
                                              + (x.DriverSalary ?? 0m)
                                              + (x.RtoCharges ?? 0m)
                                              + (x.OtherExpenses ?? 0m)),
                        TotalReturns = g.Sum(x => x.TripRevenue ?? 0m),
                        TotalDieselLitres = g.Sum(x => x.DieselLitres ?? 0m),
                        MileageSum = g.Sum(x => (x.Mileage != null && x.Mileage > 0) ? x.Mileage.Value : 0m),
                        MileageCount = g.Sum(x => (x.Mileage != null && x.Mileage > 0) ? 1 : 0),
                        TotalRecords = g.Count()
                    })
                    .FirstOrDefaultAsync();

                var totalSpend = kpiSummary?.TotalSpend ?? 0m;
                var totalReturns = kpiSummary?.TotalReturns ?? 0m;
                var netProfit = totalReturns - totalSpend;
                var totalDieselLitres = kpiSummary?.TotalDieselLitres ?? 0m;
                var averageMileage = (kpiSummary != null && kpiSummary.MileageCount > 0)
                    ? Math.Round(kpiSummary.MileageSum / kpiSummary.MileageCount, 2)
                    : 0m;
                var totalRecords = kpiSummary?.TotalRecords ?? 0;

                // 3. Financial trends grouped by date at DB level
                var trendData = await trackingQuery
                    .GroupBy(x => x.TripDate.Date)
                    .Select(g => new
                    {
                        Date = g.Key,
                        Spend = g.Sum(x => (x.DieselCost ?? 0m)
                                         + (x.TollCharges ?? 0m)
                                         + (x.WorkshopExpenses ?? 0m)
                                         + (x.TyreMaintenance ?? 0m)
                                         + (x.DriverSalary ?? 0m)
                                         + (x.RtoCharges ?? 0m)
                                         + (x.OtherExpenses ?? 0m)),
                        Returns = g.Sum(x => x.TripRevenue ?? 0m)
                    })
                    .OrderBy(x => x.Date)
                    .ToListAsync();

                var financialTrend = trendData.Select(x => new DashboardFinancialTrendPointDto
                {
                    Label = x.Date.ToString("dd MMM"),
                    Spend = x.Spend,
                    Returns = x.Returns,
                    Profit = x.Returns - x.Spend
                }).ToList();

                // 4. Vehicle Aggregates Overview with LINQ joins at DB level
                var vehicleAggregatesQuery = trackingQuery
                    .GroupBy(track => track.VehicleId)
                    .Select(g => new
                    {
                        VehicleId = g.Key,
                        TotalDiesel = g.Sum(x => x.DieselCost ?? 0m),
                        TotalToll = g.Sum(x => x.TollCharges ?? 0m),
                        TotalWorkshop = g.Sum(x => x.WorkshopExpenses ?? 0m),
                        TotalTyre = g.Sum(x => x.TyreMaintenance ?? 0m),
                        TotalSalary = g.Sum(x => x.DriverSalary ?? 0m),
                        TotalRTO = g.Sum(x => x.RtoCharges ?? 0m),
                        TotalOther = g.Sum(x => x.OtherExpenses ?? 0m),
                        TotalSpend = g.Sum(x => (x.DieselCost ?? 0m)
                                              + (x.TollCharges ?? 0m)
                                              + (x.WorkshopExpenses ?? 0m)
                                              + (x.TyreMaintenance ?? 0m)
                                              + (x.DriverSalary ?? 0m)
                                              + (x.RtoCharges ?? 0m)
                                              + (x.OtherExpenses ?? 0m)),
                        TotalReturns = g.Sum(x => x.TripRevenue ?? 0m),
                        TotalDieselLitres = g.Sum(x => x.DieselLitres ?? 0m),
                        MileageSum = g.Sum(x => (x.Mileage != null && x.Mileage > 0) ? x.Mileage.Value : 0m),
                        MileageCount = g.Sum(x => (x.Mileage != null && x.Mileage > 0) ? 1 : 0),
                        TripCount = g.Count()
                    });

                var activeDriversQuery = from assign in context.VehicleUserAssignments.AsNoTracking()
                                         where assign.TenantId == tenantId && assign.IsActive
                                         join user in context.UserMaster.AsNoTracking()
                                             on assign.UserId equals user.userId
                                         group user.fullName by assign.VehicleId into g
                                         select new
                                         {
                                             VehicleId = g.Key,
                                             DriverName = g.FirstOrDefault()
                                         };

                var listQuery = from agg in vehicleAggregatesQuery
                                join vehicle in context.VehicleMsts.AsNoTracking()
                                    on agg.VehicleId equals vehicle.VehicleId
                                where vehicle.TenantId == tenantId
                                join driver in activeDriversQuery
                                    on vehicle.VehicleId equals driver.VehicleId into driverGroup
                                from driver in driverGroup.DefaultIfEmpty()
                                select new
                                {
                                    agg.VehicleId,
                                    RegistrationNumber = vehicle.RegistrationNumber,
                                    DriverName = driver != null && driver.DriverName != null ? driver.DriverName : "Unassigned",
                                    agg.TotalDiesel,
                                    agg.TotalToll,
                                    agg.TotalWorkshop,
                                    agg.TotalTyre,
                                    agg.TotalSalary,
                                    agg.TotalRTO,
                                    agg.TotalOther,
                                    agg.TotalSpend,
                                    agg.TotalReturns,
                                    agg.TotalDieselLitres,
                                    agg.MileageSum,
                                    agg.MileageCount,
                                    agg.TripCount
                                };

                var rawVehicleList = await listQuery
                    .OrderByDescending(x => x.TotalReturns - x.TotalSpend)
                    .ToListAsync();

                var vehicleSummaries = rawVehicleList.Select(x => new VehicleAggregatesOverviewDto
                {
                    VehicleId = x.VehicleId,
                    RegistrationNumber = x.RegistrationNumber,
                    DriverName = x.DriverName,
                    TotalDiesel = x.TotalDiesel,
                    TotalToll = x.TotalToll,
                    TotalWorkshop = x.TotalWorkshop,
                    TotalInsurance = 0m,
                    TotalTyre = x.TotalTyre,
                    TotalSalary = x.TotalSalary,
                    TotalRTO = x.TotalRTO,
                    TotalOther = x.TotalOther,
                    TotalSpend = x.TotalSpend,
                    TotalReturns = x.TotalReturns,
                    NetProfit = x.TotalReturns - x.TotalSpend,
                    TotalDieselLitres = x.TotalDieselLitres,
                    AverageMileage = x.MileageCount > 0 ? Math.Round(x.MileageSum / x.MileageCount, 2) : 0m,
                    TripCount = x.TripCount
                }).ToList();

                // 5. Vehicle Profitability Distribution
                var profitDistribution = vehicleSummaries
                    .Where(x => x.NetProfit != 0)
                    .Select(x => new DashboardProfitDistributionDto
                    {
                        Label = x.RegistrationNumber,
                        Value = x.NetProfit
                    })
                    .ToList();

                return new DashboardReportSummaryDto
                {
                    TotalVehicles = totalVehicles,
                    ActiveVehicles = activeVehicles,
                    TotalSpend = totalSpend,
                    TotalReturns = totalReturns,
                    NetProfit = netProfit,
                    TotalDieselLitres = totalDieselLitres,
                    AverageMileage = averageMileage,
                    TotalRecords = totalRecords,
                    FinancialTrend = financialTrend,
                    ProfitDistribution = profitDistribution,
                    VehicleSummaries = vehicleSummaries
                };
            }
            catch (Exception ex)
            {
                throw new Exception("An error occurred while generating dashboard report.", ex);
            }
        }
    }
}
