using System.Text.Json.Serialization;

namespace IcmTest.Application;

public class CommonBlockCypherResponse
{
	[JsonPropertyName("name")]
	public required string Name { get; init; }

	[JsonPropertyName("height")]
	public int Height { get; init; }

	[JsonPropertyName("hash")]
	public required string Hash { get; init; }

	[JsonPropertyName("time")]
	public DateTimeOffset Time { get; init; }

	[JsonPropertyName("latest_url")]
	public required Uri LatestUrl { get; init; }

	[JsonPropertyName("previous_hash")]
	public required string PreviousHash { get; init; }

	[JsonPropertyName("previous_url")]
	public required Uri PreviousUrl { get; init; }

	[JsonPropertyName("peer_count")]
	public int PeerCount { get; init; }

	[JsonPropertyName("unconfirmed_count")]
	public int UnconfirmedCount { get; init; }

	[JsonPropertyName("high_gas_price")]
	public long? HighGasPrice { get; init; }

	[JsonPropertyName("medium_gas_price")]
	public long? MediumGasPrice { get; init; }

	[JsonPropertyName("low_gas_price")]
	public long? LowGasPrice { get; init; }

	[JsonPropertyName("high_priority_fee")]
	public long? HighPriorityFee { get; init; }

	[JsonPropertyName("medium_priority_fee")]
	public long? MediumPriorityFee { get; init; }

	[JsonPropertyName("low_priority_fee")]
	public long? LowPriorityFee { get; init; }

	[JsonPropertyName("high_fee_per_kb")]
	public long? HighFeePerKb { get; init; }

	[JsonPropertyName("medium_fee_per_kb")]
	public long? MediumFeePerKb { get; init; }

	[JsonPropertyName("low_fee_per_kb")]
	public long? LowFeePerKb { get; init; }

	[JsonPropertyName("base_fee")]
	public long? BaseFee { get; init; }

	[JsonPropertyName("last_fork_height")]
	public int LastForkHeight { get; init; }

	[JsonPropertyName("last_fork_hash")]
	public required string LastForkHash { get; init; }
}
