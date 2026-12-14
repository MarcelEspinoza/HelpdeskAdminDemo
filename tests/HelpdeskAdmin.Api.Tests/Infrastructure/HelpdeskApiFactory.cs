using HelpdeskAdmin.Api.Domain;
using HelpdeskAdmin.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace HelpdeskAdmin.Api.Tests.Infrastructure;

public sealed class HelpdeskApiFactory : WebApplicationFactory<Program>
{
    private const string TestSigningKey = "integration-tests-signing-key-that-is-long-enough-for-hmac-sha256";

    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public HelpdeskApiFactory()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        Clock = new FixedTimeProvider(now);
        Data = new TestData(now.UtcDateTime);
        connection.Open();
    }

    public FixedTimeProvider Clock { get; }

    public TestData Data { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Helpdesk", "DataSource=not-used");
        builder.UseSetting("Jwt:Key", TestSigningKey);
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.UseSetting("Database:SeedDemoData", "false");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<HelpdeskDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<HelpdeskDbContext>>();
            services.AddDbContext<HelpdeskDbContext>(options => options.UseSqlite(connection));

            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();
        db.Database.EnsureCreated();
        Data.Seed(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>());

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            connection.Dispose();
        }
    }
}
