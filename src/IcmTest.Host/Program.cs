using IcmTest.Application;
using IcmTest.Data;
using IcmTest.Data.Migrations;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

var builder = WebApplication.CreateBuilder(args);

var cfg = builder.Configuration.GetSection("BlocksSources");

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddDistributedMemoryCache();   // replace with real distibuted cache in case of multiple instances
builder.Services.AddSingleton(_ => new HttpClient { BaseAddress = new(cfg.GetValue<string>("CommonUrlStart")!) });
var connectionString = builder.Configuration.GetConnectionString(IcmTestDbContext.ConnectionStringName) 
	?? throw new InvalidOperationException($"Connection string '{IcmTestDbContext.ConnectionStringName}' is missing.");
builder.Services.AddDbContextFactory<IcmTestDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddMediatR(cfg =>
{
	cfg.RegisterServicesFromAssemblies([typeof(Program).Assembly, typeof(ImportService).Assembly]);
});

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
			sp.GetRequiredService<IMediator>(),
			block,
			cfg.GetValue<int>("GlobalTimeout")));
}
#endregion

var app = builder.Build();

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
