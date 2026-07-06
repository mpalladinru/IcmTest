using IcmTest.Application;
using IcmTest.Application.Handlers;
using IcmTest.Data;
using IcmTest.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;

namespace IcmTest.Tests.Unit;

public class GetBlockHistoryQueryHandlerTests
{
	private static IcmTestDbContext GenerateContext(string databaseName, InMemoryDatabaseRoot root)
	{
		var options = new DbContextOptionsBuilder<IcmTestDbContext>()
			.UseInMemoryDatabase(databaseName, root)
			.Options;

		return new(options);
	}

	private static BlockchainDataEntity GenerateEntity(string blockchainName, DateTime createdAt, string name, string hash)
	{
		var json = $$"""
			{
				"name": "{{name}}",
				"hash": "{{hash}}",
				"latest_url": "https://example.com/latest",
				"previous_hash": "prev-{{hash}}",
				"previous_url": "https://example.com/previous",
				"last_fork_hash": "fork-{{hash}}"
			}
			""";

		return new()
		{
			BlockchainName = blockchainName,
			CreatedAt = createdAt,
			JsonResponse = json,
		};
	}

	private static Mock<IDbContextFactory<IcmTestDbContext>> GenerateFactoryMock(string databaseName, InMemoryDatabaseRoot root)
	{
		var factoryMock = new Mock<IDbContextFactory<IcmTestDbContext>>();
		factoryMock
			.Setup(f => f.CreateDbContext())
			.Returns(() => GenerateContext(databaseName, root));

		return factoryMock;
	}

	[Fact]
	public async Task Handle_MatchingBlockName_ReturnsMappedOrderedByCreatedAtDesc()
	{
		var dbName = Guid.NewGuid().ToString();
		var dbRoot = new InMemoryDatabaseRoot();

		var oldest = GenerateEntity("BTC.main", new DateTime(2023, 1, 1, 0, 0, 0), "oldest", "hash-old");
		var middle = GenerateEntity("BTC.main", new DateTime(2023, 6, 1, 0, 0, 0), "middle", "hash-mid");
		var newest = GenerateEntity("BTC.main", new DateTime(2023, 12, 1, 0, 0, 0), "newest", "hash-new");
		var otherBlockchain = GenerateEntity("ETH.test", new DateTime(2023, 12, 2, 0, 0, 0), "eth", "hash-eth");

		await using var seedContext = GenerateContext(dbName, dbRoot);
		seedContext.BlockchainData.AddRange(oldest, middle, newest, otherBlockchain);
		await seedContext.SaveChangesAsync();

		var factoryMock = GenerateFactoryMock(dbName, dbRoot);
		var handler = new GetBlockHistoryQueryHandler(factoryMock.Object);
		var request = new GetBlockHistoryQuery("BTC.main", 10);

		var result = await handler.Handle(request, CancellationToken.None);

		Assert.Equal(3, result.Count);
		Assert.Equal("newest", result[0].Name);
		Assert.Equal("middle", result[1].Name);
		Assert.Equal("oldest", result[2].Name);

		Assert.Equal((DateTime?)newest.CreatedAt, result[0].CreatedAt);
		Assert.Equal((DateTime?)middle.CreatedAt, result[1].CreatedAt);
		Assert.Equal((DateTime?)oldest.CreatedAt, result[2].CreatedAt);

		factoryMock.Verify(f => f.CreateDbContext(), Times.Once);
	}

	[Fact]
	public async Task Handle_BlockNameDiffersInCase_ReturnsMatchingRecordsCaseInsensitively()
	{
		var dbName = Guid.NewGuid().ToString();
		var dbRoot = new InMemoryDatabaseRoot();

		var entity = GenerateEntity("BTC.main", DateTime.UtcNow, "btc", "hash-btc");

		await using var seedContext = GenerateContext(dbName, dbRoot);
		seedContext.BlockchainData.Add(entity);
		await seedContext.SaveChangesAsync();

		var factoryMock = GenerateFactoryMock(dbName, dbRoot);
		var handler = new GetBlockHistoryQueryHandler(factoryMock.Object);
		var request = new GetBlockHistoryQuery("BTC.main", 10);

		var result = await handler.Handle(request, CancellationToken.None);

		var single = Assert.Single(result);
		Assert.Equal("btc", single.Name);
	}

