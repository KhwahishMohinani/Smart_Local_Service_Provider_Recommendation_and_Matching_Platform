using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartService.API.Extensions;
using SmartService.Application.Availability;
using SmartService.Application.Availability.Dtos;
using SmartService.Domain.Identity;

namespace SmartService.API.Controllers;

[ApiController]
[Authorize(Roles = UserRoleNames.Provider)]
[Route("api/providers/me/availability")]
public sealed class ProviderAvailabilityController : ControllerBase
{
    private readonly IProviderAvailabilityService _availabilityService;

    public ProviderAvailabilityController(IProviderAvailabilityService availabilityService)
    {
        _availabilityService = availabilityService;
    }

    [HttpGet]
    public async Task<ActionResult<ProviderAvailabilityResponse>> GetOwnAvailability(
        CancellationToken cancellationToken)
    {
        var availability = await _availabilityService.GetOwnAvailabilityAsync(User.GetUserId(), cancellationToken);
        return Ok(availability);
    }

    [HttpPut("working-hours")]
    public async Task<ActionResult<ProviderAvailabilityResponse>> SaveOwnWorkingHours(
        SaveWorkingHoursRequest request,
        CancellationToken cancellationToken)
    {
        var availability = await _availabilityService.SaveOwnWorkingHoursAsync(
            User.GetUserId(),
            request,
            cancellationToken);
        return Ok(availability);
    }

    [HttpPost("time-off")]
    public async Task<ActionResult<ProviderAvailabilityResponse>> AddOwnTimeOff(
        AddTimeOffRequest request,
        CancellationToken cancellationToken)
    {
        var availability = await _availabilityService.AddOwnTimeOffAsync(
            User.GetUserId(),
            request,
            cancellationToken);
        return Ok(availability);
    }

    [HttpDelete("time-off/{timeOffId:int}")]
    public async Task<ActionResult<ProviderAvailabilityResponse>> RemoveOwnTimeOff(
        int timeOffId,
        CancellationToken cancellationToken)
    {
        var availability = await _availabilityService.RemoveOwnTimeOffAsync(
            User.GetUserId(),
            timeOffId,
            cancellationToken);
        return Ok(availability);
    }
}
