using GitGudModsListLoader.Auth;
using GitGudModsListLoader.Exceptions;
using GitGudModsListLoader.Persistence;
using GitGudModsListLoader.Services;
using GitGudModsListLoader.Services.VersionResolver;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Http.Diagnostics;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

var otel = builder.Services.AddOpenTelemetry();

otel.ConfigureResource(resource => resource.AddService(builder.Environment.ApplicationName));

otel.WithTracing(tracing =>
{
    tracing.AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddNpgsql()
        .AddOtlpExporter();
});

otel.WithMetrics(metrics =>
{
    metrics.AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddNpgsqlInstrumentation()
        .AddRuntimeInstrumentation()
        // Metrics provides by ASP.NET Core in .NET 8
        .AddMeter("Microsoft.AspNetCore.Hosting")
        .AddMeter("Microsoft.AspNetCore.Server.Kestrel")
        // Metrics provided by System.Net libraries
        .AddMeter("System.Net.Http")
        .AddMeter("System.Net.NameResolution")
        .AddPrometheusExporter();
});

builder.Configuration.AddEnvironmentVariables();
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets(typeof(Program).Assembly);
}

var gitGudConfiguration = builder.Configuration.GetSection("GitLab");

GitLabOptions gitLabOptions = gitGudConfiguration.Get<GitLabOptions>()
    ?? throw new ApplicationException("Unable to get gitlab settings");

builder.Services
    .AddRedaction()
    .AddExtendedHttpClientLogging(options =>
    {
        options.RequestPathParameterRedactionMode = HttpRouteParameterRedactionMode.None;
    });

builder.Services
    .AddHttpClient("GitLab", (provider, client) =>
    {
        var options = provider
            .GetRequiredService<IOptions<GitLabOptions>>()
            .Value;

        client.Timeout = options.Timeout;
    })
    .AddExtendedHttpClientLogging(options =>
    {
        options.LogBody = true;
        options.BodySizeLimit = 4096;

        options.RequestBodyContentTypes.Add("application/json");
        options.ResponseBodyContentTypes.Add("application/json");

        options.RequestPathParameterRedactionMode = HttpRouteParameterRedactionMode.None;
    });

builder.Services
    .AddOptions<GitLabOptions>()
    .Bind(gitGudConfiguration)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services
    .AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, GitLabAuthenticationHandler>("GitLab", null);

builder.Services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
builder.Services.AddScoped<IAuthorizationHandler, ProjectReloadAuthorizationHandler>();

builder.Services
    .AddAuthorizationBuilder()
    .AddPolicy("ProjectReloadAccess", policy =>
    {
        policy.AddAuthenticationSchemes("GitLab");

        policy.RequireAuthenticatedUser();
        policy.AddRequirements(new ProjectReloadAccessRequirement());
    });

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.IncludeXmlComments(Assembly.GetExecutingAssembly());

    options.AddSecurityDefinition("GitLabToken", new OpenApiSecurityScheme
    {
        Name = GitLabClientFactory.AuthenticationHeader,
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Description = "GitLab token",
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("GitLabToken", document)] = []
    });
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<ModsDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("Mods"));
});

builder.Services.AddScoped<GitLabClientFactory>();
builder.Services.AddScoped(provider => provider.GetRequiredService<GitLabClientFactory>().Create());

builder.Services.AddScoped<IModsListClient, ModsListClient>();

builder.Services.AddScoped<IVersionResolver, ModPackageVersionResolver>();
builder.Services.AddScoped<IVersionResolver, SourcePackageVersionResolver>();
builder.Services.AddScoped<IVersionResolver, SourceRepositoryVersionResolver>();

builder.Services.AddScoped<IVersionResolverRepository, VersionResolverRepository>();

builder.Services.AddScoped<IModsScrubber, GitGudModsScrubber>();
builder.Services.AddScoped<IModsListService, ModsListService>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

var pathBase = builder.Configuration.GetValue<string>("PathBase");
app.UsePathBase(pathBase);

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler();
}

app.UseAuthentication();
app.UseAuthorization();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.MapControllers();

app.MapSwagger();
app.MapSwaggerUI();

using var scope = app.Services.CreateScope();
var _context = scope.ServiceProvider.GetRequiredService<ModsDbContext>();
await _context.Database.MigrateAsync();

app.Run();
