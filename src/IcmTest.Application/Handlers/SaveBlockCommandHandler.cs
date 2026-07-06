using IcmTest.Data;
using IcmTest.Data.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace IcmTest.Application.Handlers;

public class SaveBlockCommandHandler(IDbContextFactory<IcmTestDbContext> dbContextFactory) : IRequestHandler<SaveBlockCommand>
{
	private readonly IDbContextFactory<IcmTestDbContext> _dbContextFactory = dbContextFactory;

	public async Task Handle(SaveBlockCommand request, CancellationToken cancellationToken)
	{
		await using var db = _dbContextFactory.CreateDbContext();
		db.Add(new BlockchainDataEntity
		{
			BlockchainName = request.BlockName,
			CreatedAt = DateTime.UtcNow,
			JsonResponse = request.RawData
		});
		await db.SaveChangesAsync(cancellationToken);
	}
}
