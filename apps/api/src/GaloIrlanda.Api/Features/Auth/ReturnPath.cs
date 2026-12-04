namespace GaloIrlanda.Api.Features.Auth;

/// <summary>Para onde voltar depois de entrar: só caminhos do próprio site, nunca um endereço de fora.</summary>
public static class ReturnPath
{
    public const int MaxLength = 200;

    public static bool IsLocal(string? path) =>
        path is { Length: > 0 and <= MaxLength }
        && path[0] == '/'
        && (path.Length == 1 || path[1] is not ('/' or '\\'))
        && !path.Any(c => char.IsControl(c) || c == '\\');

    /// <summary>"&amp;returnTo=..." para o link do e-mail; vazio sem caminho válido.</summary>
    public static string Query(string? path) => IsLocal(path) ? $"&returnTo={Uri.EscapeDataString(path!)}" : "";
}
