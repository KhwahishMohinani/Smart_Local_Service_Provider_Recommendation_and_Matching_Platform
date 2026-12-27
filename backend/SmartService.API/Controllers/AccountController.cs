using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.API.Extensions;
using SmartService.Application.Account;
using SmartService.Application.Account.Dtos;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/account")]
public sealed class AccountController : ControllerBase
{
    private readonly IAccountProfileService _accountProfileService;

    public AccountController(IAccountProfileService accountProfileService)
    {
        _accountProfileService = accountProfileService;
    }

    [HttpGet("profile")]
    public async Task<ActionResult<AccountProfileResponse>> GetOwnProfile(CancellationToken cancellationToken)
    {
        var profile = await _accountProfileService.GetOwnProfileAsync(User.GetUserId(), cancellationToken);
        return Ok(profile);
    }

    [HttpPut("profile")]
    public async Task<ActionResult<AccountProfileResponse>> UpdateOwnProfile(
        UpdateAccountProfileRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await _accountProfileService.UpdateOwnProfileAsync(User.GetUserId(), request, cancellationToken);
        return Ok(profile);
    }
}