	[Fact]
	public async Task Handle_DepthLessThanMatchCount_ReturnsNewestRecordsUpToDepth()
	{
		var dbName = Guid.NewGuid().ToString();
		var dbRoot = new InMemoryDatabaseRoot();

		var first = GenerateEntity("LTC.test", new DateTime(2022, 1, 1, 0, 0, 0), "first", "hash-1");
		var second = GenerateEntity("LTC.test", new DateTime(2022, 2, 1, 0, 0, 0), "second", "hash-2");
		var third = GenerateEntity("LTC.test", new DateTime(2022, 3, 1, 0, 0, 0), "third", "hash-3");

		await using var seedContext = GenerateContext(dbName, dbRoot);
		seedContext.BlockchainData.AddRange(first, second, third);
		await seedContext.SaveChangesAsync();

		var factoryMock = GenerateFactoryMock(dbName, dbRoot);
		var handler = new GetBlockHistoryQueryHandler(factoryMock.Object);
		var request = new GetBlockHistoryQuery("LTC.test", 2);

		var result = await handler.Handle(request, CancellationToken.None);

		Assert.Equal(2, result.Count);
		Assert.Equal("third", result[0].Name);
		Assert.Equal("second", result[1].Name);
	}

	[Fact]
	public async Task Handle_DepthIsZero_ReturnsEmpty()
	{
		var dbName = Guid.NewGuid().ToString();
		var dbRoot = new InMemoryDatabaseRoot();

		var entity = GenerateEntity("DOGE.test1", DateTime.UtcNow, "doge", "hash-doge");

		await using var seedContext = GenerateContext(dbName, dbRoot);
		seedContext.BlockchainData.Add(entity);
		await seedContext.SaveChangesAsync();

		var factoryMock = GenerateFactoryMock(dbName, dbRoot);
		var handler = new GetBlockHistoryQueryHandler(factoryMock.Object);
		var request = new GetBlockHistoryQuery("DOGE.test1", 0);

		var result = await handler.Handle(request, CancellationToken.None);

		Assert.Empty(result);
	}

	[Fact]
	public async Task Handle_NoRecordsMatchBlockName_ReturnsEmpty()
	{
		var dbName = Guid.NewGuid().ToString();
		var dbRoot = new InMemoryDatabaseRoot();

		var entity = GenerateEntity("ETH.test", DateTime.UtcNow, "eth", "hash-eth");

		await using var seedContext = GenerateContext(dbName, dbRoot);
		seedContext.BlockchainData.Add(entity);
		await seedContext.SaveChangesAsync();

		var factoryMock = GenerateFactoryMock(dbName, dbRoot);
		var handler = new GetBlockHistoryQueryHandler(factoryMock.Object);
		var request = new GetBlockHistoryQuery("USDT.main", 10);

		var result = await handler.Handle(request, CancellationToken.None);

		Assert.Empty(result);
	}

	[Fact]
	public async Task Handle_EmptyDatabase_ReturnsEmpty()
	{
		var dbName = Guid.NewGuid().ToString();
		var dbRoot = new InMemoryDatabaseRoot();

		var factoryMock = GenerateFactoryMock(dbName, dbRoot);
		var handler = new GetBlockHistoryQueryHandler(factoryMock.Object);
		var request = new GetBlockHistoryQuery("BTC.main", 10);

		var result = await handler.Handle(request, CancellationToken.None);

		Assert.Empty(result);
		factoryMock.Verify(f => f.CreateDbContext(), Times.Once);
	}

	[Fact]
	public async Task Handle_MatchingRecord_MapsAllFields()
	{
		var dbName = Guid.NewGuid().ToString();
		var dbRoot = new InMemoryDatabaseRoot();

		var createdAt = new DateTime(2024, 3, 15, 8, 0, 0);
		var entity = GenerateEntity("USDC.main", createdAt, "USDC", "hash-usdc");

		await using var seedContext = GenerateContext(dbName, dbRoot);
		seedContext.BlockchainData.Add(entity);
		await seedContext.SaveChangesAsync();

		var factoryMock = GenerateFactoryMock(dbName, dbRoot);
		var handler = new GetBlockHistoryQueryHandler(factoryMock.Object);
		var request = new GetBlockHistoryQuery("USDC.main", 10);

		var result = await handler.Handle(request, CancellationToken.None);

		var mapped = Assert.Single(result);
		Assert.Equal("USDC", mapped.Name);
		Assert.Equal("hash-usdc", mapped.Hash);
		Assert.Equal(new Uri("https://example.com/latest"), mapped.LatestUrl);
		Assert.Equal("prev-hash-usdc", mapped.PreviousHash);
		Assert.Equal(new Uri("https://example.com/previous"), mapped.PreviousUrl);
		Assert.Equal("fork-hash-usdc", mapped.LastForkHash);
		Assert.Equal((DateTime?)createdAt, mapped.CreatedAt);
	}
}
