using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Common.Time;
using SmartService.Application.Matching;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Bookings;

public sealed class BookingService : IBookingService
{
    private readonly IBookingStore _bookingStore;
    private readonly IMatchingService _matchingService;
    private readonly IPlatformClock _clock;

    public BookingService(IBookingStore bookingStore, IMatchingService matchingService, IPlatformClock clock)
    {
        _bookingStore = bookingStore;
        _matchingService = matchingService;
        _clock = clock;
    }

    public async Task<IReadOnlyList<BookingResponse>> GetCustomerBookingsAsync(
        string customerUserId,
        CancellationToken cancellationToken)
    {
        EnsureUserIsIdentified(customerUserId);
        var bookings = await _bookingStore.ListByCustomerAsync(customerUserId, cancellationToken);
        return await BookingMapper.ToResponsesAsync(_bookingStore, bookings, cancellationToken);
    }

    public async Task<BookingResponse> CancelCustomerBookingAsync(
        string customerUserId,
        int bookingId,
        CancellationToken cancellationToken)
    {
        EnsureUserIsIdentified(customerUserId);
        var booking = await _bookingStore.FindByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.CustomerUserId != customerUserId)
        {
            throw new ResourceNotFoundException("The booking was not found.");
        }

        await ChangeStatusAsync(booking, BookingStatus.Cancelled, BookingActor.Customer, customerUserId, cancellationToken);
        return await BookingMapper.LoadResponseAsync(_bookingStore, bookingId, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingResponse>> GetProviderBookingsAsync(
        string providerUserId,
        CancellationToken cancellationToken)
    {
        var providerProfileId = await GetRequiredProviderProfileIdAsync(providerUserId, cancellationToken);
        var bookings = await _bookingStore.ListByProviderAsync(providerProfileId, cancellationToken);
        return await BookingMapper.ToResponsesAsync(_bookingStore, bookings, cancellationToken);
    }

    public async Task<BookingResponse> UpdateProviderBookingStatusAsync(
        string providerUserId,
        int bookingId,
        UpdateBookingStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<BookingStatus>(request.Status, ignoreCase: true, out var targetStatus)
            || !Enum.IsDefined(targetStatus))
        {
            throw new RequestValidationException("Choose a valid booking status.");
        }

        var providerProfileId = await GetRequiredProviderProfileIdAsync(providerUserId, cancellationToken);
        var booking = await _bookingStore.FindByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.ProviderProfileId != providerProfileId)
        {
            throw new ResourceNotFoundException("The booking was not found.");
        }

        await using (var transaction = await _bookingStore.BeginTransactionAsync(cancellationToken))
        {
            await ChangeStatusAsync(booking, targetStatus, BookingActor.Provider, providerUserId, cancellationToken);

            if (targetStatus == BookingStatus.Cancelled)
            {
                await _matchingService.ResumeMatchingAsync(booking.ServiceRequestId, cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }

        return await BookingMapper.LoadResponseAsync(_bookingStore, bookingId, cancellationToken);
    }

    private async Task ChangeStatusAsync(
        Booking booking,
        BookingStatus targetStatus,
        BookingActor actor,
        string actorUserId,
        CancellationToken cancellationToken)
    {
        var fromStatus = booking.Status;
        if (!BookingStateMachine.CanChange(fromStatus, targetStatus, actor))
        {
            throw new RequestValidationException(
                $"A booking that is {Describe(fromStatus)} cannot be marked {Describe(targetStatus)}.");
        }

        var now = _clock.UtcNow;
        await using var transaction = await _bookingStore.BeginTransactionAsync(cancellationToken);
        if (!await _bookingStore.TryChangeStatusAsync(booking.Id, fromStatus, targetStatus, now, cancellationToken))
        {
            throw new RequestValidationException("This booking was just changed by someone else.");
        }

        await _bookingStore.AddStatusChangeAsync(
            new BookingStatusChange
            {
                BookingId = booking.Id,
                FromStatus = fromStatus,
                ToStatus = targetStatus,
                ChangedByUserId = actorUserId,
                ChangedAtUtc = now
            },
            cancellationToken);

        if (targetStatus == BookingStatus.Cancelled)
        {
            // A customer cancelling ends the request. A provider cancelling hands it back to
            // matching, which ResumeMatchingAsync picks up in the same transaction.
            booking.ServiceRequest.Status = actor == BookingActor.Customer
                ? ServiceRequestStatus.Cancelled
                : ServiceRequestStatus.Matching;
        }

        await _bookingStore.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<int> GetRequiredProviderProfileIdAsync(string providerUserId, CancellationToken cancellationToken)
    {
        EnsureUserIsIdentified(providerUserId);
        return await _bookingStore.FindProviderProfileIdAsync(providerUserId, cancellationToken)
            ?? throw new ResourceNotFoundException("The provider profile was not found.");
    }

    private static string Describe(BookingStatus status) => status switch
    {
        BookingStatus.InProgress => "in progress",
        _ => status.ToString().ToLowerInvariant()
    };

    private static void EnsureUserIsIdentified(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ForbiddenAccessException("The current user could not be identified.");
        }
    }
}
