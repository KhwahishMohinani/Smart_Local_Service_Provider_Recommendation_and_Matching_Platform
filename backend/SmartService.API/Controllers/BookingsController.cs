using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpGet("my-bookings")]
    public async Task<ActionResult<IReadOnlyList<BookingResponse>>> GetOwnBookings(
        CancellationToken cancellationToken)
    {
        var bookings = await _bookingService.GetCustomerBookingsAsync(GetCurrentUserId(), cancellationToken);
        return Ok(bookings);
    }

    [HttpPost("{bookingId:int}/cancel")]
    public async Task<ActionResult<BookingResponse>> CancelOwnBooking(
        int bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingService.CancelCustomerBookingAsync(
            GetCurrentUserId(),
            bookingId,
            cancellationToken);
        return Ok(booking);
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? string.Empty;
    }
}
