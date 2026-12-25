using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.Application.Catalogue;
using SmartService.Application.Catalogue.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Admin)]
[Route("api/admin/catalogue")]
public sealed class AdminCatalogueController : ControllerBase
{
    private readonly ICatalogueService _catalogueService;

    public AdminCatalogueController(ICatalogueService catalogueService)
    {
        _catalogueService = catalogueService;
    }

    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<ServiceCategoryResponse>>> GetCategories(
        CancellationToken cancellationToken)
    {
        var categories = await _catalogueService.GetCategoriesAsync(includeInactive: true, cancellationToken);
        return Ok(categories);
    }

    [HttpGet("services")]
    public async Task<ActionResult<IReadOnlyList<CatalogueServiceResponse>>> GetServices(
        CancellationToken cancellationToken)
    {
        var services = await _catalogueService.GetServicesAsync(includeInactive: true, cancellationToken);
        return Ok(services);
    }

    [HttpPost("categories")]
    public async Task<ActionResult<ServiceCategoryResponse>> CreateCategory(
        CreateServiceCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var category = await _catalogueService.CreateCategoryAsync(request, cancellationToken);
        return Ok(category);
    }

    [HttpPost("services")]
    public async Task<ActionResult<CatalogueServiceResponse>> CreateService(
        CreateCatalogueServiceRequest request,
        CancellationToken cancellationToken)
    {
        var service = await _catalogueService.CreateServiceAsync(request, cancellationToken);
        return Ok(service);
    }

    [HttpPut("services/{serviceId:int}")]
    public async Task<ActionResult<CatalogueServiceResponse>> UpdateService(
        int serviceId,
        UpdateCatalogueServiceRequest request,
        CancellationToken cancellationToken)
    {
        var service = await _catalogueService.UpdateServiceAsync(serviceId, request, cancellationToken);
        return Ok(service);
    }

    [HttpDelete("services/{serviceId:int}")]
    public async Task<IActionResult> DeleteService(int serviceId, CancellationToken cancellationToken)
    {
        await _catalogueService.DeleteServiceAsync(serviceId, cancellationToken);
        return NoContent();
    }
}
