using IcmTest.Application;
using IcmTest.Application.Handlers;
using IcmTest.Data;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace IcmTest.Tests.Unit;

public class SaveBlockCommandHandlerTests
{
	private static DbContextOptions<IcmTestDbContext> GenerateInMemoryOptions()
	{
		return new DbContextOptionsBuilder<IcmTestDbContext>()
			.UseInMemoryDatabase(Guid.NewGuid().ToString())
			.Options;
	}

	private static Mock<IDbContextFactory<IcmTestDbContext>> GenerateFactoryMock(DbContextOptions<IcmTestDbContext> options)
	{
		var factoryMock = new Mock<IDbContextFactory<IcmTestDbContext>>();
		factoryMock
			.Setup(f => f.CreateDbContext())
			.Returns(() => new IcmTestDbContext(options));
		return factoryMock;
	}

	[Fact]
	public async Task Handle_ValidRequest_PersistsEntityWithExpectedValues()
	{
		var options = GenerateInMemoryOptions();
		var factoryMock = GenerateFactoryMock(options);
		var handler = new SaveBlockCommandHandler(factoryMock.Object);
		var request = new SaveBlockCommand("BTC.test2", "{\"height\":123}");

		var beforeCall = DateTime.UtcNow;

		await handler.Handle(request, CancellationToken.None);

		var afterCall = DateTime.UtcNow;

		await using var verificationContext = new IcmTestDbContext(options);
		var saved = await verificationContext.BlockchainData.SingleAsync();

		Assert.Equal("BTC.test2", saved.BlockchainName);
		Assert.Equal("{\"height\":123}", saved.JsonResponse);
		Assert.InRange(saved.CreatedAt, beforeCall, afterCall);

		factoryMock.Verify(f => f.CreateDbContext(), Times.Once);
	}

	[Fact]
	public async Task Handle_CalledMultipleTimes_CreatesNewDbContextAndPersistsEachEntity()
	{
		var options = GenerateInMemoryOptions();
		var factoryMock = GenerateFactoryMock(options);
		var handler = new SaveBlockCommandHandler(factoryMock.Object);

		await handler.Handle(new SaveBlockCommand("BTC.test2", "{\"a\":1}"), CancellationToken.None);
		await handler.Handle(new SaveBlockCommand("ETH.main", "{\"b\":2}"), CancellationToken.None);

		await using var verificationContext = new IcmTestDbContext(options);
		var savedEntities = await verificationContext.BlockchainData.ToListAsync();

		Assert.Equal(2, savedEntities.Count);
		Assert.Contains(savedEntities, e => e.BlockchainName == "BTC.test2" && e.JsonResponse == "{\"a\":1}");
		Assert.Contains(savedEntities, e => e.BlockchainName == "ETH.main" && e.JsonResponse == "{\"b\":2}");

		factoryMock.Verify(f => f.CreateDbContext(), Times.Exactly(2));
	}

	[Fact]
	public async Task Handle_CancellationTokenAlreadyCancelled_Throws()
	{
		var options = GenerateInMemoryOptions();
		var factoryMock = GenerateFactoryMock(options);
		var handler = new SaveBlockCommandHandler(factoryMock.Object);
		var request = new SaveBlockCommand("BTC.test2", "{}");

		using var cts = new CancellationTokenSource();
		await cts.CancelAsync();

		await Assert.ThrowsAnyAsync<OperationCanceledException>(
			() => handler.Handle(request, cts.Token));
	}
}
