using IcmTest.Data.Entities;
using System.Text.Json;

namespace IcmTest.Application;

public static class BlockchainDataEntityMapper
{
	public static CommonBlockData ToCommonBlockData(BlockchainDataEntity entity)
	{
		var blockData = JsonSerializer.Deserialize<CommonBlockData>(entity.JsonResponse)
			?? throw new InvalidOperationException($"Unable to deserialize {nameof(BlockchainDataEntity.JsonResponse)} for {entity.BlockchainName}.");

		blockData.CreatedAt = entity.CreatedAt;
		return blockData;
	}
}
