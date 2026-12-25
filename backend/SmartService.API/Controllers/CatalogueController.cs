using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.Application.Catalogue;
using SmartService.Application.Catalogue.Dtos;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/catalogue")]
public sealed class CatalogueController : ControllerBase
{
    private readonly ICatalogueService _catalogueService;

    public CatalogueController(ICatalogueService catalogueService)
    {
        _catalogueService = catalogueService;
    }

    [HttpGet("categories")]
    public async Task<ActionResult<IReadOnlyList<ServiceCategoryResponse>>> GetCategories(
        CancellationToken cancellationToken)
    {
        var categories = await _catalogueService.GetCategoriesAsync(includeInactive: false, cancellationToken);
        return Ok(categories);
    }

    [HttpGet("services")]
    public async Task<ActionResult<IReadOnlyList<CatalogueServiceResponse>>> GetServices(
        CancellationToken cancellationToken)
    {
        var services = await _catalogueService.GetServicesAsync(includeInactive: false, cancellationToken);
        return Ok(services);
    }
}
