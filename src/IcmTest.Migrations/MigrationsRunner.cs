using EvolveDb;
using EvolveDb.Dialect;
using Microsoft.Data.Sqlite;

namespace IcmTest.Data.Migrations;

public static class MigrationsRunner
{
	public static void Migrate(string connectionString, Action<string>? log = null)
	{
		using SqliteConnection connection = new(connectionString);
		new Evolve(connection, log, DBMS.SQLite)
		{
			EmbeddedResourceAssemblies = [typeof(MigrationsRunner).Assembly],
			IsEraseDisabled = true,
		}.Migrate();
		log?.Invoke("Database migration completed successfully.");
	}
}
