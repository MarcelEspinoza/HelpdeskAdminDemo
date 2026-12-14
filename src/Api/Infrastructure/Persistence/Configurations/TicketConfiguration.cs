using HelpdeskAdmin.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HelpdeskAdmin.Api.Infrastructure.Persistence.Configurations;

internal sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.Property(ticket => ticket.Title).HasMaxLength(150).IsRequired();
        builder.Property(ticket => ticket.Description).HasMaxLength(4000).IsRequired();

        builder.HasOne(ticket => ticket.Customer)
            .WithMany(customer => customer.Tickets)
            .HasForeignKey(ticket => ticket.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(ticket => ticket.Assignee)
            .WithMany(user => user.AssignedTickets)
            .HasForeignKey(ticket => ticket.AssigneeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(ticket => ticket.Status);
        builder.HasIndex(ticket => ticket.Priority);
        builder.HasIndex(ticket => ticket.CreatedAt);
        builder.HasIndex(ticket => ticket.ResolvedAt);
    }
}
