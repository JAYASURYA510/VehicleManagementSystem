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
    }
}
