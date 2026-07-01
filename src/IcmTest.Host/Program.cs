using IcmTest.Application;
using IcmTest.Data.Migrations;
using Microsoft.Extensions.Caching.Distributed;

var builder = WebApplication.CreateBuilder(args);

var cfg = builder.Configuration.GetSection("BlocksSources");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddDistributedMemoryCache();   // replace with real distibuted cache in case of multiple instances
builder.Services.AddSingleton(_ => new HttpClient { BaseAddress = new(cfg.GetValue<string>("CommonUrlStart")!) });

#region Importers setup
var blocks = cfg.GetSection("BlockChains").Get<string[]>()
	?? throw new InvalidOperationException("ImportServices configuration is missing.");

foreach (var block in blocks)  // TODO: group by branch name for batch requests (https://www.blockcypher.com/dev/#batching)
{
	builder.Services.AddSingleton<IHostedService>(sp =>
		new ImportService(
			sp.GetRequiredService<ILogger<ImportService>>(),
			sp.GetRequiredService<HttpClient>(),
			sp.GetRequiredService<IDistributedCache>(),
			block,
			cfg.GetValue<int>("GlobalTimeout")));
}
#endregion

var app = builder.Build();

var connectionString = app.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Connection string 'Default' is missing.");
MigrationsRunner.Migrate(connectionString, msg => app.Logger.LogInformation("{Message}", msg));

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
