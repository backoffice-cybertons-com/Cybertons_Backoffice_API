using Microsoft.AspNetCore.Mvc;
using SoftBook.Application.Interfaces;
using SoftBook.Domain.Helpers;
using SoftBook.Domain.DTOs;
using SoftBook.Domain.RepositoryInterfaces;
using System;
using System.Threading.Tasks;

namespace SoftBook.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;
        private readonly ISystemLogRepository _systemLogRepository;
        private readonly IUserRepository _userRepository;
        private readonly ITenantProvider _tenantProvider;

        public DashboardController(
            IDashboardService dashboardService,
            ISystemLogRepository systemLogRepository,
            IUserRepository userRepository,
            ITenantProvider tenantProvider)
        {
            _dashboardService = dashboardService;
            _systemLogRepository = systemLogRepository;
            _userRepository = userRepository;
            _tenantProvider = tenantProvider;
        }

        [HttpPost]
        public async Task<IActionResult> GetDashboardData([FromBody] DashboardRequestDto request)
        {
            if (request.CompanyId <= 0)
            {
                return BadRequest(new { message = "CompanyId is required." });
            }

            try
            {
                var resultJson = await _dashboardService.GetDashboardDataAsync(request);
                return Content(resultJson, "application/json");
            }
            catch (System.Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while fetching dashboard data.", details = ex.Message });
            }
        }

        [HttpPost("outstanding-weekly-terms-details")]
        public async Task<IActionResult> GetOutstandingWeeklyTermsDetails([FromBody] WeeklyTermsDetailsRequestDto request)
        {
            if (request == null || request.CompanyId <= 0)
            {
                return BadRequest(new { message = "CompanyId is required." });
            }

            if (request.AsOfDate == default)
            {
                return BadRequest(new { message = "As of date is required." });
            }

            if (string.IsNullOrWhiteSpace(request.TermsRange))
            {
                return BadRequest(new { message = "Terms range is required." });
            }

            try
            {
                var rows = await _dashboardService.GetOutstandingWeeklyTermsDetailsAsync(
                    request.CompanyId,
                    request.AsOfDate,
                    string.IsNullOrWhiteSpace(request.PartyType) ? "Customer" : request.PartyType,
                    request.TermsRange);
                return Ok(rows);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while fetching weekly terms details.", details = ex.Message });
            }
        }

        [HttpPost("cash-bank-party-details")]
        public async Task<IActionResult> GetCashBankPartyDetails([FromBody] CashBankPartyDetailsRequestDto request)
        {
            if (request == null || request.CompanyId <= 0)
            {
                return BadRequest(new { message = "CompanyId is required." });
            }

            if (string.IsNullOrWhiteSpace(request.AccountGroup))
            {
                return BadRequest(new { message = "Account group is required." });
            }

            if (request.FromDate.Date > request.ToDate.Date)
            {
                return BadRequest(new { message = "From date cannot be after to date." });
            }

            try
            {
                var rows = await _dashboardService.GetCashBankPartyDetailsAsync(
                    request.CompanyId,
                    request.FromDate,
                    request.ToDate,
                    request.AccountGroup);
                return Ok(rows);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while fetching cash bank party details.", details = ex.Message });
            }
        }

        /// <summary>
        /// Admin-only: per-user activity counts for the selected date range.
        /// </summary>
        [HttpGet("system-log-datewise")]
        public async Task<IActionResult> GetSystemLogDatewise(
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null)
        {
            var companyId = _tenantProvider.CompanyId ?? 0;
            var userId = _tenantProvider.UserId ?? 0;
            if (companyId <= 0 || userId <= 0)
            {
                return BadRequest(new { message = "Company and user context are required." });
            }

            var roleName = await _userRepository.GetUserRoleNameAsync(userId, companyId);
            if (!string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            var to = (toDate ?? DashboardDateHelper.GetBusinessToday()).Date;
            var from = (fromDate ?? to).Date;
            if (from > to)
            {
                return BadRequest(new { message = "From date cannot be after to date." });
            }

            try
            {
                var rows = await _systemLogRepository.GetDatewiseSummaryAsync(companyId, from, to);
                return Ok(rows);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to load system log summary.", details = ex.Message });
            }
        }

        /// <summary>
        /// Admin-only: paginated Add/Edit/Delete detail rows for a user in the selected date range.
        /// </summary>
        [HttpGet("system-log-user-details")]
        public async Task<IActionResult> GetSystemLogUserDetails(
            [FromQuery] int userId,
            [FromQuery] string actionType,
            [FromQuery] DateTime? fromDate = null,
            [FromQuery] DateTime? toDate = null,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 5)
        {
            var companyId = _tenantProvider.CompanyId ?? 0;
            var currentUserId = _tenantProvider.UserId ?? 0;
            if (companyId <= 0 || currentUserId <= 0)
            {
                return BadRequest(new { message = "Company and user context are required." });
            }

            if (userId <= 0)
            {
                return BadRequest(new { message = "UserId is required." });
            }

            if (string.IsNullOrWhiteSpace(actionType))
            {
                return BadRequest(new { message = "ActionType is required." });
            }

            var normalizedAction = actionType.Trim();
            if (!string.Equals(normalizedAction, "Add", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(normalizedAction, "Edit", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(normalizedAction, "Delete", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = "ActionType must be Add, Edit, or Delete." });
            }

            // Match values written by SystemLogHelper (Add/Edit/Delete).
            normalizedAction = char.ToUpperInvariant(normalizedAction[0]) + normalizedAction.Substring(1).ToLowerInvariant();

            var roleName = await _userRepository.GetUserRoleNameAsync(currentUserId, companyId);
            if (!string.Equals(roleName, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            var to = (toDate ?? DashboardDateHelper.GetBusinessToday()).Date;
            var from = (fromDate ?? to).Date;
            if (from > to)
            {
                return BadRequest(new { message = "From date cannot be after to date." });
            }

            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 5;
            if (pageSize > 100) pageSize = 100;

            try
            {
                var rows = await _systemLogRepository.GetUserDetailsAsync(
                    companyId,
                    userId,
                    from,
                    to,
                    normalizedAction,
                    pageNumber,
                    pageSize);
                return Ok(rows);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to load system log details.", details = ex.Message });
            }
        }
    }
}
