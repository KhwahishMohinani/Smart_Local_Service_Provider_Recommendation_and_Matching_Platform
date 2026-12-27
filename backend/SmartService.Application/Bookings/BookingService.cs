using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Common.Time;
using SmartService.Application.Matching;
using SmartService.Application.Notifications;
using SmartService.Domain.Entities;
using SmartService.Domain.Enums;

namespace SmartService.Application.Bookings;

public sealed class BookingService : IBookingService
{
    private const string TooManyStartCodeAttempts =
        "Too many incorrect start codes. Ask the customer to generate a new code.";

    private readonly IBookingStore _bookingStore;
    private readonly IMatchingService _matchingService;
    private readonly IEmailNotificationService _notifications;
    private readonly IPlatformClock _clock;

    public BookingService(
        IBookingStore bookingStore,
        IMatchingService matchingService,
        IEmailNotificationService notifications,
        IPlatformClock clock)
    {
        _bookingStore = bookingStore;
        _matchingService = matchingService;
        _notifications = notifications;
        _clock = clock;
    }

    public async Task<IReadOnlyList<BookingResponse>> GetCustomerBookingsAsync(
        string customerUserId,
        CancellationToken cancellationToken)
    {
        EnsureUserIsIdentified(customerUserId);
        await RefreshAcceptedBookingsAsync(
            await _bookingStore.ListAcceptedForCustomerAsync(customerUserId, serviceRequestId: null, cancellationToken),
            cancellationToken);
        var bookings = await _bookingStore.ListByCustomerAsync(customerUserId, cancellationToken);
        return await BookingMapper.ToResponsesAsync(_bookingStore, _clock, bookings, isCustomerView: true, cancellationToken);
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

        await using (var transaction = await _bookingStore.BeginTransactionAsync(cancellationToken))
        {
            if (!await _bookingStore.TryReplaceStartOtpAsync(booking.Id, BookingStartRules.GenerateOtp(), cancellationToken))
            {
                throw new RequestValidationException("This booking was just changed by someone else.");
            }

            await _notifications.StartCodeIssuedAsync(booking, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return await LoadCustomerBookingAsync(bookingId, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingResponse>> GetProviderBookingsAsync(
        string providerUserId,
        CancellationToken cancellationToken)
    {
        var providerProfileId = await GetRequiredProviderProfileIdAsync(providerUserId, cancellationToken);
        await RefreshAcceptedBookingsAsync(
            await _bookingStore.ListAcceptedForProviderAsync(providerProfileId, cancellationToken),
            cancellationToken);
        var bookings = await _bookingStore.ListByProviderAsync(providerProfileId, cancellationToken);
        return await BookingMapper.ToResponsesAsync(_bookingStore, _clock, bookings, isCustomerView: false, cancellationToken);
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

        var expectedOtp = booking.StartOtp
            ?? throw new RequestValidationException("This booking was just changed by someone else.");

        // Count the attempt before comparing, so parallel guesses cannot exceed the limit.
        if (!await _bookingStore.TryReserveStartOtpAttemptAsync(booking.Id, expectedOtp, cancellationToken))
        {
            throw new RequestValidationException(
                booking.Status == BookingStatus.Accepted
                    && booking.StartOtpFailedAttempts >= BookingStartRules.MaxFailedAttempts
                    ? TooManyStartCodeAttempts
                    : "This booking was just changed by someone else.");
        }

        if (!BookingStartRules.OtpMatches(expectedOtp, otp))
        {
            throw new RequestValidationException(
                booking.StartOtpFailedAttempts >= BookingStartRules.MaxFailedAttempts
                    ? TooManyStartCodeAttempts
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

        return await RecordPaymentAsync(booking, providerUserId, cancellationToken);
    }

    public async Task<IReadOnlyList<BookingResponse>> GetUnpaidCompletedBookingsAsync(
        CancellationToken cancellationToken)
    {
        var bookings = await _bookingStore.ListUnpaidCompletedAsync(cancellationToken);
        return await BookingMapper.ToResponsesAsync(
            _bookingStore,
            _clock,
            bookings,
            isCustomerView: false,
            cancellationToken);
    }

    public Task<BookingResponse> GetAdminBookingAsync(int bookingId, CancellationToken cancellationToken)
    {
        return BookingMapper.LoadResponseAsync(
            _bookingStore,
            _clock,
            bookingId,
            isCustomerView: false,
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

        return await RecordPaymentAsync(booking, adminUserId, cancellationToken);
    }

    public async Task IssueDueStartOtpsAsync(CancellationToken cancellationToken)
    {
        var accepted = await _bookingStore.ListAcceptedForUpdateAsync(cancellationToken);
        await IssueDueStartOtpsAsync(accepted, cancellationToken);
    }

    public async Task ExpireMissedStartsAsync(CancellationToken cancellationToken)
    {
        var accepted = await _bookingStore.ListAcceptedForUpdateAsync(cancellationToken);
        await ExpireMissedStartsAsync(accepted, cancellationToken);
    }

    public async Task ExpireCustomerMissedStartsAsync(
        string customerUserId,
        int? serviceRequestId,
        CancellationToken cancellationToken)
    {
        EnsureUserIsIdentified(customerUserId);
        var accepted = await _bookingStore.ListAcceptedForCustomerAsync(
            customerUserId,
            serviceRequestId,
            cancellationToken);
        await ExpireMissedStartsAsync(accepted, cancellationToken);
    }

    private async Task<BookingResponse> RecordPaymentAsync(
        Booking booking,
        string paidByUserId,
        CancellationToken cancellationToken)
    {
        if (booking.Status != BookingStatus.Completed)
        {
            throw new RequestValidationException("Mark the job completed before recording payment.");
        }

        if (!BookingPaymentRules.IsUnpaid(booking))
        {
            throw new RequestValidationException("This job is already marked paid.");
        }

        await using (var transaction = await _bookingStore.BeginTransactionAsync(cancellationToken))
        {
            if (!await _bookingStore.TryMarkPaidAsync(booking.Id, paidByUserId, _clock.UtcNow, cancellationToken))
            {
                throw new RequestValidationException("This booking was just changed by someone else.");
            }

            await _notifications.BookingPaidAsync(booking, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return await BookingMapper.LoadResponseAsync(
            _bookingStore,
            _clock,
            booking.Id,
            isCustomerView: false,
            cancellationToken);
    }

    private async Task RefreshAcceptedBookingsAsync(
        IReadOnlyList<Booking> accepted,
        CancellationToken cancellationToken)
    {
        await ExpireMissedStartsAsync(accepted, cancellationToken);
        await IssueDueStartOtpsAsync(accepted, cancellationToken);
    }

    private async Task IssueDueStartOtpsAsync(IReadOnlyList<Booking> accepted, CancellationToken cancellationToken)
    {
        foreach (var booking in accepted)
        {
            if (booking.Status != BookingStatus.Accepted
                || !BookingStartRules.IsWindowOpen(_clock.LocalNow, booking.SlotStart, booking.SlotEnd))
            {
                continue;
            }

            await EnsureStartOtpAsync(booking, cancellationToken);
        }
    }

    private async Task ExpireMissedStartsAsync(IReadOnlyList<Booking> accepted, CancellationToken cancellationToken)
    {
        foreach (var booking in accepted)
        {
            if (!BookingStartRules.HasWindowClosed(_clock.LocalNow, booking.SlotEnd))
            {
                continue;
            }

            await ExpireMissedStartAsync(booking, cancellationToken);
        }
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
        await _notifications.BookingStatusChangedAsync(
            booking,
            BookingStatus.Cancelled,
            BookingActor.System,
            cancellationToken);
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
            booking.PaidByUserId = null;
        }

        await _bookingStore.SaveChangesAsync(cancellationToken);
        await _notifications.BookingStatusChangedAsync(booking, targetStatus, actor, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task EnsureStartOtpAsync(Booking booking, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(booking.StartOtp))
        {
            return;
        }

        await using var transaction = await _bookingStore.BeginTransactionAsync(cancellationToken);
        if (await _bookingStore.IssueStartOtpIfMissingAsync(booking.Id, BookingStartRules.GenerateOtp(), cancellationToken))
        {
            await _notifications.StartCodeIssuedAsync(booking, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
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
        BookingMapper.LoadResponseAsync(_bookingStore, _clock, bookingId, isCustomerView: true, cancellationToken);

    private Task<BookingResponse> LoadProviderBookingAsync(int bookingId, CancellationToken cancellationToken) =>
        BookingMapper.LoadResponseAsync(_bookingStore, _clock, bookingId, isCustomerView: false, cancellationToken);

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
