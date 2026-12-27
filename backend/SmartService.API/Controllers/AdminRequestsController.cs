using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.Application.AdminDirectory;
using SmartService.Application.AdminDirectory.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Admin)]
[Route("api/admin/requests")]
public sealed class AdminRequestsController : ControllerBase
{
    private readonly IAdminDirectoryService _directoryService;

    public AdminRequestsController(IAdminDirectoryService directoryService)
    {
        _directoryService = directoryService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<AdminServiceRequestResponse>>> ListRequests(
        [FromQuery] AdminServiceRequestQuery query,
        CancellationToken cancellationToken)
    {
        var requests = await _directoryService.ListServiceRequestsAsync(query, cancellationToken);
        return Ok(requests);
    }

    [HttpGet("{requestId:int}")]
    public async Task<ActionResult<AdminServiceRequestDetailResponse>> GetRequest(
        int requestId,
        CancellationToken cancellationToken)
    {
        var request = await _directoryService.GetServiceRequestAsync(requestId, cancellationToken);
        return Ok(request);
    }
}
