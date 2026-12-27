using SmartService.Application.Dashboard.Dtos;

namespace SmartService.Application.Dashboard;

public interface IAdminDashboardService
{
    /// <summary>
    /// Platform totals plus the booking activity of <paramref name="month"/> (yyyy-MM, or empty for the current month).
    /// </summary>
    Task<AdminDashboardResponse> GetDashboardAsync(string? month, CancellationToken cancellationToken);
}
