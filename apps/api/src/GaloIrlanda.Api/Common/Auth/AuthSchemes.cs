namespace GaloIrlanda.Api.Common.Auth;

/// <summary>
/// Como uma requisição se identifica: pelo cookie (site) ou por <c>Authorization: Bearer</c> (app nativo,
/// ADR 0035). As duas são a mesma sessão no banco; as políticas não distinguem.
/// </summary>
public static class AuthSchemes
{
    /// <summary>O padrão: escolhe um dos outros dois pela requisição.</summary>
    public const string Session = "Session";
    public const string Bearer = "Bearer";
}
