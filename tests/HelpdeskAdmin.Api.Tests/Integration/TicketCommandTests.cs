using System.Net;
using System.Net.Http.Json;
using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Features.Tickets;
using HelpdeskAdmin.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace HelpdeskAdmin.Api.Tests.Integration;

public sealed class TicketCommandTests(HelpdeskApiFactory factory) : IClassFixture<HelpdeskApiFactory>
{
    [Fact]
    public async Task Creating_a_ticket_returns_it_with_sla_due_date_and_assignment_entry()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var response = await client.PostAsJsonAsync("/api/tickets", NewTicketRequest(assigneeId: factory.Data.AgentB.Id));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ticket = await response.ReadAsync<TicketDetails>();
        Assert.Equal($"/api/tickets/{ticket.Id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Equal(factory.Data.Now.AddHours(24), ticket.DueAt);
        Assert.Equal("Bea Agent", ticket.Assignee?.FullName);
        var entry = Assert.Single(ticket.Comments);
        Assert.Equal(TicketCommentKind.Assignment, entry.Kind);
        Assert.Equal("Alan Agent", entry.AuthorName);
    }

    [Fact]
    public async Task Creating_an_invalid_ticket_returns_field_errors()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var response = await client.PostAsJsonAsync("/api/tickets", new { title = "Hi", description = "", customerId = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Contains("Title", problem.Errors.Keys);
        Assert.Contains("Description", problem.Errors.Keys);
        Assert.Contains("Priority", problem.Errors.Keys);
        Assert.Contains("CustomerId", problem.Errors.Keys);
    }

    [Fact]
    public async Task Tickets_cannot_be_assigned_to_inactive_users()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var response = await client.PostAsJsonAsync("/api/tickets", NewTicketRequest(assigneeId: factory.Data.InactiveAgent.Id));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Contains("AssigneeId", problem.Errors.Keys);
    }

    [Fact]
    public async Task Resolving_a_ticket_records_resolution_time_and_timeline_entry()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);
        var created = await (await client.PostAsJsonAsync("/api/tickets", NewTicketRequest())).ReadAsync<TicketDetails>();

        var response = await client.PatchAsJsonAsync($"/api/tickets/{created.Id}/status", new { status = "Resolved" });

        response.EnsureSuccessStatusCode();
        var ticket = await response.ReadAsync<TicketDetails>();
        Assert.Equal(TicketStatus.Resolved, ticket.Status);
        Assert.Equal(factory.Data.Now, ticket.ResolvedAt);
        Assert.Contains(ticket.Comments, entry =>
            entry.Kind == TicketCommentKind.StatusChange && entry.Body == "Status changed from Open to Resolved.");
    }

    [Fact]
    public async Task Comments_are_added_to_the_ticket_timeline()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentBEmail);
        var created = await (await client.PostAsJsonAsync("/api/tickets", NewTicketRequest())).ReadAsync<TicketDetails>();

        var response = await client.PostAsJsonAsync($"/api/tickets/{created.Id}/comments", new { body = "Called the customer, waiting for logs." });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var ticket = await client.GetJsonAsync<TicketDetails>($"/api/tickets/{created.Id}");
        var comment = Assert.Single(ticket.Comments);
        Assert.Equal("Bea Agent", comment.AuthorName);
        Assert.Equal("Called the customer, waiting for logs.", comment.Body);
    }

    [Fact]
    public async Task Unknown_ticket_returns_404_problem_details()
    {
        var client = await factory.CreateAuthenticatedClientAsync(TestData.AgentAEmail);

        var response = await client.GetAsync("/api/tickets/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private object NewTicketRequest(int? assigneeId = null) => new
    {
        title = "Shared mailbox is not syncing",
        description = "The support shared mailbox stopped syncing on all laptops.",
        priority = "High",
        customerId = factory.Data.Northwind.Id,
        assigneeId
    };
}
