using MediatR;

namespace IcmTest.Application;

public record SaveBlockCommand(string BlockName, string RawData) : IRequest;
