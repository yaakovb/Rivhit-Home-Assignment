using TimeClock.Application.Auth;
using TimeClock.Infrastructure.Persistence;

namespace TimeClock.Api.Auth;

/// <summary>
/// Sets the request's tenant from the authenticated caller's company claim, never from the body,
/// route or query string (D-042). Without it every tenant query returns nothing.
/// </summary>
public static class TenantMiddleware
{
    public static IApplicationBuilder UseTenantFromCaller(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            if (context.User.Identity?.IsAuthenticated == true && CallerClaims.CompanyIdOf(context.User) is { } companyId)
            {
                context.RequestServices.GetRequiredService<TenantContext>().Set(companyId);
            }

            await next(context);
        });
}
