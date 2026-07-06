using FluentValidation;

namespace IcmTest.Application.Validation;

public class GetBlockHistoryQueryValidator:AbstractValidator<GetBlockHistoryQuery>
{
	public GetBlockHistoryQueryValidator()
	{
		RuleFor(x => x.BlockName)
			.NotEmpty().WithMessage("Block name must not be empty.");
		RuleFor(x => x.Depth)
			.GreaterThan(0).WithMessage("Depth must be greater than 0.")
			.LessThanOrEqualTo(1000).WithMessage("Depth must be less than or equal to 1000.");
	}
}
