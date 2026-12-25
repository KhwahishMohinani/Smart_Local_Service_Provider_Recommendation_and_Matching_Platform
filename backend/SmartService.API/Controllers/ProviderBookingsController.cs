using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.Application.Bookings;
using SmartService.Application.Bookings.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Provider)]
[Route("api/providers/me/bookings")]
public sealed class ProviderBookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public ProviderBookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BookingResponse>>> GetOwnBookings(
        CancellationToken cancellationToken)
    {
        var bookings = await _bookingService.GetProviderBookingsAsync(GetCurrentUserId(), cancellationToken);
        return Ok(bookings);
    }

    [HttpPatch("{bookingId:int}/status")]
    public async Task<ActionResult<BookingResponse>> UpdateBookingStatus(
        int bookingId,
        UpdateBookingStatusRequest request,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingService.UpdateProviderBookingStatusAsync(
            GetCurrentUserId(),
            bookingId,
            request,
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
