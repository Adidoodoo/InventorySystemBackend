using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace InventorySystemBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly JwtService jwtService;
        private readonly DatabaseContext dbContext;

        public AuthController(JwtService jwtService, DatabaseContext dbContext)
        {
            this.jwtService = jwtService;
            this.dbContext = dbContext;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDTO dto)
        {
            var result = await jwtService.Authenticate(dto);
            if (result == null) return Unauthorized("Invalid credentials");
            return Ok(result);
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] AddEmployeeDTO dto)
        {
            var existingUser = await dbContext.EmployeeAuths.FirstOrDefaultAsync(u => u.email == dto.email);
            if (existingUser != null) return BadRequest("Email is already registered.");

            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var newProfile = new EmployeeProfiles
                {
                    branch_id = dto.branch_id,
                    first_name = dto.first_name,
                    last_name = dto.last_name,
                    middle_name = dto.middle_name,
                    employee_full_name = $"{dto.first_name} {dto.middle_name} {dto.last_name}".Replace("  ", " ").Trim(),
                    contact_number = dto.contact_number,
                    address = dto.address,
                    employee_shift = dto.employee_shift ?? "Morning",
                    employee_profile_picture = dto.employee_profile_picture ?? "",
                    account_created = DateTime.UtcNow
                };

                dbContext.EmployeeProfiles.Add(newProfile);
                await dbContext.SaveChangesAsync();

                var passwordHasher = new PasswordHasher<EmployeeAuths>();
                var newAuth = new EmployeeAuths
                {
                    employee_id = newProfile.employee_id,
                    email = dto.email,
                    employee_role = dto.employee_role,
                    auth_provider = "local",
                    password_status = "active",
                    account_status = "active",
                    created_at = DateTime.UtcNow
                };

                newAuth.password_hash = passwordHasher.HashPassword(newAuth, "ZFranco123!");
                dbContext.EmployeeAuths.Add(newAuth);
                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();
                return Ok(new { message = "Account successfully created!", employee_id = newProfile.employee_id });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        // 🔧 NEW: Endpoint to update existing user details (Called by EditAccountModal.jsx)
        [HttpPut("users/{id:int}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] AddEmployeeDTO dto)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                // 1. Update Profile Table
                var profile = await dbContext.EmployeeProfiles.FirstOrDefaultAsync(p => p.employee_id == id);
                if (profile == null) return NotFound("Employee profile not found.");

                profile.first_name = dto.first_name;
                profile.last_name = dto.last_name;
                profile.middle_name = dto.middle_name;
                profile.employee_full_name = $"{dto.first_name} {dto.middle_name} {dto.last_name}".Replace("  ", " ").Trim();
                profile.contact_number = dto.contact_number;
                profile.address = dto.address;
                profile.branch_id = dto.branch_id;

                // 2. Update Auth Table (for Role or Email changes)
                var auth = await dbContext.EmployeeAuths.FirstOrDefaultAsync(a => a.employee_id == id);
                if (auth != null)
                {
                    auth.email = dto.email;
                    auth.employee_role = dto.employee_role;
                }

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new { message = "Account updated successfully!" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await dbContext.EmployeeAuths
                .AsNoTracking()
                .Include(a => a.Employee)
                    .ThenInclude(e => e.Branch)
                .Select(a => new {
                    id = a.employee_id,
                    email = a.email,
                    name = a.Employee.employee_full_name,
                    first_name = a.Employee.first_name ?? a.Employee.employee_full_name,
                    last_name = a.Employee.last_name ?? "",
                    middle_name = a.Employee.middle_name ?? "",
                    contact_no = a.Employee.contact_number,
                    address = a.Employee.address,
                    role = a.employee_role,
                    branch_id = a.Employee.branch_id,
                    branch = a.Employee.Branch != null ? a.Employee.Branch.branch_location : "Unknown",
                    status = a.account_status,
                    date_created = a.created_at
                })
                .ToListAsync();

            return Ok(users);
        }

        [HttpPatch("users/{id:int}/reset-password")]
        public async Task<IActionResult> ResetPassword(int id)
        {
            var auth = await dbContext.EmployeeAuths.FirstOrDefaultAsync(a => a.employee_id == id);
            if (auth == null) return NotFound("User not found.");

            var passwordHasher = new PasswordHasher<EmployeeAuths>();
            auth.password_hash = passwordHasher.HashPassword(auth, "ZFranco123!");
            await dbContext.SaveChangesAsync();

            return Ok(new { message = "Password reset successfully." });
        }

        [HttpPatch("users/{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest request)
        {
            var auth = await dbContext.EmployeeAuths.FirstOrDefaultAsync(a => a.employee_id == id);
            if (auth == null) return NotFound("User not found.");

            auth.account_status = request.status;
            await dbContext.SaveChangesAsync();

            return Ok(new { message = $"Status updated to {request.status}." });
        }

        public class UpdateStatusRequest
        {
            public string status { get; set; }
        }
    }
}