using IcmTest.Application;
using IcmTest.Data;
using IcmTest.Data.Migrations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

var builder = WebApplication.CreateBuilder(args);

var importCfg = builder.Configuration.GetSection("BlocksSources");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddDistributedMemoryCache();   // replace with real distibuted cache in case of multiple instances
builder.Services.AddSingleton(_ => new HttpClient { BaseAddress = new(importCfg.GetValue<string>("CommonUrlStart")!) });
builder.Services.AddMediatR(cfg =>
{
	cfg.RegisterServicesFromAssemblies([/*typeof(Program).Assembly, */typeof(ImportService).Assembly]);
});

var connectionString = builder.Configuration.GetConnectionString(IcmTestDbContext.ConnectionStringName) 
	?? throw new InvalidOperationException($"Connection string '{IcmTestDbContext.ConnectionStringName}' is missing.");
builder.Services.AddDbContextFactory<IcmTestDbContext>(options => options.UseSqlite(connectionString));
MigrationsRunner.Migrate(connectionString/*, msg => app.Logger.LogInformation("{Message}", msg)*/);

#region Importers setup
var blockchains = importCfg.GetSection("BlockChains").Get<string[]>()
	?? throw new InvalidOperationException("ImportServices configuration is missing.");

var blockchainsByBranches = blockchains.GroupBy(bc => bc[(bc.IndexOf('.') + 1)..]).ToDictionary(g => g.Key, g => g.Select(x => x[..x.IndexOf('.')]).ToList());
foreach(var blockchain in blockchainsByBranches)
	builder.Services.AddSingleton<IHostedService>(sp =>
		new ImportService(
			sp.GetRequiredService<ILogger<ImportService>>(),
			sp.GetRequiredService<HttpClient>(),
			sp.GetRequiredService<IDistributedCache>(),
			sp.GetRequiredService<IMediator>(),
			blockchain.Value,
			blockchain.Key,
			importCfg.GetValue<int>("GlobalTimeout")));
#endregion

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
