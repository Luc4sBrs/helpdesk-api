using System.Net;
using HelpDesk.Api.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

namespace HelpDesk.Api.Middleware;

public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Cliente cancelou a requisição; não é erro do servidor.
        }
        catch (Exception ex)
        {
            var statusCode = ex switch
            {
                UnauthorizedException => StatusCodes.Status401Unauthorized,
                ForbiddenException => StatusCodes.Status403Forbidden,
                NotFoundException => StatusCodes.Status404NotFound,
                ConflictException => StatusCodes.Status409Conflict,
                ValidationException or BadHttpRequestException => StatusCodes.Status400BadRequest,
                _ => StatusCodes.Status500InternalServerError
            };

            var message = statusCode == StatusCodes.Status500InternalServerError
                ? "Ocorreu um erro inesperado no servidor."
                : ex.Message;

            if (statusCode >= 500)
                logger.LogError(ex, "Erro não tratado na requisição {Method} {Path} (TraceId: {TraceId})",
                    context.Request.Method, context.Request.Path, context.TraceIdentifier);
            else
                logger.LogWarning("Erro de negócio ({StatusCode}) na requisição {Method} {Path}: {Message}",
                    statusCode, context.Request.Method, context.Request.Path, ex.Message);

            var problem = new ProblemDetails
            {
                Type = $"https://httpstatuses.io/{statusCode}",
                Title = ReasonPhrases.GetReasonPhrase(statusCode),
                Status = statusCode,
                Detail = message,
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
        }
    }
}
