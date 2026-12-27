using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.Application.AdminDirectory;
using SmartService.Application.AdminDirectory.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Admin)]
[Route("api/admin/customers")]
public sealed class AdminCustomersController : ControllerBase
{
    private readonly IAdminDirectoryService _directoryService;

    public AdminCustomersController(IAdminDirectoryService directoryService)
    {
        _directoryService = directoryService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResponse<AdminCustomerResponse>>> ListCustomers(
        [FromQuery] AdminCustomerQuery query,
        CancellationToken cancellationToken)
    {
        var customers = await _directoryService.ListCustomersAsync(query, cancellationToken);
        return Ok(customers);
    }
}
