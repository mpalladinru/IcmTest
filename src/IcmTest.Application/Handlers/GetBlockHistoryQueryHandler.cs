using IcmTest.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace IcmTest.Application.Handlers;

public class GetBlockHistoryQueryHandler(IDbContextFactory<IcmTestDbContext> dbContextFactory) : IRequestHandler<GetBlockHistoryQuery, IList<CommonBlockData>>
{
	private readonly IDbContextFactory<IcmTestDbContext> _dbContextFactory = dbContextFactory;

	public async Task<IList<CommonBlockData>> Handle(GetBlockHistoryQuery request, CancellationToken cancellationToken)
	{
		await using var db = _dbContextFactory.CreateDbContext();

		var data = await db.BlockchainData
			.Where(b => b.BlockchainName.ToUpper() == request.BlockName.ToUpper())
			.OrderByDescending(b => b.CreatedAt)
			.Take(request.Depth)
			.ToListAsync(cancellationToken);

		return [.. data.Select(BlockchainDataEntityMapper.ToCommonBlockData)];
	}
}