using HelpdeskAdmin.Api.Infrastructure.Querying;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskAdmin.Api.Features.Customers;

[ApiController]
[Route("api/customers")]
[Produces("application/json")]
public sealed class CustomersController(CustomerService customerService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResult<CustomerListItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<CustomerListItem>>> List([FromQuery] CustomerListQuery query, CancellationToken cancellationToken) =>
        Ok(await customerService.ListAsync(query, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<CustomerDetails>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDetails>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await customerService.GetAsync(id, cancellationToken));
}
