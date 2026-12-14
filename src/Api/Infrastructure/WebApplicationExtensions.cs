using HelpdeskAdmin.Api.Infrastructure.Persistence;
using HelpdeskAdmin.Api.Infrastructure.Security;
using HelpdeskAdmin.Api.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace HelpdeskAdmin.Api.Infrastructure;

public static class WebApplicationExtensions
{
    public static void EnsureSigningKeyIsAvailable(this WebApplication app) =>
        app.Services.GetRequiredService<JwtSigningKeyProvider>();

    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (!options.MigrateOnStartup && !options.SeedDemoData)
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HelpdeskDbContext>();

        if (options.MigrateOnStartup)
        {
            await db.Database.MigrateAsync();
        }

        if (options.SeedDemoData && app.Environment.IsDevelopment())
        {
            await scope.ServiceProvider.GetRequiredService<DemoDataSeeder>().SeedAsync();
        }
    }
}
