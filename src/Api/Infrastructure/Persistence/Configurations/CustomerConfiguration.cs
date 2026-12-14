using HelpdeskAdmin.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HelpdeskAdmin.Api.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.Property(customer => customer.Name).HasMaxLength(100).IsRequired();
        builder.Property(customer => customer.Company).HasMaxLength(150).IsRequired();
        builder.Property(customer => customer.Email).HasMaxLength(256).IsRequired();
        builder.Property(customer => customer.Phone).HasMaxLength(40);
        builder.Property(customer => customer.Country).HasMaxLength(80);
        builder.HasIndex(customer => customer.Name);
        builder.HasIndex(customer => customer.Email);
    }
}
