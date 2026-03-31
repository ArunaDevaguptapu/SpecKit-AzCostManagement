using AzureCostDashboard.Api.Models;
using AzureCostDashboard.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace AzureCostDashboard.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly IAzureDashboardService _dashboardService;

    public DashboardController(IAzureDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("subscriptions")]
    public async Task<ActionResult<List<SubscriptionInfo>>> GetSubscriptions()
    {
        var subs = await _dashboardService.GetSubscriptionInfosAsync();
        return Ok(subs);
    }

    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> Get()
    {
        string? userToken = null;
        string? subscriptionId = null;

        if (Request.Headers.TryGetValue("X-Azure-Token", out var tokenHeader))
            userToken = tokenHeader.ToString();
        if (Request.Headers.TryGetValue("X-Azure-SubscriptionId", out var subHeader))
            subscriptionId = subHeader.ToString();

        var response = await _dashboardService.GetDashboardAsync(userToken, subscriptionId);
        return Ok(response);
    }
}
