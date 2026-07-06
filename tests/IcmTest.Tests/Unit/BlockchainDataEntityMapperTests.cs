using System.Text.Json;
using IcmTest.Application;
using IcmTest.Data.Entities;

namespace IcmTest.Tests.Unit;

public class BlockchainDataEntityMapperTests
{
	[Fact]
	public void ToCommonBlockData_ValidJson_ReturnsMappedDataWithEntityCreatedAt()
	{
		var jsonResponse = """
			{
				"name": "BTC.main",
				"height": 12345,
				"hash": "abcd1234",
				"time": "2023-05-01T10:15:30Z",
				"latest_url": "https://example.com/latest",
				"previous_hash": "prevhash123",
				"previous_url": "https://example.com/previous",
				"peer_count": 8,
				"unconfirmed_count": 42,
				"high_gas_price": 100,
				"medium_gas_price": 50,
				"low_gas_price": 10,
				"high_priority_fee": 5,
				"medium_priority_fee": 3,
				"low_priority_fee": 1,
				"high_fee_per_kb": 2000,
				"medium_fee_per_kb": 1000,
				"low_fee_per_kb": 500,
				"base_fee": 21000,
				"last_fork_height": 12000,
				"last_fork_hash": "forkhash456",
				"created_at": "2000-01-01T00:00:00Z"
			}
			""";

		var entityCreatedAt = new DateTime(2024, 6, 15, 12, 30, 0);

		var entity = new BlockchainDataEntity
		{
			BlockchainName = "Bitcoin",
			CreatedAt = entityCreatedAt,
			JsonResponse = jsonResponse,
		};

		var result = BlockchainDataEntityMapper.ToCommonBlockData(entity);

		Assert.Equal("BTC.main", result.Name);
		Assert.Equal(12345, result.Height);
		Assert.Equal("abcd1234", result.Hash);
		Assert.Equal(new DateTimeOffset(2023, 5, 1, 10, 15, 30, TimeSpan.Zero), result.Time);
		Assert.Equal(new Uri("https://example.com/latest"), result.LatestUrl);
		Assert.Equal("prevhash123", result.PreviousHash);
		Assert.Equal(new Uri("https://example.com/previous"), result.PreviousUrl);
		Assert.Equal(8, result.PeerCount);
		Assert.Equal(42, result.UnconfirmedCount);
		Assert.Equal(100, result.HighGasPrice);
		Assert.Equal(50, result.MediumGasPrice);
		Assert.Equal(10, result.LowGasPrice);
		Assert.Equal(5, result.HighPriorityFee);
		Assert.Equal(3, result.MediumPriorityFee);
		Assert.Equal(1, result.LowPriorityFee);
		Assert.Equal(2000, result.HighFeePerKb);
		Assert.Equal(1000, result.MediumFeePerKb);
		Assert.Equal(500, result.LowFeePerKb);
		Assert.Equal(21000, result.BaseFee);
		Assert.Equal(12000, result.LastForkHeight);
		Assert.Equal("forkhash456", result.LastForkHash);
		Assert.Equal((DateTime?)entityCreatedAt, result.CreatedAt);
	}

	[Fact]
	public void ToCommonBlockData_MapsOnlyRequiredProperties()
	{
		var jsonResponse = """
			{
				"name": "eth",
				"hash": "hash789",
				"latest_url": "https://example.com/latest2",
				"previous_hash": "prevhash789",
				"previous_url": "https://example.com/previous2",
				"last_fork_hash": "forkhash789"
			}
			""";

		var entityCreatedAt = new DateTime(2023, 1, 1, 0, 0, 0);

		var entity = new BlockchainDataEntity
		{
			BlockchainName = "ETH.test4",
			CreatedAt = entityCreatedAt,
			JsonResponse = jsonResponse,
		};

		var result = BlockchainDataEntityMapper.ToCommonBlockData(entity);

		Assert.Equal("eth", result.Name);
		Assert.Equal("hash789", result.Hash);
		Assert.Equal(new Uri("https://example.com/latest2"), result.LatestUrl);
		Assert.Equal("prevhash789", result.PreviousHash);
		Assert.Equal(new Uri("https://example.com/previous2"), result.PreviousUrl);
		Assert.Equal("forkhash789", result.LastForkHash);

		Assert.Equal(0, result.Height);
		Assert.Equal(default, result.Time);
		Assert.Equal(0, result.PeerCount);
		Assert.Equal(0, result.UnconfirmedCount);
		Assert.Equal(0, result.LastForkHeight);
		Assert.Null(result.HighGasPrice);
		Assert.Null(result.MediumGasPrice);
		Assert.Null(result.LowGasPrice);
		Assert.Null(result.HighPriorityFee);
		Assert.Null(result.MediumPriorityFee);
		Assert.Null(result.LowPriorityFee);
		Assert.Null(result.HighFeePerKb);
		Assert.Null(result.MediumFeePerKb);
		Assert.Null(result.LowFeePerKb);
		Assert.Null(result.BaseFee);

		Assert.Equal(entityCreatedAt, result.CreatedAt);
	}

	[Fact]
	public void ToCommonBlockData__ThrowsOnEmptyJson()
	{
		var entity = new BlockchainDataEntity
		{
			BlockchainName = "ETH.test4",
			CreatedAt = DateTime.UtcNow,
			JsonResponse = "null",
		};

		var exception = Assert.Throws<InvalidOperationException>(
			() => BlockchainDataEntityMapper.ToCommonBlockData(entity));

		Assert.Contains(nameof(BlockchainDataEntity.JsonResponse), exception.Message, StringComparison.Ordinal);
		Assert.Contains(entity.BlockchainName, exception.Message, StringComparison.Ordinal);
	}

	[Fact]
	public void ToCommonBlockData_ThrowsOnMalformedJson()
	{
		var entity = new BlockchainDataEntity
		{
			BlockchainName = "LTC",
			CreatedAt = DateTime.UtcNow,
			JsonResponse = "{ mAlFoRmEd",
		};

		Assert.Throws<JsonException>(() => BlockchainDataEntityMapper.ToCommonBlockData(entity));
	}

	[Fact]
	public void ToCommonBlockData_JsonMissingRequiredProperties_Throws()
	{
		var entity = new BlockchainDataEntity
		{
			BlockchainName = "USDC",
			CreatedAt = DateTime.UtcNow,
			JsonResponse = "{}",
		};

		Assert.Throws<JsonException>(() => BlockchainDataEntityMapper.ToCommonBlockData(entity));
	}

	[Fact]
	public void ToCommonBlockData_EmptyJson_Throws()
	{
		var entity = new BlockchainDataEntity
		{
			BlockchainName = "USDT",
			CreatedAt = DateTime.UtcNow,
			JsonResponse = string.Empty,
		};

		Assert.Throws<JsonException>(() => BlockchainDataEntityMapper.ToCommonBlockData(entity));
	}

	[Fact]
	public void ToCommonBlockData_NullJson_Throws()
	{
		var entity = new BlockchainDataEntity
		{
			BlockchainName = "USDC",
			CreatedAt = DateTime.UtcNow,
			JsonResponse = null!,
		};

		Assert.Throws<ArgumentNullException>(() => BlockchainDataEntityMapper.ToCommonBlockData(entity));
	}
}
