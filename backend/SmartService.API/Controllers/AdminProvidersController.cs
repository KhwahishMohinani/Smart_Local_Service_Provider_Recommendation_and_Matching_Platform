using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.API.Extensions;
using SmartService.Application.Providers;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Admin)]
[Route("api/admin/providers")]
public sealed class AdminProvidersController : ControllerBase
{
    private readonly IProviderVerificationService _providerVerificationService;

    public AdminProvidersController(IProviderVerificationService providerVerificationService)
    {
        _providerVerificationService = providerVerificationService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminProviderSummaryResponse>>> ListProviders(
        [FromQuery] string? verificationStatus,
        CancellationToken cancellationToken)
    {
        var providers = await _providerVerificationService.ListProvidersAsync(
            verificationStatus,
            cancellationToken);
        return Ok(providers);
    }

    [HttpGet("{providerId:int}")]
    public async Task<ActionResult<ProviderProfileResponse>> GetProvider(
        int providerId,
        CancellationToken cancellationToken)
    {
        var profile = await _providerVerificationService.GetProviderAsync(providerId, cancellationToken);
        return Ok(profile);
    }

    [HttpGet("{providerId:int}/identity-document")]
    public async Task<IActionResult> GetProviderIdentityDocument(
        int providerId,
        CancellationToken cancellationToken)
    {
        var document = await _providerVerificationService.GetProviderIdentityDocumentAsync(
            providerId,
            cancellationToken);
        return File(document.Content, document.ContentType, document.FileName);
    }

    [HttpGet("{providerId:int}/revision/identity-document")]
    public async Task<IActionResult> GetProviderRevisionDocument(
        int providerId,
        CancellationToken cancellationToken)
    {
        var document = await _providerVerificationService.GetProviderRevisionDocumentAsync(
            providerId,
            cancellationToken);
        return File(document.Content, document.ContentType, document.FileName);
    }

    [HttpPatch("{providerId:int}/verification")]
    public async Task<ActionResult<ProviderProfileResponse>> UpdateVerification(
        int providerId,
        UpdateProviderVerificationRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await _providerVerificationService.UpdateVerificationAsync(
            providerId,
            User.GetUserId(),
            request,
            cancellationToken);
        return Ok(profile);
    }
}
