using FluentValidation;

namespace IcmTest.Application.Validation;

public class SaveBlockCommandValidator:AbstractValidator<SaveBlockCommand>
{
	public SaveBlockCommandValidator()
	{
		RuleFor(x => x.BlockName)
			//.NotNull()
			.NotEmpty().WithMessage("Block name must not be empty.");
		RuleFor(x => x.RawData)
			//.NotNull()
			.NotEmpty().WithMessage("Raw data must not be empty.");
	}
}
