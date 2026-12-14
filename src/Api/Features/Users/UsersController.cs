using HelpdeskAdmin.Api.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskAdmin.Api.Features.Users;

[ApiController]
[Route("api/users")]
[Produces("application/json")]
[Authorize(Policy = AuthorizationPolicies.AdminOnly)]
public sealed class UsersController(UserService userService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UserListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<UserListItem>>> List(CancellationToken cancellationToken) =>
        Ok(await userService.ListAsync(cancellationToken));

    [HttpPost]
    [ProducesResponseType<UserListItem>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserListItem>> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var user = await userService.CreateAsync(request, cancellationToken);
        return Created($"/api/users/{user.Id}", user);
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<UserListItem>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserListItem>> ChangeStatus(int id, ChangeUserStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await userService.ChangeStatusAsync(id, request.IsActive!.Value, User.GetUserId(), cancellationToken));

    [HttpPatch("{id:int}/role")]
    [ProducesResponseType<UserListItem>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserListItem>> ChangeRole(int id, ChangeUserRoleRequest request, CancellationToken cancellationToken) =>
        Ok(await userService.ChangeRoleAsync(id, request.Role!.Value, User.GetUserId(), cancellationToken));
}
