using IcmTest.Application;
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
		[ProducesResponseType(typeof(IList<CommonBlockData>), 200)]
		public async Task<IActionResult> GetHistory(string name, string branch, int? depth, CancellationToken cancellationToken)
		{
			return Ok(await _mediator.Send(new GetBlockHistoryQuery($"{name}.{branch}", depth ?? 100), cancellationToken));
		}
	}
}
