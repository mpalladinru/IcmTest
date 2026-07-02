using MediatR;

namespace IcmTest.Application;

public class SaveBlockCommand(string BlockName, string RawData) : IRequest
{
	public string BlockName { get; } = BlockName;
	public string RawData { get; } = RawData;
}
