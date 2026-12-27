using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.API.Extensions;
using SmartService.Application.Bookings;
using SmartService.Application.Bookings.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Admin)]
[Route("api/admin/bookings")]
public sealed class AdminBookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public AdminBookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpGet("unpaid")]
    public async Task<ActionResult<IReadOnlyList<BookingResponse>>> GetUnpaidCompletedBookings(
        CancellationToken cancellationToken)
    {
        var bookings = await _bookingService.GetUnpaidCompletedBookingsAsync(cancellationToken);
        return Ok(bookings);
    }

    [HttpPost("{bookingId:int}/mark-paid")]
    public async Task<ActionResult<BookingResponse>> MarkBookingPaid(
        int bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingService.MarkAdminBookingPaidAsync(
            User.GetUserId(),
            bookingId,
            cancellationToken);
        return Ok(booking);
    }
}
