using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.Application.Bookings.Dtos;
using SmartService.Application.Matching;
using SmartService.Application.Matching.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Provider)]
[Route("api/providers/me/offers")]
public sealed class ProviderOffersController : ControllerBase
{
    private readonly IMatchingService _matchingService;

    public ProviderOffersController(IMatchingService matchingService)
    {
        _matchingService = matchingService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProviderOfferResponse>>> GetOwnOffers(
        CancellationToken cancellationToken)
    {
        var offers = await _matchingService.GetOwnOffersAsync(GetCurrentUserId(), cancellationToken);
        return Ok(offers);
    }

    [HttpPost("{offerId:int}/accept")]
    public async Task<ActionResult<BookingResponse>> AcceptOffer(int offerId, CancellationToken cancellationToken)
    {
        var booking = await _matchingService.AcceptOfferAsync(GetCurrentUserId(), offerId, cancellationToken);
        return Ok(booking);
    }

    [HttpPost("{offerId:int}/decline")]
    public async Task<IActionResult> DeclineOffer(int offerId, CancellationToken cancellationToken)
    {
        await _matchingService.DeclineOfferAsync(GetCurrentUserId(), offerId, cancellationToken);
        return NoContent();
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? string.Empty;
    }
}
