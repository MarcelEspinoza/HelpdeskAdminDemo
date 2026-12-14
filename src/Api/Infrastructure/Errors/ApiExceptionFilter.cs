using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace HelpdeskAdmin.Api.Infrastructure.Errors;

internal sealed class ApiExceptionFilter(ProblemDetailsFactory problemDetailsFactory) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        var problem = context.Exception switch
        {
            NotFoundException notFound => CreateProblem(context, StatusCodes.Status404NotFound, "Resource not found", notFound.Message),
            ConflictException conflict => CreateProblem(context, StatusCodes.Status409Conflict, "Request conflicts with the current state", conflict.Message),
            RequestValidationException invalid => CreateValidationProblem(context, invalid),
            _ => null
        };

        if (problem is null)
        {
            return;
        }

        context.Result = new ObjectResult(problem) { StatusCode = problem.Status };
        context.ExceptionHandled = true;
    }

    private ProblemDetails CreateProblem(ExceptionContext context, int statusCode, string title, string detail) =>
        problemDetailsFactory.CreateProblemDetails(context.HttpContext, statusCode, title, detail: detail);

    private ValidationProblemDetails CreateValidationProblem(ExceptionContext context, RequestValidationException exception)
    {
        var modelState = new ModelStateDictionary();
        foreach (var (field, messages) in exception.Errors)
        {
            foreach (var message in messages)
            {
                modelState.AddModelError(field, message);
            }
        }

        return problemDetailsFactory.CreateValidationProblemDetails(context.HttpContext, modelState, StatusCodes.Status400BadRequest);
    }
}
