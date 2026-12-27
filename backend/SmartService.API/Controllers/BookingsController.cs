using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.API.Extensions;
using SmartService.Application.Bookings;
using SmartService.Application.Bookings.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Customer)]
[Route("api/bookings")]
public sealed class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;
    private readonly IBookingRatingService _bookingRatingService;

    public BookingsController(IBookingService bookingService, IBookingRatingService bookingRatingService)
    {
        _bookingService = bookingService;
        _bookingRatingService = bookingRatingService;
    }

    [HttpGet("my-bookings")]
    public async Task<ActionResult<IReadOnlyList<BookingResponse>>> GetOwnBookings(
        CancellationToken cancellationToken)
    {
        var bookings = await _bookingService.GetCustomerBookingsAsync(User.GetUserId(), cancellationToken);
        return Ok(bookings);
    }

    [HttpPost("{bookingId:int}/cancel")]
    public async Task<ActionResult<BookingResponse>> CancelOwnBooking(
        int bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingService.CancelCustomerBookingAsync(
            User.GetUserId(),
            bookingId,
            cancellationToken);
        return Ok(booking);
    }

    [HttpPost("{bookingId:int}/start-code")]
    public async Task<ActionResult<BookingResponse>> RegenerateStartCode(
        int bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingService.RegenerateCustomerStartOtpAsync(
            User.GetUserId(),
            bookingId,
            cancellationToken);
        return Ok(booking);
    }

    [HttpPost("{bookingId:int}/rating")]
    public async Task<ActionResult<BookingResponse>> RateOwnBooking(
        int bookingId,
        RateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingRatingService.RateCustomerBookingAsync(
            User.GetUserId(),
            bookingId,
            request,
            cancellationToken);
        return Ok(booking);
    }
}
