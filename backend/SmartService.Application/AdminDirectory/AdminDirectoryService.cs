using System.Globalization;
using SmartService.Application.AdminDirectory.Dtos;
using SmartService.Application.Bookings;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Common.Time;
using SmartService.Application.ServiceRequests;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.AdminDirectory;

public sealed class AdminDirectoryService : IAdminDirectoryService
{
    public const int MaxSearchLength = 100;

    private const int MinFilterYear = 2000;
    private const int MaxFilterYear = 2100;

    private readonly IAdminDirectoryStore _directoryStore;
    private readonly IPlatformClock _clock;

    public AdminDirectoryService(IAdminDirectoryStore directoryStore, IPlatformClock clock)
    {
        _directoryStore = directoryStore;
        _clock = clock;
    }

    public async Task<PagedResponse<AdminCustomerResponse>> ListCustomersAsync(
        AdminCustomerQuery query,
        CancellationToken cancellationToken)
    {
        var joined = ParseDateRange(query.JoinedFrom, query.JoinedTo);
        var filter = new AdminCustomerFilter(
            ParseFilter<CustomerAccountStatus>(query, "Customer status is not valid."),
            ParseSearch(query.Name),
            ParseSearch(query.Email),
            ParseSearch(query.Mobile),
            new TimeWindow(ToUtc(joined.From), ToUtc(joined.Until)));
        var customers = await _directoryStore.ListCustomersAsync(filter, cancellationToken);
        return ToPagedResponse(
            customers,
            filter.List.Page,
            customer => customer with { JoinedAtUtc = AsUtc(customer.JoinedAtUtc) });
    }

    public async Task<PagedResponse<AdminServiceRequestResponse>> ListServiceRequestsAsync(
        AdminServiceRequestQuery query,
        CancellationToken cancellationToken)
    {
        var filter = ParseServiceFilter<ServiceRequestStatus>(query, "Request status is not valid.");
        var requests = await _directoryStore.ListServiceRequestsAsync(filter, cancellationToken);
        var customerNames = await _directoryStore.GetUserNamesAsync(
            requests.Items.Select(request => request.CustomerUserId),
            cancellationToken);
        return ToPagedResponse(requests, filter.List.Page, request => ToResponse(request, customerNames));
    }

    public async Task<AdminServiceRequestDetailResponse> GetServiceRequestAsync(
        int requestId,
        CancellationToken cancellationToken)
    {
        var request = await _directoryStore.FindServiceRequestAsync(requestId, cancellationToken)
            ?? throw new ResourceNotFoundException("The service request was not found.");
        var customerNames = await _directoryStore.GetUserNamesAsync([request.CustomerUserId], cancellationToken);
        var summary = ToResponse(request, customerNames);
        var bookings = request.Bookings
            .OrderByDescending(booking => booking.CreatedAtUtc)
            .ThenByDescending(booking => booking.Id)
            .Select(booking => new AdminBookingResponse(
                booking.Id,
                request.Id,
                booking.Service.Name,
                booking.Service.Category.Name,
                summary.CustomerId,
                summary.CustomerName,
                booking.ProviderProfileId,
                booking.ProviderProfile.BusinessName,
                summary.Address,
                booking.SlotStart,
                booking.Price,
                booking.Status.ToString(),
                BookingMapper.DescribePaymentStatus(booking)))
            .ToArray();

        return new AdminServiceRequestDetailResponse(
            summary,
            ServiceRequestMapper.FindMatchedBooking(request)?.Id,
            bookings);
    }

    public async Task<PagedResponse<AdminBookingResponse>> ListBookingsAsync(
        AdminBookingQuery query,
        CancellationToken cancellationToken)
    {
        var filter = new AdminBookingFilter(
            ParseServiceFilter<BookingStatus>(query, "Booking status is not valid."),
            ParseOptionalStatus<BookingPaymentStatus>(query.PaymentStatus, "Payment status is not valid."));
        var bookings = await _directoryStore.ListBookingsAsync(filter, cancellationToken);
        var customerNames = await _directoryStore.GetUserNamesAsync(
            bookings.Items.Select(booking => booking.CustomerUserId),
            cancellationToken);
        return ToPagedResponse(bookings, filter.Fields.List.Page, booking => ToResponse(booking, customerNames));
    }

