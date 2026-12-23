using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.Application.Recommendations;
using SmartService.Application.Recommendations.Dtos;
using SmartService.Application.ServiceRequests;
using SmartService.Application.ServiceRequests.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Customer)]
[Route("api/service-requests")]
public sealed class ServiceRequestsController : ControllerBase
{
    private readonly IServiceRequestService _serviceRequestService;
    private readonly IRecommendationService _recommendationService;

    public ServiceRequestsController(
        IServiceRequestService serviceRequestService,
        IRecommendationService recommendationService)
    {
        _serviceRequestService = serviceRequestService;
        _recommendationService = recommendationService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ServiceRequestResponse>>> GetOwnRequests(
        CancellationToken cancellationToken)
    {
        var requests = await _serviceRequestService.GetOwnRequestsAsync(GetCurrentUserId(), cancellationToken);
        return Ok(requests);
    }

    [HttpGet("{requestId:int}")]
    public async Task<ActionResult<ServiceRequestResponse>> GetOwnRequest(
        int requestId,
        CancellationToken cancellationToken)
    {
        var request = await _serviceRequestService.GetOwnRequestAsync(
            GetCurrentUserId(),
            requestId,
            cancellationToken);
        return Ok(request);
    }

    [HttpGet("{requestId:int}/recommendations")]
    public async Task<ActionResult<IReadOnlyList<RecommendedProviderResponse>>> GetRecommendations(
        int requestId,
        CancellationToken cancellationToken)
    {
        var recommendations = await _recommendationService.GetRecommendationsAsync(
            GetCurrentUserId(),
            requestId,
            cancellationToken);
        return Ok(recommendations);
    }

    [HttpPost]
    public async Task<ActionResult<ServiceRequestResponse>> CreateOwnRequest(
        SaveServiceRequestRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _serviceRequestService.CreateOwnRequestAsync(
            GetCurrentUserId(),
            request,
            cancellationToken);
        return Ok(created);
    }

    [HttpPut("{requestId:int}")]
    public async Task<ActionResult<ServiceRequestResponse>> UpdateOwnRequest(
        int requestId,
        SaveServiceRequestRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _serviceRequestService.UpdateOwnRequestAsync(
            GetCurrentUserId(),
            requestId,
            request,
            cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{requestId:int}/cancel")]
    public async Task<ActionResult<ServiceRequestResponse>> CancelOwnRequest(
        int requestId,
        CancellationToken cancellationToken)
    {
        var cancelled = await _serviceRequestService.CancelOwnRequestAsync(
            GetCurrentUserId(),
            requestId,
            cancellationToken);
        return Ok(cancelled);
    }

    private string GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? string.Empty;
    }
}
