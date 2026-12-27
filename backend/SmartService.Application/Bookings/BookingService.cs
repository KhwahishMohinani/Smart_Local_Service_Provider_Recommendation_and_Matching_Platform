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
        await RefreshAcceptedBookingsAsync(cancellationToken);
        var bookings = await _bookingStore.ListByCustomerAsync(customerUserId, cancellationToken);
        return await BookingMapper.ToResponsesAsync(_bookingStore, _clock, bookings, includeStartOtp: true, cancellationToken);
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
        return await LoadCustomerBookingAsync(bookingId, cancellationToken);
    }

    public async Task<BookingResponse> RegenerateCustomerStartOtpAsync(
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

        EnsureStartWindowIsOpen(booking);
        if (booking.Status != BookingStatus.Accepted)
        {
            throw new RequestValidationException("A start code can only be generated before the job starts.");
        }

        IssueStartOtp(booking);
        await _bookingStore.SaveChangesAsync(cancellationToken);
        return await LoadCustomerBookingAsync(bookingId, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingResponse>> GetProviderBookingsAsync(
        string providerUserId,
        CancellationToken cancellationToken)
    {
        var providerProfileId = await GetRequiredProviderProfileIdAsync(providerUserId, cancellationToken);
        await RefreshAcceptedBookingsAsync(cancellationToken);
        var bookings = await _bookingStore.ListByProviderAsync(providerProfileId, cancellationToken);
        return await BookingMapper.ToResponsesAsync(_bookingStore, _clock, bookings, includeStartOtp: false, cancellationToken);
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

        if (targetStatus == BookingStatus.InProgress)
        {
            throw new RequestValidationException("Enter the customer's 4-digit start code to begin this job.");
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

        return await LoadProviderBookingAsync(bookingId, cancellationToken);
    }

    public async Task<BookingResponse> StartProviderBookingAsync(
        string providerUserId,
        int bookingId,
        StartBookingRequest request,
        CancellationToken cancellationToken)
    {
        var providerProfileId = await GetRequiredProviderProfileIdAsync(providerUserId, cancellationToken);
        var booking = await _bookingStore.FindByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.ProviderProfileId != providerProfileId)
        {
            throw new ResourceNotFoundException("The booking was not found.");
        }

        if (booking.Status != BookingStatus.Accepted)
        {
            throw new RequestValidationException(
                $"A booking that is {Describe(booking.Status)} cannot be marked in progress.");
        }

        EnsureStartWindowIsOpen(booking);
        await EnsureStartOtpAsync(booking, cancellationToken);

        var otp = request.Otp?.Trim() ?? string.Empty;
        if (!BookingStartRules.IsWellFormedOtp(otp))
        {
            throw new RequestValidationException("Enter the 4-digit start code from the customer.");
        }

        if (booking.StartOtpFailedAttempts >= BookingStartRules.MaxFailedAttempts)
        {
            throw new RequestValidationException(
                "Too many incorrect start codes. Ask the customer to generate a new code.");
        }

        if (booking.StartOtp is null || !BookingStartRules.OtpMatches(booking.StartOtp, otp))
        {
            booking.StartOtpFailedAttempts += 1;
            await _bookingStore.SaveChangesAsync(cancellationToken);
            throw new RequestValidationException(
                booking.StartOtpFailedAttempts >= BookingStartRules.MaxFailedAttempts
                    ? "Too many incorrect start codes. Ask the customer to generate a new code."
                    : "The start code is incorrect.");
        }

        await ChangeStatusAsync(booking, BookingStatus.InProgress, BookingActor.Provider, providerUserId, cancellationToken);
        return await LoadProviderBookingAsync(bookingId, cancellationToken);
    }

    public async Task<BookingResponse> MarkProviderBookingPaidAsync(
        string providerUserId,
        int bookingId,
        CancellationToken cancellationToken)
    {
        var providerProfileId = await GetRequiredProviderProfileIdAsync(providerUserId, cancellationToken);
        var booking = await _bookingStore.FindByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.ProviderProfileId != providerProfileId)
        {
            throw new ResourceNotFoundException("The booking was not found.");
        }

        if (booking.Status != BookingStatus.Completed)
        {
            throw new RequestValidationException("Mark the job completed before recording payment.");
        }

        if (booking.PaymentStatus == BookingPaymentStatus.Paid)
        {
            throw new RequestValidationException("This job is already marked paid.");
        }

        var now = _clock.UtcNow;
        if (!await _bookingStore.TryMarkPaidAsync(booking.Id, now, cancellationToken))
        {
            throw new RequestValidationException("This booking was just changed by someone else. Refresh and try again.");
        }

        return await LoadProviderBookingAsync(bookingId, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingResponse>> GetUnpaidCompletedBookingsAsync(
        CancellationToken cancellationToken)
    {
        var bookings = await _bookingStore.ListUnpaidCompletedAsync(cancellationToken);
        return await BookingMapper.ToResponsesAsync(
            _bookingStore,
            _clock,
            bookings,
            includeStartOtp: false,
            cancellationToken);
    }

    public async Task<BookingResponse> MarkAdminBookingPaidAsync(
        string adminUserId,
        int bookingId,
        CancellationToken cancellationToken)
    {
        EnsureUserIsIdentified(adminUserId);
        var booking = await _bookingStore.FindByIdAsync(bookingId, cancellationToken)
            ?? throw new ResourceNotFoundException("The booking was not found.");

        if (booking.Status != BookingStatus.Completed)
        {
            throw new RequestValidationException("Mark the job completed before recording payment.");
        }

        if (booking.PaymentStatus == BookingPaymentStatus.Paid)
        {
            throw new RequestValidationException("This job is already marked paid.");
        }

        var now = _clock.UtcNow;
        if (!await _bookingStore.TryMarkPaidAsync(booking.Id, now, cancellationToken))
        {
            throw new RequestValidationException("This booking was just changed by someone else. Refresh and try again.");
        }

        return await BookingMapper.LoadResponseAsync(
            _bookingStore,
            _clock,
            bookingId,
            includeStartOtp: false,
            cancellationToken);
    }

    public async Task IssueDueStartOtpsAsync(CancellationToken cancellationToken)
    {
        var accepted = await _bookingStore.ListAcceptedForUpdateAsync(cancellationToken);
        var issued = false;
        foreach (var booking in accepted)
        {
            if (!BookingStartRules.IsWindowOpen(_clock.LocalNow, booking.SlotStart, booking.SlotEnd))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(booking.StartOtp))
            {
                continue;
            }

            IssueStartOtp(booking);
            issued = true;
        }

        if (issued)
        {
            await _bookingStore.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task ExpireMissedStartsAsync(CancellationToken cancellationToken)
    {
        var accepted = await _bookingStore.ListAcceptedForUpdateAsync(cancellationToken);
        foreach (var booking in accepted)
        {
            if (!BookingStartRules.HasWindowClosed(_clock.LocalNow, booking.SlotEnd))
            {
                continue;
            }

            await ExpireMissedStartAsync(booking, cancellationToken);
        }
    }

    private async Task RefreshAcceptedBookingsAsync(CancellationToken cancellationToken)
    {
        await ExpireMissedStartsAsync(cancellationToken);
        await IssueDueStartOtpsAsync(cancellationToken);
    }

    private async Task ExpireMissedStartAsync(Booking booking, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        await using var transaction = await _bookingStore.BeginTransactionAsync(cancellationToken);
        if (!await _bookingStore.TryChangeStatusAsync(
                booking.Id,
                BookingStatus.Accepted,
                BookingStatus.Cancelled,
                now,
                cancellationToken))
        {
            return;
        }

        await _bookingStore.AddStatusChangeAsync(
            new BookingStatusChange
            {
                BookingId = booking.Id,
                FromStatus = BookingStatus.Accepted,
                ToStatus = BookingStatus.Cancelled,
                ChangedByUserId = BookingActors.SystemUserId,
                ChangedAtUtc = now
            },
            cancellationToken);

        booking.ServiceRequest.Status = ServiceRequestStatus.Expired;
        booking.StartOtp = null;
        booking.StartOtpFailedAttempts = 0;
        await _bookingStore.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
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

        if (targetStatus is BookingStatus.Cancelled or BookingStatus.InProgress)
        {
            booking.StartOtp = null;
            booking.StartOtpFailedAttempts = 0;
        }

        if (targetStatus == BookingStatus.InProgress)
        {
            booking.StartedAtUtc = now;
        }

        if (targetStatus == BookingStatus.Completed)
        {
            booking.PaymentStatus = BookingPaymentStatus.Unpaid;
            booking.PaidAtUtc = null;
        }

        await _bookingStore.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task EnsureStartOtpAsync(Booking booking, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(booking.StartOtp))
        {
            return;
        }

        IssueStartOtp(booking);
        await _bookingStore.SaveChangesAsync(cancellationToken);
    }

    private static void IssueStartOtp(Booking booking)
    {
        booking.StartOtp = BookingStartRules.GenerateOtp();
        booking.StartOtpFailedAttempts = 0;
    }

    private void EnsureStartWindowIsOpen(Booking booking)
    {
        if (BookingStartRules.IsWindowOpen(_clock.LocalNow, booking.SlotStart, booking.SlotEnd))
        {
            return;
        }

        if (BookingStartRules.HasWindowClosed(_clock.LocalNow, booking.SlotEnd))
        {
            throw new RequestValidationException("The start window for this job has closed.");
        }

        throw new RequestValidationException(
            "This job can be started from 15 minutes before the booked slot.");
    }

    private Task<BookingResponse> LoadCustomerBookingAsync(int bookingId, CancellationToken cancellationToken) =>
        BookingMapper.LoadResponseAsync(_bookingStore, _clock, bookingId, includeStartOtp: true, cancellationToken);

    private Task<BookingResponse> LoadProviderBookingAsync(int bookingId, CancellationToken cancellationToken) =>
        BookingMapper.LoadResponseAsync(_bookingStore, _clock, bookingId, includeStartOtp: false, cancellationToken);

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
