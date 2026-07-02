using IcmTest.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace IcmTest.Data;

public class IcmTestDbContext(DbContextOptions<IcmTestDbContext> options) : DbContext(options)
{
	public const string ConnectionStringName = "IcmTestDb";

	public DbSet<BlockchainDataEntity> BlockchainData => Set<BlockchainDataEntity>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		modelBuilder.Entity<BlockchainDataEntity>(entity =>
		{
			entity.ToTable("blockchain_data");

			entity.HasKey(e => new { e.BlockchainName, e.CreatedAt });

			entity.Property(e => e.BlockchainName)
				.HasColumnName("blockchain_name");

			entity.Property(e => e.CreatedAt)
				.HasColumnName("created_at")
				.HasConversion(
					v => v.ToBinary(),
					v => DateTime.FromBinary(v));

			entity.Property(e => e.JsonResponse)
				.HasColumnName("json_response");
		});
	}
}
