namespace GaloIrlanda.Api.Common.Http;

/// <summary>
/// Os prefixos de antes do ADR 0030 respondem junto com os novos, para abas abertas não quebrarem no deploy.
/// Remover numa versão seguinte (expandir → contrair, ADR 0015).
/// </summary>
public static class LegacyApiPaths
{
    private static readonly (PathString Old, PathString New)[] Prefixes =
        [("/api/socio", "/api/member"), ("/api/conta", "/api/account")];

    /// <summary>Chame antes de <c>UseRouting</c>.</summary>
    public static IApplicationBuilder UseLegacyApiPaths(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            foreach (var (old, renamed) in Prefixes)
            {
                if (!context.Request.Path.StartsWithSegments(old, out var rest)) continue;
                context.Request.Path = renamed.Add(rest);
                break;
            }
            return next(context);
        });
}
