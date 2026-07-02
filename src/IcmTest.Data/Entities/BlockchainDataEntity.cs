namespace IcmTest.Data.Entities;

public class BlockchainDataEntity
{
	public string BlockchainName { get; set; } = null!;

	public DateTime CreatedAt { get; set; }

	public string JsonResponse { get; set; } = null!;
}
