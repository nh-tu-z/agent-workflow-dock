using Microsoft.AspNetCore.Http;

namespace AgentDock.Gateway;

/// <summary>Enforces the optional gateway API key (x-api-key or Authorization: Bearer).</summary>
public sealed class ApiKeyMiddleware(RequestDelegate next, ConfigHolder config)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        var required = config.Current.ApiKey;
        if (string.IsNullOrEmpty(required) || ctx.Request.Path.StartsWithSegments("/health"))
        {
            await next(ctx);
            return;
        }

        var provided = ctx.Request.Headers["x-api-key"].ToString();
        if (string.IsNullOrEmpty(provided))
        {
            var auth = ctx.Request.Headers.Authorization.ToString();
            if (auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) provided = auth[7..];
        }

        if (!string.Equals(provided, required, StringComparison.Ordinal))
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await ctx.Response.WriteAsJsonAsync(new ErrorBody("unauthorized", "Invalid AgentDock API key"),
                GatewayJsonContext.Default.ErrorBody);
            return;
        }

        await next(ctx);
    }
}
