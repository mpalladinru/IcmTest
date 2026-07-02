using IcmTest.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace IcmTest.Application;

/*public class SaveBlockCommandHandler : IRequestHandler<SaveBlockCommand>
{
	private readonly IBlockRepository _blockRepository;
	public SaveBlockCommandHandler(IBlockRepository blockRepository)
	{
		_blockRepository = blockRepository;
	}
	public async Task<Unit> Handle(SaveBlockCommand request, CancellationToken cancellationToken)
	{
		var blockData = new BlockchainData
		{
			BlockchainName = request.BlockName,
			JsonResponse = request.RawData,
			CreatedAt = DateTime.UtcNow
		};
		await _blockRepository.SaveBlockDataAsync(blockData);
		return Unit.Value;
	}
}*/

public class SaveBlockCommandHandler(IDbContextFactory<IcmTestDbContext> dbContextFactory) : IRequestHandler<SaveBlockCommand>
{
	private readonly IDbContextFactory<IcmTestDbContext> _dbContextFactory = dbContextFactory;

	public async Task Handle(SaveBlockCommand request, CancellationToken cancellationToken)
	{
		using var db = _dbContextFactory.CreateDbContext();
		db.Add(new Data.Entities.BlockchainData
		{
			BlockchainName = request.BlockName,
			CreatedAt = DateTime.UtcNow,
			JsonResponse = request.RawData
		});
		await db.SaveChangesAsync(cancellationToken);
	}
}
