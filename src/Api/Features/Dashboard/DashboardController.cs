using Microsoft.AspNetCore.Mvc;

namespace HelpdeskAdmin.Api.Features.Dashboard;

[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
public sealed class DashboardController(DashboardService dashboardService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<DashboardResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardResponse>> Get(CancellationToken cancellationToken) =>
        Ok(await dashboardService.GetAsync(cancellationToken));
}
