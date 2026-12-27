using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Common.Exceptions;
using SmartService.Application.Common.Time;
using SmartService.Domain.Entities;

namespace SmartService.Application.Bookings;

public sealed class BookingRatingService : IBookingRatingService
{
    private const string AlreadyRatedMessage = "This job has already been rated.";

    private readonly IBookingStore _bookingStore;
    private readonly IBookingRatingStore _ratingStore;
    private readonly IPlatformClock _clock;

    public BookingRatingService(
        IBookingStore bookingStore,
        IBookingRatingStore ratingStore,
        IPlatformClock clock)
    {
        _bookingStore = bookingStore;
        _ratingStore = ratingStore;
        _clock = clock;
    }

    public async Task<BookingResponse> RateCustomerBookingAsync(
        string customerUserId,
        int bookingId,
        RateBookingRequest request,
        CancellationToken cancellationToken)
    {
        EnsureUserIsIdentified(customerUserId);
        var booking = await GetOwnedBookingAsync(customerUserId, bookingId, cancellationToken);
        EnsureBookingCanBeRated(booking);

        if (!BookingRatingRules.HasValidStars(request.Stars))
        {
            throw new RequestValidationException(
                $"Choose a star rating from {BookingRating.MinStars} to {BookingRating.MaxStars}.");
        }

        var comment = BookingRatingRules.NormalizeComment(request.Comment);
        if (!BookingRatingRules.CommentFitsLimit(comment))
        {
            throw new RequestValidationException(
                $"Keep the comment to {BookingRating.CommentMaxLength} characters or fewer.");
        }

        await SaveRatingAndRefreshAverageAsync(booking, request.Stars, comment, cancellationToken);
        return await BookingMapper.LoadResponseAsync(
            _bookingStore,
            _clock,
            bookingId,
            isCustomerView: true,
            cancellationToken);
    }

    private async Task<Booking> GetOwnedBookingAsync(
        string customerUserId,
        int bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingStore.FindByIdAsync(bookingId, cancellationToken);
        if (booking is null || booking.CustomerUserId != customerUserId)
        {
            throw new ResourceNotFoundException("The booking was not found.");
        }

        return booking;
    }

    private static void EnsureBookingCanBeRated(Booking booking)
    {
        if (BookingRatingRules.CanCustomerRate(booking))
        {
            return;
        }

        throw new RequestValidationException(booking.Rating is not null
            ? AlreadyRatedMessage
            : "You can rate a job after it is completed and paid.");
    }

    private async Task SaveRatingAndRefreshAverageAsync(
        Booking booking,
        int stars,
        string? comment,
        CancellationToken cancellationToken)
    {
        await using var transaction = await _ratingStore.BeginTransactionAsync(cancellationToken);
        await _ratingStore.LockAndReloadProviderAsync(booking.ProviderProfile, cancellationToken);
        var rating = new BookingRating
        {
            BookingId = booking.Id,
            CustomerUserId = booking.CustomerUserId,
            ProviderProfileId = booking.ProviderProfileId,
            Stars = stars,
            Comment = comment,
            CreatedAtUtc = _clock.UtcNow
        };
        if (!await _ratingStore.TryAddAsync(rating, cancellationToken))
        {
            throw new RequestValidationException(AlreadyRatedMessage);
        }

        var providerStars = await _ratingStore.ListStarsByProviderAsync(
            booking.ProviderProfileId,
            cancellationToken);
        booking.ProviderProfile.AverageRating = BookingRatingRules.AverageStars(providerStars);
        booking.Rating = rating;
        await _ratingStore.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static void EnsureUserIsIdentified(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ForbiddenAccessException("The current user could not be identified.");
        }
    }
}
