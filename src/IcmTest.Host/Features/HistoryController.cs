using IcmTest.Application;
using IcmTest.Data.Entities;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace IcmTest.Host.Features
{
	[Route("history")]
	[ApiController]
	public class HistoryController(IMediator mediator) : ControllerBase
	{
		private readonly IMediator _mediator = mediator;

		[HttpGet("{name}/{branch}")]
		[ProducesResponseType(typeof(List<BlockchainDataEntity>), 200)]
		public async Task<IActionResult> GetHistory(string name, string branch, CancellationToken cancellationToken)
		{
			return Ok(await _mediator.Send(new GetBlockHistoryQuery($"{name}.{branch}", 100), cancellationToken));
		}
	}
}
