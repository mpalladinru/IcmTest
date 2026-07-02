using IcmTest.Data.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace IcmTest.Application.Handlers;

public class GetBlockHistoryQueryHandler(IDbContextFactory<Data.IcmTestDbContext> dbContextFactory) : IRequestHandler<GetBlockHistoryQuery, List<BlockchainDataEntity>>
{
	private readonly IDbContextFactory<Data.IcmTestDbContext> _dbContextFactory = dbContextFactory;
	public async Task<List<BlockchainDataEntity>> Handle(GetBlockHistoryQuery request, CancellationToken cancellationToken)
	{
		await using var db = _dbContextFactory.CreateDbContext();
		return await db.BlockchainData
			.Where(b => b.BlockchainName == request.BlockName)
			.OrderByDescending(b => b.CreatedAt)
			.Take(request.Depth)
			.ToListAsync(cancellationToken);
	}
}