using MediatR;

namespace IcmTest.Application;

public record GetBlockHistoryQuery(string BlockName, int Depth) : IRequest<IList<CommonBlockData>>;
