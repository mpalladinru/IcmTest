using FluentValidation;
using IcmTest.Application.Features.Import;
using IcmTest.Application.Health;
using IcmTest.Application.Validation;
using IcmTest.Data;
using IcmTest.Data.Migrations;
using IcmTest.Host.Validation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString(IcmTestDbContext.ConnectionStringName)
	?? throw new InvalidOperationException($"Connection string '{IcmTestDbContext.ConnectionStringName}' is missing.");
var importCfg = builder.Configuration.GetSection("BlocksSources") 
	?? throw new InvalidOperationException($"Import settings are missing.");
var importSettings = importCfg.Get<ImportSettings>()!;

builder.Logging.AddSimpleConsole(options =>
{
	options.TimestampFormat = "yyyy-MM-dd HH:mm:ss.fff ";
	options.UseUtcTimestamp = true;
});

const string CorsPolicyName = "DefaultCorsPolicy";
builder.Services.AddCors(options =>
	options.AddPolicy(CorsPolicyName, policy =>
		policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
			  .AllowAnyHeader()
			  .AllowAnyMethod()
	)
);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

#region Health check setup
builder.Services.AddSingleton<ImportHealthState>();
builder.Services.AddHealthChecks().AddCheck<ImportHealthCheck>("import-service");
#endregion

builder.Services.AddDistributedMemoryCache();   // replace with real distibuted cache in case of multiple instances
builder.Services.AddSingleton(_ => new HttpClient { BaseAddress = importSettings.CommonUrlStart });

#region Validation and MediatR setup
builder.Services.AddValidatorsFromAssembly(typeof(ImportService).Assembly, ServiceLifetime.Singleton);
builder.Services.AddMediatR(cfg =>
{
	cfg.RegisterServicesFromAssemblies([typeof(ImportService).Assembly]);
	cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
});
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddProblemDetails();
#endregion

builder.Services.AddDbContextFactory<IcmTestDbContext>(options => options.UseSqlite(connectionString));
MigrationsRunner.Migrate(connectionString);

#region Importers setup
// such dictionary cannot be binded automatically
importSettings.RateLimits = importCfg.GetSection("RateLimits").Get<Dictionary<int, int>>()!.ToDictionary(kv => TimeSpan.FromSeconds(kv.Key), kv => kv.Value)!;

builder.Services.AddSingleton<IHostedService>(sp =>
	new ImportService(
		sp.GetRequiredService<ILogger<ImportService>>(),
		sp.GetRequiredService<HttpClient>(),
		sp.GetRequiredService<IDistributedCache>(),
		sp.GetRequiredService<IMediator>(),
		importSettings,
		sp.GetRequiredService<ImportHealthState>()));
#endregion

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseExceptionHandler();

app.UseHttpsRedirection();
app.UseCors(CorsPolicyName);
app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
