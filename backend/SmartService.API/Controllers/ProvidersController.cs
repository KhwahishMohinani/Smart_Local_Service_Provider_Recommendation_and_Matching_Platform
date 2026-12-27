using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.API.Extensions;
using SmartService.Application.Providers;
using SmartService.Application.Providers.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Provider)]
[Route("api/providers")]
public sealed class ProvidersController : ControllerBase
{
    private readonly IProviderProfileService _providerProfileService;

    public ProvidersController(IProviderProfileService providerProfileService)
    {
        _providerProfileService = providerProfileService;
    }

    [HttpGet("me")]
    public async Task<ActionResult<ProviderProfileResponse>> GetOwnProfile(CancellationToken cancellationToken)
    {
        var profile = await _providerProfileService.GetOwnProfileAsync(User.GetUserId(), cancellationToken);
        return Ok(profile);
    }

    [HttpPut("me")]
    public async Task<ActionResult<ProviderProfileResponse>> UpdateOwnProfile(
        UpdateProviderProfileRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileService.UpdateOwnProfileAsync(
            User.GetUserId(),
            request,
            cancellationToken);
        return Ok(profile);
    }

    [HttpPut("me/identity")]
    [RequestSizeLimit(6_000_000)]
    public async Task<ActionResult<ProviderProfileResponse>> UpdateOwnIdentity(
        [FromForm] string documentType,
        [FromForm] string documentNumber,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        await using var fileStream = file?.OpenReadStream();
        var profile = await _providerProfileService.UpdateOwnIdentityAsync(
            User.GetUserId(),
            new UpdateProviderIdentityRequest(
                documentType,
                documentNumber,
                file?.FileName,
                fileStream,
                file?.Length),
            cancellationToken);
        return Ok(profile);
    }

    [HttpGet("me/identity-document")]
    public async Task<IActionResult> GetOwnIdentityDocument(CancellationToken cancellationToken)
    {
        var document = await _providerProfileService.GetOwnIdentityDocumentAsync(
            User.GetUserId(),
            cancellationToken);
        return File(document.Content, document.ContentType, document.FileName);
    }

    [HttpPost("me/services/batch")]
    public async Task<ActionResult<ProviderProfileResponse>> AddOwnServices(
        AddProviderServicesRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileService.AddOwnServicesAsync(
            User.GetUserId(),
            request,
            cancellationToken);
        return Ok(profile);
    }

    [HttpDelete("me/services/{offeredServiceId:int}")]
    public async Task<ActionResult<ProviderProfileResponse>> RemoveOwnService(
        int offeredServiceId,
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileService.RemoveOwnServiceAsync(
            User.GetUserId(),
            offeredServiceId,
            cancellationToken);
        return Ok(profile);
    }

    [HttpDelete("me/pending-services/{serviceId:int}")]
    public async Task<ActionResult<ProviderProfileResponse>> RemoveOwnPendingService(
        int serviceId,
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileService.RemoveOwnPendingServiceAsync(
            User.GetUserId(),
            serviceId,
            cancellationToken);
        return Ok(profile);
    }

    [HttpPut("me/categories/{categoryId:int}")]
    public async Task<ActionResult<ProviderProfileResponse>> UpdateOwnExperience(
        int categoryId,
        UpdateProviderExperienceRequest request,
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileService.UpdateOwnExperienceAsync(
            User.GetUserId(),
            categoryId,
            request,
            cancellationToken);
        return Ok(profile);
    }

    [HttpDelete("me/revision")]
    public async Task<ActionResult<ProviderProfileResponse>> DiscardOwnRevision(
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileService.DiscardOwnRevisionAsync(
            User.GetUserId(),
            cancellationToken);
        return Ok(profile);
    }

    [HttpPost("me/accept-rate-card")]
    public async Task<ActionResult<ProviderProfileResponse>> AcceptOwnRateCard(
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileService.AcceptOwnRateCardAsync(
            User.GetUserId(),
            cancellationToken);
        return Ok(profile);
    }

    [HttpPost("me/submit-verification")]
    public async Task<ActionResult<ProviderProfileResponse>> SubmitOwnProfileForVerification(
        CancellationToken cancellationToken)
    {
        var profile = await _providerProfileService.SubmitOwnProfileForVerificationAsync(
            User.GetUserId(),
            cancellationToken);
        return Ok(profile);
    }
}