    private DateTime? ToUtc(DateTime? platformLocal) =>
        platformLocal is { } value ? _clock.ToUtc(value) : null;

    private static AdminServiceFilter<TStatus> ParseServiceFilter<TStatus>(
        AdminServiceQuery query,
        string invalidStatusMessage)
        where TStatus : struct, Enum =>
        new(
            ParseFilter<TStatus>(query, invalidStatusMessage),
            ParseSearch(query.Service),
            ParseSearch(query.Customer),
            ParseSearch(query.Provider),
            ParseSearch(query.Address),
            ParseDateRange(query.SlotFrom, query.SlotTo));

    private static TimeWindow ParseDateRange(string? from, string? to)
    {
        var firstDay = ParseOptionalDate(from);
        var lastDay = ParseOptionalDate(to);
        if (firstDay > lastDay)
        {
            throw new RequestValidationException("The start date must be on or before the end date.");
        }

        return new TimeWindow(
            firstDay?.ToDateTime(TimeOnly.MinValue),
            lastDay?.AddDays(1).ToDateTime(TimeOnly.MinValue));
    }

    private static DateOnly? ParseOptionalDate(string? value)
    {
        var text = Normalize(value);
        if (text is null)
        {
            return null;
        }

        if (!DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            || date.Year is < MinFilterYear or > MaxFilterYear)
        {
            throw new RequestValidationException(
                $"Dates must use yyyy-MM-dd and fall between {MinFilterYear} and {MaxFilterYear}.");
        }

        return date;
    }

    private static string? ParseSearch(string? value)
    {
        var search = Normalize(value);
        if (search?.Length > MaxSearchLength)
        {
            throw new RequestValidationException($"Search must be {MaxSearchLength} characters or fewer.");
        }

        return search;
    }

    private static AdminListFilter<TStatus> ParseFilter<TStatus>(AdminListQuery query, string invalidStatusMessage)
        where TStatus : struct, Enum
    {
        return new AdminListFilter<TStatus>(
            ParseSearch(query.Search),
            ParseOptionalStatus<TStatus>(query.Status, invalidStatusMessage),
            Normalize(query.CustomerId),
            PageRequest.Create(query.Page, query.PageSize));
    }

    private static TStatus? ParseOptionalStatus<TStatus>(string? status, string invalidStatusMessage)
        where TStatus : struct, Enum
    {
        var name = Normalize(status);
        if (name is null)
        {
            return null;
        }

        foreach (var candidate in Enum.GetValues<TStatus>())
        {
            if (candidate.ToString().Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        throw new RequestValidationException(invalidStatusMessage);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static PagedResponse<TResponse> ToPagedResponse<TItem, TResponse>(
        PageResult<TItem> result,
        PageRequest page,
        Func<TItem, TResponse> map) =>
        new(result.Items.Select(map).ToArray(), page.Page, page.PageSize, result.TotalCount);

    private static AdminServiceRequestResponse ToResponse(
        ServiceRequest request,
        IReadOnlyDictionary<string, string> customerNames)
    {
        var matchedBooking = ServiceRequestMapper.FindMatchedBooking(request);
        return new AdminServiceRequestResponse(
            request.Id,
            request.Service.Name,
            request.Service.Category.Name,
            request.CustomerUserId,
            customerNames.GetValueOrDefault(request.CustomerUserId, string.Empty),
            request.Description,
            request.Address,
            request.PreferredDate,
            request.PreferredTime,
            request.Service.CustomerPrice,
            request.Status.ToString(),
            matchedBooking?.ProviderProfileId,
            matchedBooking?.ProviderProfile.BusinessName,
            AsUtc(request.CreatedAtUtc));
    }

    private static AdminBookingResponse ToResponse(
        Booking booking,
        IReadOnlyDictionary<string, string> customerNames) =>
        new(
            booking.Id,
            booking.ServiceRequestId,
            booking.Service.Name,
            booking.Service.Category.Name,
            booking.CustomerUserId,
            customerNames.GetValueOrDefault(booking.CustomerUserId, string.Empty),
            booking.ProviderProfileId,
            booking.ProviderProfile.BusinessName,
            booking.ServiceRequest.Address,
            booking.SlotStart,
            booking.Price,
            booking.Status.ToString(),
            BookingMapper.DescribePaymentStatus(booking));

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
