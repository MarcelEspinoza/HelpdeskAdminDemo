using HelpdeskAdmin.Api.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApiControllers()
    .AddPersistence()
    .AddJwtAuthentication()
    .AddWebClientCors(builder.Configuration)
    .AddFeatureServices()
    .AddApiDocumentation();

var app = builder.Build();

app.EnsureSigningKeyIsAvailable();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.DocumentTitle = "Helpdesk Admin API");
}

app.UseCors(ServiceCollectionExtensions.CorsPolicyName);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

await app.InitializeDatabaseAsync();
await app.RunAsync();

public partial class Program;
