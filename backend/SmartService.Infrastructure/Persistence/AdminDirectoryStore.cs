using Microsoft.EntityFrameworkCore;
using SmartService.Application.AdminDirectory;
using SmartService.Application.AdminDirectory.Dtos;
using SmartService.Application.Bookings;
using SmartService.Application.Common;
using SmartService.Application.ServiceRequests;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;
using SmartService.Infrastructure.Identity;

namespace SmartService.Infrastructure.Persistence;

public sealed class AdminDirectoryStore : IAdminDirectoryStore
{
    private readonly ApplicationDbContext _dbContext;

    public AdminDirectoryStore(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PageResult<AdminCustomerResponse>> ListCustomersAsync(
        AdminCustomerFilter filter,
        CancellationToken cancellationToken)
    {
        var customers = FilterCustomers(_dbContext.QueryCustomers(), filter);
        var page = filter.List.Page;
        var totalCount = await customers.CountAsync(cancellationToken);
        var summaries = await customers
            .OrderByDescending(user => user.CreatedAtUtc)
            .ThenBy(user => user.Id)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .Select(user => new AdminCustomerResponse(
                user.Id,
                user.FullName,
                user.Email ?? string.Empty,
                user.PhoneNumber,
                user.IsActive,
                user.CreatedAtUtc,
                _dbContext.ServiceRequests.Count(request => request.CustomerUserId == user.Id),
                _dbContext.Bookings.Count(booking => booking.CustomerUserId == user.Id)))
            .ToListAsync(cancellationToken);

        return new PageResult<AdminCustomerResponse>(summaries, totalCount);
    }

    public Task<PageResult<ServiceRequest>> ListServiceRequestsAsync(
        AdminServiceFilter<ServiceRequestStatus> filter,
        CancellationToken cancellationToken)
    {
        var requests = FilterServiceRequests(QueryServiceRequests(), filter);
        return ToPageAsync(
            requests.OrderByDescending(request => request.CreatedAtUtc).ThenByDescending(request => request.Id),
            filter.List.Page,
            cancellationToken);
    }

    public Task<ServiceRequest?> FindServiceRequestAsync(int requestId, CancellationToken cancellationToken)
    {
        return QueryServiceRequests()
            .Include(request => request.Bookings)
            .ThenInclude(booking => booking.Service)
            .ThenInclude(service => service.Category)
            .FirstOrDefaultAsync(request => request.Id == requestId, cancellationToken);
    }

    private IQueryable<ServiceRequest> QueryServiceRequests()
    {
        return _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(request => request.Service)
            .ThenInclude(service => service.Category)
            .Include(request => request.Bookings)
            .ThenInclude(booking => booking.ProviderProfile)
            .Include(request => request.Bookings)
            .ThenInclude(booking => booking.StatusChanges)
            .AsSplitQuery();
    }

    public Task<PageResult<Booking>> ListBookingsAsync(
        AdminBookingFilter filter,
        CancellationToken cancellationToken)
    {
        IQueryable<Booking> bookings = _dbContext.Bookings
            .AsNoTracking()
            .Include(booking => booking.Service)
            .ThenInclude(service => service.Category)
            .Include(booking => booking.ServiceRequest)
            .Include(booking => booking.ProviderProfile);

        bookings = FilterByPaymentStatus(FilterBookings(bookings, filter.Fields), filter.PaymentStatus);
        return ToPageAsync(
            bookings.OrderByDescending(booking => booking.SlotStart).ThenByDescending(booking => booking.Id),
            filter.Fields.List.Page,
            cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, string>> GetUserNamesAsync(
        IEnumerable<string> userIds,
        CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToArray();
        return await _dbContext.Users
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName, cancellationToken);
    }

    private static IQueryable<ApplicationUser> FilterCustomers(
        IQueryable<ApplicationUser> customers,
        AdminCustomerFilter filter)
    {
        if (filter.List.Status is { } status)
        {
            var isActive = status == CustomerAccountStatus.Active;
            customers = customers.Where(user => user.IsActive == isActive);
        }

        if (filter.Name is { } name)
        {
            customers = customers.Where(user => user.FullName.Contains(name));
        }

        if (filter.Email is { } email)
        {
            customers = customers.Where(user => user.Email != null && user.Email.Contains(email));
        }

        if (filter.Mobile is { } mobile)
        {
            customers = customers.Where(user => user.PhoneNumber != null && user.PhoneNumber.Contains(mobile));
        }

        if (filter.JoinedUtc.From is { } joinedFrom)
        {
            customers = customers.Where(user => user.CreatedAtUtc >= joinedFrom);
        }

        if (filter.JoinedUtc.Until is { } joinedUntil)
        {
            customers = customers.Where(user => user.CreatedAtUtc < joinedUntil);
        }

        return customers;
    }

    private IQueryable<ServiceRequest> FilterServiceRequests(
        IQueryable<ServiceRequest> requests,
        AdminServiceFilter<ServiceRequestStatus> filter)
    {
        if (filter.List.Status is { } status)
        {
            requests = requests.Where(request => request.Status == status);
        }

        if (filter.List.CustomerId is { } customerId)
        {
            requests = requests.Where(request => request.CustomerUserId == customerId);
        }

        if (filter.Service is { } service)
        {
            requests = requests.Where(request =>
                request.Service.Name.Contains(service) || request.Service.Category.Name.Contains(service));
        }

        if (filter.Customer is { } customer)
        {
            var matchingCustomers = QueryUserIdsMatching(customer);
            requests = requests.Where(request => matchingCustomers.Contains(request.CustomerUserId));
        }

        if (filter.Provider is { } provider)
        {
            requests = FilterByMatchedProvider(requests, provider);
        }

        if (filter.Address is { } address)
        {
            requests = requests.Where(request => request.Address.Contains(address));
        }

        if (filter.Slot.From is { } slotFrom)
        {
            var firstDay = DateOnly.FromDateTime(slotFrom);
            requests = requests.Where(request => request.PreferredDate >= firstDay);
        }

        if (filter.Slot.Until is { } slotUntil)
        {
            var endDay = DateOnly.FromDateTime(slotUntil);
            requests = requests.Where(request => request.PreferredDate < endDay);
        }

        return requests;
    }

    private static IQueryable<ServiceRequest> FilterByMatchedProvider(IQueryable<ServiceRequest> requests, string provider)
    {
        return requests.Where(ExpressionInlining.Expand<ServiceRequest, bool>(request =>
            ExpressionInlining.Apply(MatchedBookingRules.Select, request)!
                .ProviderProfile.BusinessName.Contains(provider)));
    }

    private IQueryable<Booking> FilterBookings(IQueryable<Booking> bookings, AdminServiceFilter<BookingStatus> filter)
    {
        if (filter.List.Status is { } status)
        {
            bookings = bookings.Where(booking => booking.Status == status);
        }

        if (filter.List.CustomerId is { } customerId)
        {
            bookings = bookings.Where(booking => booking.CustomerUserId == customerId);
        }

        if (filter.Service is { } service)
        {
            bookings = bookings.Where(booking =>
                booking.Service.Name.Contains(service) || booking.Service.Category.Name.Contains(service));
        }

        if (filter.Customer is { } customer)
        {
            var matchingCustomers = QueryUserIdsMatching(customer);
            bookings = bookings.Where(booking => matchingCustomers.Contains(booking.CustomerUserId));
        }

        if (filter.Provider is { } provider)
        {
            bookings = bookings.Where(booking => booking.ProviderProfile.BusinessName.Contains(provider));
        }

        if (filter.Address is { } address)
        {
            bookings = bookings.Where(booking => booking.ServiceRequest.Address.Contains(address));
        }

        if (filter.Slot.From is { } slotFrom)
        {
            bookings = bookings.Where(booking => booking.SlotStart >= slotFrom);
        }

        if (filter.Slot.Until is { } slotUntil)
        {
            bookings = bookings.Where(booking => booking.SlotStart < slotUntil);
        }

        return bookings;
    }

    private static IQueryable<Booking> FilterByPaymentStatus(
        IQueryable<Booking> bookings,
        BookingPaymentStatus? paymentStatus) => paymentStatus switch
    {
        BookingPaymentStatus.Unpaid => bookings.Where(BookingPaymentRules.IsUnpaidCompleted),
        BookingPaymentStatus.Paid => bookings.Where(booking =>
            booking.Status == BookingStatus.Completed && booking.PaymentStatus == BookingPaymentStatus.Paid),
        _ => bookings
    };

    private IQueryable<string> QueryUserIdsMatching(string search)
    {
        return _dbContext.Users
            .Where(user => user.FullName.Contains(search) || (user.Email != null && user.Email.Contains(search)))
            .Select(user => user.Id);
    }

    private static async Task<PageResult<T>> ToPageAsync<T>(
        IQueryable<T> orderedQuery,
        PageRequest page,
        CancellationToken cancellationToken)
    {
        var totalCount = await orderedQuery.CountAsync(cancellationToken);
        var items = await orderedQuery
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(cancellationToken);
        return new PageResult<T>(items, totalCount);
    }
}
