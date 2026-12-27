namespace SmartService.Application.Dashboard.Dtos;

public sealed record AdminDashboardResponse(
    string Month,
    int TotalCustomers,
    int NewCustomersInMonth,
    int TotalProviders,
    int VerifiedProviders,
    int TotalBookings,
    int PendingVerifications,
    IReadOnlyList<DailyBookingActivityResponse> DailyActivity,
    decimal BookingValue,
    decimal CommissionPercent,
    decimal CommissionAmount,
    IReadOnlyList<TopServiceResponse> TopServices,
    IReadOnlyList<PendingProviderResponse> PendingProviders,
    int UnpaidJobs);

public sealed record DailyBookingActivityResponse(
    DateOnly Date,
    int BookingCount,
    decimal BookingValue);

public sealed record TopServiceResponse(
    int ServiceId,
    string ServiceName,
    string CategoryName,
    int BookingCount);

public sealed record PendingProviderResponse(
    int Id,
    string BusinessName,
    string Address,
    bool IsResubmission,
    DateTime? SubmittedAtUtc);
