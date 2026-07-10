using System.Text.Json;
using BasicAPI.Common;
using BasicAPI.Exceptions;
namespace BasicAPI.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public GlobalExceptionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (NotFoundException ex)
        {
            await HandleException(context, 404, ex.Message);
        }
        catch (BadRequestException ex)
        {
            await HandleException(context, 400, ex.Message);
        }
        catch (Exception)
        {
            await HandleException(context, 500, "Internal server error");
        }
    }

    private static async Task HandleException(HttpContext context, int statusCode, string message)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var response = new ApiResponse<object>
        {
            Success = false,
            Message = message,
            Data = null
        };

        var json = JsonSerializer.Serialize(response);

        await context.Response.WriteAsync(json);
    }
}