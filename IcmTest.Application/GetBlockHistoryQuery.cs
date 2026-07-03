using MediatR;

namespace IcmTest.Application;

public record GetBlockHistoryQuery(string BlockName, int Depth = 100) : IRequest<IList<CommonBlockData>>;
