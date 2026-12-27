using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.API.Extensions;
using SmartService.Application.AdminDirectory;
using SmartService.Application.AdminDirectory.Dtos;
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
    private readonly IAdminDirectoryService _directoryService;

    public AdminBookingsController(IBookingService bookingService, IAdminDirectoryService directoryService)
    {
        _bookingService = bookingService;
        _directoryService = directoryService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<AdminBookingResponse>>> ListBookings(
        [FromQuery] AdminBookingQuery query,
        CancellationToken cancellationToken)
    {
        var bookings = await _directoryService.ListBookingsAsync(query, cancellationToken);
        return Ok(bookings);
    }

    [HttpGet("{bookingId:int}")]
    public async Task<ActionResult<BookingResponse>> GetBooking(int bookingId, CancellationToken cancellationToken)
    {
        var booking = await _bookingService.GetAdminBookingAsync(bookingId, cancellationToken);
        return Ok(booking);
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
