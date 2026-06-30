using IcmTest.Application;
using IcmTest.Data.Migrations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(_ => new HttpClient
{
	BaseAddress = new(builder.Configuration.GetSection("BlocksSources:CommonUrlStart").Get<string>()!)
});

#region Importers
var blocksNames = builder.Configuration.GetSection("BlocksSources:BlockChains").Get<string[]>()
	?? throw new InvalidOperationException("ImportServices configuration is missing.");

foreach (var block in blocksNames)  // TODO: group by branch name for batch requests (https://www.blockcypher.com/dev/#batching)
{
	builder.Services.AddSingleton<IHostedService>(sp =>
		new ImportService(
			sp.GetRequiredService<ILogger<ImportService>>(),
			sp.GetRequiredService<HttpClient>(),
			block));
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
