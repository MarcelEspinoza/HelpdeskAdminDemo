using HelpdeskAdmin.Api.Infrastructure.Querying;
using HelpdeskAdmin.Api.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskAdmin.Api.Features.Tickets;

[ApiController]
[Route("api/tickets")]
[Produces("application/json")]
public sealed class TicketsController(TicketService ticketService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<TicketListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<TicketListItem>>> List([FromQuery] TicketListQuery query, CancellationToken cancellationToken) =>
        Ok(await ticketService.ListAsync(query, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<TicketDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetails>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await ticketService.GetAsync(id, cancellationToken));

    [HttpPost]
    [ProducesResponseType<TicketDetails>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketDetails>> Create(SaveTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = await ticketService.CreateAsync(request, User.GetUserId(), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = ticket.Id }, ticket);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType<TicketDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetails>> Update(int id, SaveTicketRequest request, CancellationToken cancellationToken) =>
        Ok(await ticketService.UpdateAsync(id, request, User.GetUserId(), cancellationToken));

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType<TicketDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetails>> ChangeStatus(int id, ChangeTicketStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await ticketService.ChangeStatusAsync(id, request.Status!.Value, User.GetUserId(), cancellationToken));

    [HttpPatch("{id:int}/assignee")]
    [ProducesResponseType<TicketDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetails>> Assign(int id, AssignTicketRequest request, CancellationToken cancellationToken) =>
        Ok(await ticketService.AssignAsync(id, request.AssigneeId, User.GetUserId(), cancellationToken));

    [HttpPost("{id:int}/comments")]
    [ProducesResponseType<TicketCommentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketCommentResponse>> AddComment(int id, AddCommentRequest request, CancellationToken cancellationToken)
    {
        var comment = await ticketService.AddCommentAsync(id, request.Body, User.GetUserId(), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id }, comment);
    }
}
