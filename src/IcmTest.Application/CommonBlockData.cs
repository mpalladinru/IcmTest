using System.Text.Json.Serialization;

namespace IcmTest.Application;

public class CommonBlockData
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

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	[JsonPropertyName("high_gas_price")]
	public long? HighGasPrice { get; init; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	[JsonPropertyName("medium_gas_price")]
	public long? MediumGasPrice { get; init; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	[JsonPropertyName("low_gas_price")]
	public long? LowGasPrice { get; init; }
	
	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	[JsonPropertyName("high_priority_fee")]
	public long? HighPriorityFee { get; init; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	[JsonPropertyName("medium_priority_fee")]
	public long? MediumPriorityFee { get; init; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	[JsonPropertyName("low_priority_fee")]
	public long? LowPriorityFee { get; init; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	[JsonPropertyName("high_fee_per_kb")]
	public long? HighFeePerKb { get; init; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	[JsonPropertyName("medium_fee_per_kb")]
	public long? MediumFeePerKb { get; init; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	[JsonPropertyName("low_fee_per_kb")]
	public long? LowFeePerKb { get; init; }

	[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
	[JsonPropertyName("base_fee")]
	public long? BaseFee { get; init; }

	[JsonPropertyName("last_fork_height")]
	public int LastForkHeight { get; init; }

	[JsonPropertyName("last_fork_hash")]
	public required string LastForkHash { get; init; }

	[JsonPropertyName("created_at")]
	public DateTime? CreatedAt { get; set; }
}
