using SmartService.Application.Bookings;
using SmartService.Application.Catalogue;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Common.Time;
using SmartService.Application.Matching;
using SmartService.Application.Providers;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.ServiceRequests;

public sealed class ServiceRequestService : IServiceRequestService
{
    private const int MaxDescriptionLength = 1000;
    private const int MaxAddressLength = 250;

    private readonly IServiceRequestStore _serviceRequestStore;
    private readonly ICatalogueStore _catalogueStore;
    private readonly IGeocodingService _geocodingService;
    private readonly IMatchingService _matchingService;
    private readonly IBookingStore _bookingStore;
    private readonly IBookingService _bookingService;
    private readonly IPlatformClock _clock;

    public ServiceRequestService(
        IServiceRequestStore serviceRequestStore,
        ICatalogueStore catalogueStore,
        IGeocodingService geocodingService,
        IMatchingService matchingService,
        IBookingStore bookingStore,
        IBookingService bookingService,
        IPlatformClock clock)
    {
        _serviceRequestStore = serviceRequestStore;
        _catalogueStore = catalogueStore;
        _geocodingService = geocodingService;
        _matchingService = matchingService;
        _bookingStore = bookingStore;
        _bookingService = bookingService;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ServiceRequestResponse>> GetOwnRequestsAsync(
        string customerUserId,
        CancellationToken cancellationToken)
    {
        ServiceRequestGuard.EnsureCustomerIsIdentified(customerUserId);
        await _bookingService.ExpireCustomerMissedStartsAsync(customerUserId, serviceRequestId: null, cancellationToken);

        var requests = await _serviceRequestStore.ListByCustomerAsync(customerUserId, cancellationToken);
        return requests.Select(ServiceRequestMapper.ToResponse).ToArray();
    }

    public async Task<ServiceRequestResponse> GetOwnRequestAsync(
        string customerUserId,
        int requestId,
        CancellationToken cancellationToken)
    {
        ServiceRequestGuard.EnsureCustomerIsIdentified(customerUserId);
        await _bookingService.ExpireCustomerMissedStartsAsync(customerUserId, requestId, cancellationToken);
        var serviceRequest = await _serviceRequestStore.GetRequiredOwnRequestAsync(customerUserId, requestId, cancellationToken);
        return ServiceRequestMapper.ToResponse(serviceRequest);
    }

    public async Task<ServiceRequestResponse> CreateOwnRequestAsync(
        string customerUserId,
        SaveServiceRequestRequest request,
        CancellationToken cancellationToken)
    {
        ServiceRequestGuard.EnsureCustomerIsIdentified(customerUserId);
        ValidateSaveRequest(request);
        await EnsureCustomerHasNoUnpaidCompletedBookingAsync(customerUserId, cancellationToken);

        var service = await GetAvailableServiceAsync(request.ServiceId, cancellationToken);
        var coordinates = await _geocodingService.GeocodeAsync(request.Address.Trim(), cancellationToken);

        var serviceRequest = new ServiceRequest
        {
            CustomerUserId = customerUserId,
            ServiceId = service.Id,
            Service = service,
            Status = ServiceRequestStatus.Matching,
            CreatedAtUtc = _clock.UtcNow
        };
        ApplyRequestChanges(serviceRequest, request, coordinates);

        await using (var transaction = await _serviceRequestStore.BeginTransactionAsync(cancellationToken))
        {
            await _serviceRequestStore.AddAsync(serviceRequest, cancellationToken);
            await _serviceRequestStore.SaveChangesAsync(cancellationToken);
            await _matchingService.StartMatchingAsync(serviceRequest, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return ServiceRequestMapper.ToResponse(serviceRequest);
    }

    public async Task<ServiceRequestResponse> UpdateOwnRequestAsync(
        string customerUserId,
        int requestId,
        SaveServiceRequestRequest request,
        CancellationToken cancellationToken)
    {
        ValidateSaveRequest(request);

        var serviceRequest = await _serviceRequestStore.GetRequiredOwnRequestAsync(customerUserId, requestId, cancellationToken);
        EnsureRequestIsChangeable(serviceRequest);

        var service = await GetAvailableServiceAsync(request.ServiceId, cancellationToken);
        var coordinates = await ResolveCoordinatesAsync(serviceRequest, request.Address, cancellationToken);

        serviceRequest.ServiceId = service.Id;
        serviceRequest.Service = service;
        ApplyRequestChanges(serviceRequest, request, coordinates);

        await using (var transaction = await _serviceRequestStore.BeginTransactionAsync(cancellationToken))
        {
            await SaveChangeAsync(serviceRequest, cancellationToken);
            await _matchingService.WithdrawLiveOfferAsync(serviceRequest, cancellationToken);
            await _matchingService.StartMatchingAsync(serviceRequest, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        var savedRequest = await _serviceRequestStore.GetRequiredOwnRequestAsync(customerUserId, serviceRequest.Id, cancellationToken);
        return ServiceRequestMapper.ToResponse(savedRequest);
    }

    public async Task<ServiceRequestResponse> CancelOwnRequestAsync(
        string customerUserId,
        int requestId,
        CancellationToken cancellationToken)
    {
        var serviceRequest = await _serviceRequestStore.GetRequiredOwnRequestAsync(customerUserId, requestId, cancellationToken);
        EnsureRequestIsChangeable(serviceRequest);

        serviceRequest.Status = ServiceRequestStatus.Cancelled;
        await using (var transaction = await _serviceRequestStore.BeginTransactionAsync(cancellationToken))
        {
            await SaveChangeAsync(serviceRequest, cancellationToken);
            await _matchingService.WithdrawLiveOfferAsync(serviceRequest, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return ServiceRequestMapper.ToResponse(serviceRequest);
    }

    private async Task EnsureCustomerHasNoUnpaidCompletedBookingAsync(
        string customerUserId,
        CancellationToken cancellationToken)
    {
        if (await _bookingStore.HasUnpaidCompletedBookingAsync(customerUserId, cancellationToken))
        {
            throw new RequestValidationException(
                "You have a completed job that is still unpaid. Pay the provider offline before sending a new request.");
        }
    }

    private async Task SaveChangeAsync(ServiceRequest serviceRequest, CancellationToken cancellationToken)
    {
        try
        {
            await _serviceRequestStore.SaveChangeAsync(serviceRequest, cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            var currentStatus = await _serviceRequestStore.GetStatusAsync(serviceRequest.Id, cancellationToken);
            if (currentStatus == ServiceRequestStatus.Booked)
            {
                throw new RequestValidationException(
                    "A provider has just accepted this request. Manage it from your bookings instead.");
            }

            throw;
        }
    }

    private async Task<Service> GetAvailableServiceAsync(int serviceId, CancellationToken cancellationToken)
    {
        var service = await _catalogueStore.FindServiceByIdAsync(serviceId, cancellationToken)
            ?? throw new ResourceNotFoundException("The selected service was not found.");

        ServiceRequestGuard.EnsureServiceIsAvailable(service);
        return service;
    }

    private async Task<GeoCoordinate> ResolveCoordinatesAsync(
        ServiceRequest existingRequest,
        string address,
        CancellationToken cancellationToken)
    {
        var trimmedAddress = address.Trim();
        if (string.Equals(existingRequest.Address, trimmedAddress, StringComparison.OrdinalIgnoreCase))
        {
            return new GeoCoordinate(existingRequest.Latitude, existingRequest.Longitude);
        }

        return await _geocodingService.GeocodeAsync(trimmedAddress, cancellationToken);
    }

    private static void ApplyRequestChanges(
        ServiceRequest serviceRequest,
        SaveServiceRequestRequest request,
        GeoCoordinate coordinates)
    {
        serviceRequest.Description = request.Description.Trim();
        serviceRequest.Address = request.Address.Trim();
        serviceRequest.Latitude = coordinates.Latitude;
        serviceRequest.Longitude = coordinates.Longitude;
        serviceRequest.PreferredDate = request.PreferredDate;
        serviceRequest.PreferredTime = request.PreferredTime;
    }

    private void ValidateSaveRequest(SaveServiceRequestRequest request)
    {
        if (request.ServiceId <= 0)
        {
            throw new RequestValidationException("Select a service.");
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            throw new RequestValidationException("Describe the problem.");
        }

        if (request.Description.Trim().Length > MaxDescriptionLength)
        {
            throw new RequestValidationException("The problem description is too long.");
        }

        if (string.IsNullOrWhiteSpace(request.Address))
        {
            throw new RequestValidationException("Service address is required.");
        }

        if (request.Address.Trim().Length > MaxAddressLength)
        {
            throw new RequestValidationException("Service address is too long.");
        }

        EnsurePreferredSlotIsUpcoming(request.PreferredDate, request.PreferredTime);
    }

    private void EnsurePreferredSlotIsUpcoming(DateOnly preferredDate, TimeOnly preferredTime)
    {
        var now = _clock.LocalNow;
        var today = DateOnly.FromDateTime(now);

        if (preferredDate < today)
        {
            throw new RequestValidationException("Preferred date cannot be in the past.");
        }

        if (preferredDate > today.AddDays(MatchingTimeRules.MaxBookingDaysAhead))
        {
            throw new RequestValidationException(
                $"Choose a date within the next {MatchingTimeRules.MaxBookingDaysAhead} days.");
        }

        if (!MatchingTimeRules.IsWholeHour(preferredTime))
        {
            throw new RequestValidationException("Choose a preferred time on the hour, such as 10:00 or 11:00.");
        }

        var slotStartUtc = _clock.ToUtc(preferredDate.ToDateTime(preferredTime));
        if (!MatchingTimeRules.HasMinimumLeadTime(_clock.UtcNow, slotStartUtc))
        {
            throw new RequestValidationException(
                $"Choose a time at least {MatchingTimeRules.Describe(MatchingTimeRules.MinimumLeadTime)} from now so a provider has time to confirm.");
        }
    }

    private static void EnsureRequestIsChangeable(ServiceRequest serviceRequest)
    {
        if (serviceRequest.Status is not (ServiceRequestStatus.Matching or ServiceRequestStatus.NoProviderFound))
        {
            throw new RequestValidationException(serviceRequest.Status switch
            {
                ServiceRequestStatus.Booked => "This request is already booked. Manage it from your bookings instead.",
                ServiceRequestStatus.Expired =>
                    "This request expired because its time slot has passed. Create a new request instead.",
                _ => "Only a request that is still being matched can be changed."
            });
        }
    }
}
