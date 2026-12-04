namespace GaloIrlanda.Api.Common.Auth;

public static class Roles
{
    public const string Admin = "admin";
    public const string Editor = "editor";
    public const string Member = "member";

    /// <summary>Nome antigo de <see cref="Member"/>, ainda gravado em contas anteriores. Sai na etapa de contrair (ADR 0030).</summary>
    public const string LegacyMember = "socio";
}

public static class Policies
{
    /// <summary>Só administradores (excluir conteúdo, gerenciar usuários).</summary>
    public const string Admin = "admin";

    /// <summary>Editores e administradores (criar e editar conteúdo).</summary>
    public const string Editor = "editor";

    /// <summary>Sócios (área do sócio).</summary>
    public const string Member = "member";
}
