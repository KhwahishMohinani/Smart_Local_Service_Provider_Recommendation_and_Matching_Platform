namespace SmartService.Application.AdminDirectory.Dtos;

public abstract class AdminListQuery
{
    public string? Search { get; set; }

    public string? Status { get; set; }

    public string? CustomerId { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = PageRequest.DefaultPageSize;
}

public sealed class AdminCustomerQuery : AdminListQuery
{
    public string? Name { get; set; }

    public string? Email { get; set; }

    public string? Mobile { get; set; }

    public string? JoinedFrom { get; set; }

    public string? JoinedTo { get; set; }
}

public abstract class AdminServiceQuery : AdminListQuery
{
    public string? Service { get; set; }

    public string? Customer { get; set; }

    public string? Provider { get; set; }

    public string? Address { get; set; }

    public string? SlotFrom { get; set; }

    public string? SlotTo { get; set; }
}

public sealed class AdminServiceRequestQuery : AdminServiceQuery
{
}

public sealed class AdminBookingQuery : AdminServiceQuery
{
    public string? PaymentStatus { get; set; }
}

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record AdminCustomerResponse(
    string Id,
    string FullName,
    string Email,
    string? MobileNumber,
    bool IsActive,
    DateTime JoinedAtUtc,
    int RequestCount,
    int BookingCount);

public sealed record AdminServiceRequestResponse(
    int Id,
    string ServiceName,
    string CategoryName,
    string CustomerId,
    string CustomerName,
    string Description,
    string Address,
    DateOnly PreferredDate,
    TimeOnly PreferredTime,
    decimal CustomerPrice,
    string Status,
    int? ProviderProfileId,
    string? ProviderBusinessName,
    DateTime CreatedAtUtc);

public sealed record AdminServiceRequestDetailResponse(
    AdminServiceRequestResponse Request,
    int? MatchedBookingId,
    IReadOnlyList<AdminBookingResponse> Bookings);

public sealed record AdminBookingResponse(
    int Id,
    int ServiceRequestId,
    string ServiceName,
    string CategoryName,
    string CustomerId,
    string CustomerName,
    int ProviderProfileId,
    string ProviderBusinessName,
    string Address,
    DateTime SlotStart,
    decimal Price,
    string Status,
    string? PaymentStatus);
