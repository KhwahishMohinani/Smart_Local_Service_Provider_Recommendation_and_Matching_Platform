using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.Application.Dashboard;
using SmartService.Application.Dashboard.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Admin)]
[Route("api/admin/dashboard")]
public sealed class AdminDashboardController : ControllerBase
{
    private readonly IAdminDashboardService _dashboardService;

    public AdminDashboardController(IAdminDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<ActionResult<AdminDashboardResponse>> GetDashboard(
        [FromQuery] string? month,
        CancellationToken cancellationToken)
    {
        var dashboard = await _dashboardService.GetDashboardAsync(month, cancellationToken);
        return Ok(dashboard);
    }
}
