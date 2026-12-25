using SmartService.Application.Catalogue;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Providers;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.ServiceRequests;

public sealed class ServiceRequestService : IServiceRequestService
{
    private const int MaxDescriptionLength = 1000;
    private const int MaxAddressLength = 250;

    // Preferred dates and times are customer wall-clock values in the business time zone (IST).
    private static readonly TimeZoneInfo BusinessTimeZone = FindBusinessTimeZone();

    private readonly IServiceRequestStore _serviceRequestStore;
    private readonly ICatalogueStore _catalogueStore;
    private readonly IGeocodingService _geocodingService;
    private readonly TimeProvider _timeProvider;

    public ServiceRequestService(
        IServiceRequestStore serviceRequestStore,
        ICatalogueStore catalogueStore,
        IGeocodingService geocodingService,
        TimeProvider timeProvider)
    {
        _serviceRequestStore = serviceRequestStore;
        _catalogueStore = catalogueStore;
        _geocodingService = geocodingService;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<ServiceRequestResponse>> GetOwnRequestsAsync(
        string customerUserId,
        CancellationToken cancellationToken)
    {
        EnsureCustomerIsIdentified(customerUserId);

        var requests = await _serviceRequestStore.ListByCustomerAsync(customerUserId, cancellationToken);
        return requests.Select(ServiceRequestMapper.ToResponse).ToArray();
    }

    public async Task<ServiceRequestResponse> GetOwnRequestAsync(
        string customerUserId,
        int requestId,
        CancellationToken cancellationToken)
    {
        var serviceRequest = await GetRequiredOwnRequestAsync(customerUserId, requestId, cancellationToken);
        return ServiceRequestMapper.ToResponse(serviceRequest);
    }

    public async Task<ServiceRequestResponse> CreateOwnRequestAsync(
        string customerUserId,
        SaveServiceRequestRequest request,
        CancellationToken cancellationToken)
    {
        EnsureCustomerIsIdentified(customerUserId);
        ValidateSaveRequest(request);

        var service = await GetAvailableServiceAsync(request.ServiceId, cancellationToken);
        var coordinates = await _geocodingService.GeocodeAsync(request.Address.Trim(), cancellationToken);

        var serviceRequest = new ServiceRequest
        {
            CustomerUserId = customerUserId,
            ServiceId = service.Id,
            Service = service,
            Status = ServiceRequestStatus.Open,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
        };
        ApplyRequestChanges(serviceRequest, request, coordinates);

        await _serviceRequestStore.AddAsync(serviceRequest, cancellationToken);
        await _serviceRequestStore.SaveChangesAsync(cancellationToken);

        return ServiceRequestMapper.ToResponse(serviceRequest);
    }

    public async Task<ServiceRequestResponse> UpdateOwnRequestAsync(
        string customerUserId,
        int requestId,
        SaveServiceRequestRequest request,
        CancellationToken cancellationToken)
    {
        ValidateSaveRequest(request);

        var serviceRequest = await GetRequiredOwnRequestAsync(customerUserId, requestId, cancellationToken);
        EnsureRequestIsOpen(serviceRequest);

        var service = await GetAvailableServiceAsync(request.ServiceId, cancellationToken);
        var coordinates = await ResolveCoordinatesAsync(serviceRequest, request.Address, cancellationToken);

        serviceRequest.ServiceId = service.Id;
        serviceRequest.Service = service;
        ApplyRequestChanges(serviceRequest, request, coordinates);

        await _serviceRequestStore.SaveChangesAsync(cancellationToken);
        return ServiceRequestMapper.ToResponse(serviceRequest);
    }

    public async Task<ServiceRequestResponse> CancelOwnRequestAsync(
        string customerUserId,
        int requestId,
        CancellationToken cancellationToken)
    {
        var serviceRequest = await GetRequiredOwnRequestAsync(customerUserId, requestId, cancellationToken);
        EnsureRequestIsOpen(serviceRequest);

        serviceRequest.Status = ServiceRequestStatus.Cancelled;
        await _serviceRequestStore.SaveChangesAsync(cancellationToken);
        return ServiceRequestMapper.ToResponse(serviceRequest);
    }

    private async Task<ServiceRequest> GetRequiredOwnRequestAsync(
        string customerUserId,
        int requestId,
        CancellationToken cancellationToken)
    {
        EnsureCustomerIsIdentified(customerUserId);

        return await _serviceRequestStore.FindByIdForCustomerAsync(requestId, customerUserId, cancellationToken)
            ?? throw new ResourceNotFoundException("The service request was not found.");
    }

    private async Task<Service> GetAvailableServiceAsync(int serviceId, CancellationToken cancellationToken)
    {
        var service = await _catalogueStore.FindServiceByIdAsync(serviceId, cancellationToken)
            ?? throw new ResourceNotFoundException("The selected service was not found.");

        if (!service.IsActive || !service.Category.IsActive)
        {
            throw new RequestValidationException("The selected service is not available.");
        }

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
        var now = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), BusinessTimeZone).DateTime;
        var today = DateOnly.FromDateTime(now);
        var currentTime = TimeOnly.FromDateTime(now);

        if (preferredDate < today)
        {
            throw new RequestValidationException("Preferred date cannot be in the past.");
        }

        if (preferredDate == today && preferredTime <= currentTime)
        {
            throw new RequestValidationException("Preferred time must be later than the current time.");
        }
    }

    private static void EnsureRequestIsOpen(ServiceRequest serviceRequest)
    {
        if (serviceRequest.Status != ServiceRequestStatus.Open)
        {
            throw new RequestValidationException("Only an open request can be changed.");
        }
    }

    private static void EnsureCustomerIsIdentified(string customerUserId)
    {
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            throw new ForbiddenAccessException("The current customer could not be identified.");
        }
    }

    private static TimeZoneInfo FindBusinessTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
        }
    }
}
