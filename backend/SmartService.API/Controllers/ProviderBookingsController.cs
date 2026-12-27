using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.API.Extensions;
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
        var bookings = await _bookingService.GetProviderBookingsAsync(User.GetUserId(), cancellationToken);
        return Ok(bookings);
    }

    [HttpPatch("{bookingId:int}/status")]
    public async Task<ActionResult<BookingResponse>> UpdateBookingStatus(
        int bookingId,
        UpdateBookingStatusRequest request,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingService.UpdateProviderBookingStatusAsync(
            User.GetUserId(),
            bookingId,
            request,
            cancellationToken);
        return Ok(booking);
    }

    [HttpPost("{bookingId:int}/mark-paid")]
    public async Task<ActionResult<BookingResponse>> MarkBookingPaid(
        int bookingId,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingService.MarkProviderBookingPaidAsync(
            User.GetUserId(),
            bookingId,
            cancellationToken);
        return Ok(booking);
    }

    [HttpPost("{bookingId:int}/start")]
    public async Task<ActionResult<BookingResponse>> StartBooking(
        int bookingId,
        StartBookingRequest request,
        CancellationToken cancellationToken)
    {
        var booking = await _bookingService.StartProviderBookingAsync(
            User.GetUserId(),
            bookingId,
            request,
            cancellationToken);
        return Ok(booking);
    }
}
