using SmartService.Application.Common.Exceptions;
using SmartService.Domain.Enums;

namespace SmartService.Application.AdminDirectory;

public sealed record PageRequest(int Page, int PageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int Skip => (Page - 1) * PageSize;

    public static PageRequest Create(int page, int pageSize)
    {
        if (pageSize is < 1 or > MaxPageSize)
        {
            throw new RequestValidationException($"Page size must be between 1 and {MaxPageSize}.");
        }

        if (page < 1 || page > int.MaxValue / pageSize)
        {
            throw new RequestValidationException("Page is not valid.");
        }

        return new PageRequest(page, pageSize);
    }
}

public sealed record PageResult<T>(IReadOnlyList<T> Items, int TotalCount);

public sealed record AdminListFilter<TStatus>(
    string? Search,
    TStatus? Status,
    string? CustomerId,
    PageRequest Page)
    where TStatus : struct, Enum;

/// <summary>
/// An optional half-open time window: <see cref="From"/> is included and <see cref="Until"/> is excluded.
/// </summary>
public sealed record TimeWindow(DateTime? From, DateTime? Until);

public sealed record AdminCustomerFilter(
    AdminListFilter<CustomerAccountStatus> List,
    string? Name,
    string? Email,
    string? Mobile,
    TimeWindow JoinedUtc);

public sealed record AdminServiceFilter<TStatus>(
    AdminListFilter<TStatus> List,
    string? Service,
    string? Customer,
    string? Provider,
    string? Address,
    TimeWindow Slot)
    where TStatus : struct, Enum;

public sealed record AdminBookingFilter(
    AdminServiceFilter<BookingStatus> Fields,
    BookingPaymentStatus? PaymentStatus);

public enum CustomerAccountStatus
{
    Active,
    Inactive
}
