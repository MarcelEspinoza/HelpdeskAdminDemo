using Microsoft.AspNetCore.Mvc;

namespace HelpdeskAdmin.Api.Features.Users;

[ApiController]
[Route("api/agents")]
[Produces("application/json")]
public sealed class AgentsController(UserService userService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<AgentSummary>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AgentSummary>>> ListAssignable(CancellationToken cancellationToken) =>
        Ok(await userService.ListAssignableAsync(cancellationToken));
}
