using AutoMapper;
using FleetPro.API.Data;
using FleetPro.API.DTOs;
using FleetPro.API.IRepository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetPro.API.Controllers
{
    [Route("api/[controller]/{tenantId}")]
    [Authorize]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly IUserRepository userRepository;
        private readonly ApplicationDbContext context;
        private readonly IMapper mapper;

        public UserController(IUserRepository userRepository, ApplicationDbContext context, IMapper mapper)
        {
            this.userRepository = userRepository;
            this.context = context;
            this.mapper = mapper;

        }

        [HttpGet("getUser/{RoleId}")]
        public async Task<List<userDatasDto>> Get(Guid tenantId, int RoleId)
        {
            return await userRepository.getAllUser(tenantId, RoleId);
        }

        [HttpPost("SaveUser")]
        public async Task<UserDetailsDto> newUser(Guid tenantId, UserDetailsDto user)
        {
            return await userRepository.saveUser(tenantId, user);
        }

        [HttpPut("EditUser/{id}")]
        public async Task<IActionResult> update(Guid tenantId, UserDetailsDto user)
        {
            var result = await userRepository.updateUser(tenantId, user);
            if (result == "User updated successfully.")
            {
                return Ok(new
                {
                    success = true,
                    message = "User updated successfully."
                });
            }
            else
            {
                return BadRequest(new
                {
                    success = false,
                    message = result
                });
            }
        }

        [HttpDelete("DeleteUser/{id}")]
        public async Task<IActionResult> delete(Guid tenantId, int id)
        {
            var result = await userRepository.deleteUser(tenantId, id);
            if(result == "User Deleted Successfully")
            {
                return Ok(new
                {
                    success = true,
                    message = "User updated successfully."
                });
            }
            else
            {
                return BadRequest(new
                {
                    success = false,
                    message = result
                });
            }
        }

        [HttpGet("getDriverDetailsOnly")]
        public async Task<List<UserDetailsDto>> GetDriverDetails(Guid tenantId)
        {
           var roleData = await context.RoleMsts.Where(x => x.roleName == "Driver").AsNoTracking().FirstOrDefaultAsync();
           var driverData = await context.UserMaster.Where(x => x.TenantId == tenantId && x.role == roleData.id && x.is_active == true).AsNoTracking().ToListAsync();

           var result = mapper.Map<List<UserDetailsDto>>(driverData);

            if(result == null || result.Count == 0)
            {
                return new List<UserDetailsDto>();
            }

            return result;     
        }

        [HttpGet("getallUserForSelection")]
        public async Task<IActionResult> getAllUser(Guid tenantId)
        {
            try
            {
                var allUser = await context.UserMaster.Where(x => x.TenantId == tenantId).AsNoTracking().Select(
                    x => new
                    {
                        x.userId,
                        x.fullName,
                        x.role
                    }
                ).OrderBy(x => x.userId).ToListAsync();
                if (allUser != null)
            {
                return Ok(new
                {
                    success = true,
                    message = allUser,
                });
            }
            else
            {
                 return BadRequest(new
                {
                    success = false,
                    message = "No Data Found.",
                });
            }
            }
            catch (Exception ex)
            {
                throw new Exception("Exception", ex);
            }
        }

    }

}
