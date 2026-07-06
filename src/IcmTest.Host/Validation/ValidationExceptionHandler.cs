using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace IcmTest.Host.Validation;

public class ValidationExceptionHandler : IExceptionHandler
{
	public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
	{
		if (exception is not ValidationException validationException)
			return false;

		var problemDetails = new ValidationProblemDetails(
			validationException.Errors
				.GroupBy(e => e.PropertyName)
				.ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
		{
			Status = StatusCodes.Status400BadRequest,
			Title = "Validation failed",
		};

		httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
		await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
		return true;
	}
}
