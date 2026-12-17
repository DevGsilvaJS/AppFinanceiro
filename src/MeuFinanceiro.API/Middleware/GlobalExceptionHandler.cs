using FluentValidation;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Domain.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace MeuFinanceiro.API.Middleware;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var status = StatusCodes.Status500InternalServerError;
        var title = "Erro interno.";
        string? detail = null;
        IDictionary<string, string[]>? errors = null;

        switch (exception)
        {
            case ValidationException validation:
                status = StatusCodes.Status400BadRequest;
                title = "Requisição inválida.";
                errors = validation.Errors
                    .GroupBy(failure => failure.PropertyName)
                    .ToDictionary(
                        group => group.Key,
                        group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray());
                break;
            case DomainException domain:
                status = StatusCodes.Status400BadRequest;
                title = "Regra de negócio violada.";
                detail = domain.Message;
                break;
            case NotFoundException notFound:
                status = StatusCodes.Status404NotFound;
                title = "Recurso não encontrado.";
                detail = notFound.Message;
                break;
            case ConflictException conflict:
                status = StatusCodes.Status409Conflict;
                title = "Conflito.";
                detail = conflict.Message;
                break;
            case UnauthorizedException unauthorized:
                status = StatusCodes.Status401Unauthorized;
                title = "Não autorizado.";
                detail = unauthorized.Message;
                break;
            default:
                if (environment.IsDevelopment())
                    detail = exception.Message;
                break;
        }

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(
                exception,
                "Erro não tratado em {Method} {Path}.",
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            logger.LogWarning(
                "Falha ao processar {Method} {Path}: {Message}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                exception.Message);
        }

        Dictionary<string, object?>? extensions = null;
        if (errors is not null)
        {
            extensions = new Dictionary<string, object?>
            {
                ["errors"] = errors
            };
        }

        await Results.Problem(
            title: title,
            detail: detail,
            statusCode: status,
            instance: httpContext.Request.Path,
            type: $"https://httpstatuses.com/{status}",
            extensions: extensions).ExecuteAsync(httpContext);

        return true;
    }
}
