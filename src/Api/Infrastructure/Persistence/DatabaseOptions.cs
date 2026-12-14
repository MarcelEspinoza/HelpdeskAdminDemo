namespace HelpdeskAdmin.Api.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public const string ConnectionStringName = "Helpdesk";

    public bool MigrateOnStartup { get; init; }

    public bool SeedDemoData { get; init; }
}
