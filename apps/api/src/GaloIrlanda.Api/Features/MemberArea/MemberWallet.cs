using System.Globalization;
using System.Text.Json.Nodes;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Integrations.GoogleWallet;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Features.MemberArea;

/// <summary>
/// Carteirinha no Google Wallet (ADR 0011): passe genérico com o mesmo QR da carteirinha. O QR continua
/// sendo a fonte da verdade no pub parceiro; o passe só espelha nome, número e mensalidade, e é atualizado
/// quando a mensalidade muda, o sócio troca de nome ou a carteirinha é reemitida.
/// </summary>
public sealed class MemberWallet(
    AppDbContext db,
    MemberCard card,
    GoogleWalletSigner signer,
    IGoogleWalletApi googleApi,
    IOptions<GoogleWalletOptions> options,
    IConfiguration configuration,
    ILogger<MemberWallet> log)
{
    /// <summary>Data de validade no fuso de Dublin (ADR 0009). Imagem sem tzdata: cai para UTC em vez de quebrar.</summary>
    private static readonly TimeZoneInfo Dublin =
        TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Dublin", out var dublin) ? dublin : TimeZoneInfo.Utc;

    public bool IsEnabled => options.Value.IsConfigured;

    public string ClassId => options.Value.ClassId;

    public string? CallbackUrl => string.IsNullOrWhiteSpace(options.Value.CallbackUrl) ? null : options.Value.CallbackUrl;

    public string SaveUrl(Member member, MembershipState state) => signer.SaveUrl(PassClass(), PassObject(member, state));

    /// <summary>Cria a classe ou atualiza a existente com o endereço dos avisos de salvar/remover (ADR 0019).</summary>
    public Task EnsureClassAsync(CancellationToken ct) => googleApi.UpsertGenericClassAsync(ClassId, PassClass(), ct);

    /// <summary>Sócio dono de um passe, pelo id do objeto (<c>{IssuerId}.socio-{userId}</c>).</summary>
    public bool TryGetUserId(string objectId, out Guid userId)
    {
        var prefix = $"{options.Value.IssuerId}.socio-";
        userId = Guid.Empty;
        return objectId.StartsWith(prefix, StringComparison.Ordinal)
            && Guid.TryParseExact(objectId[prefix.Length..], "N", out userId);
    }

    private JsonObject PassClass()
    {
        var passClass = new JsonObject { ["id"] = ClassId };
        if (CallbackUrl is { } url) passClass["callbackOptions"] = new JsonObject { ["url"] = url };
        return passClass;
    }

    /// <summary>
    /// Atualiza o passe do sócio, se ele já salvou no Wallet. Chame depois do <c>SaveChangesAsync</c>.
    /// Nunca derruba quem chamou: o passe é um extra, então falha do Google vira só log.
    /// </summary>
    public async Task SyncAsync(Guid userId, CancellationToken ct)
    {
        if (!IsEnabled) return;
        try
        {
            var member = await db.Members.AsNoTracking().FirstOrDefaultAsync(m => m.UserId == userId, ct);
            if (member is null) return;

            // Conta excluída: o passe vence, mesmo que a assinatura ainda esteja correndo até o fim do período.
            var erased = await db.Users.AnyAsync(u => u.Id == userId && u.Status == UserStatus.Erased, ct);
            var state = erased ? MembershipState.None : await MemberStatus.StateAsync(db, userId, ct);
            await googleApi.PatchGenericObjectAsync(ObjectId(member), PassObject(member, state), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(ex, "Não foi possível atualizar o passe do Google Wallet do sócio {UserId}", userId);
        }
    }

    private string ObjectId(Member member) => $"{options.Value.IssuerId}.socio-{member.UserId:N}";

    private JsonObject PassObject(Member member, MembershipState state)
    {
        var number = member.MemberNumber.ToString("0000", CultureInfo.InvariantCulture);
        var (situation, passState) = Situation(state);
        var validUntil = state is { IsActive: true, CurrentPeriodEnd: { } end }
            ? TimeZoneInfo.ConvertTime(end, Dublin).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
            : "—";

        return new JsonObject
        {
            ["id"] = ObjectId(member),
            ["classId"] = options.Value.ClassId,
            ["state"] = passState,
            ["hexBackgroundColor"] = "#121110",
            ["logo"] = Image(options.Value.LogoUrl ?? $"{SiteUrl}/logo-512.png", "Logo do Galo Irlanda"),
            // Carteirinha de sócio, não cartão de embarque: no Wallet o passe precisa se explicar sozinho.
            ["cardTitle"] = Text("Galo Irlanda"),
            ["subheader"] = Text("Sócio"),
            ["header"] = Text(member.FullName),
            ["barcode"] = new JsonObject
            {
                ["type"] = "QR_CODE",
                ["value"] = card.VerificationUrl(card.Token(member)),
                ["alternateText"] = $"Sócio nº {number}",
            },
            ["textModulesData"] = new JsonArray
            {
                Module("numero", "Nº de sócio", number),
                Module("mensalidade", "Mensalidade", situation),
                Module("tarifa", "Tarifa", MemberCard.PlanName(state.Interval)),
                Module("validade", "Válido até", validUntil),
                Module("aviso", "Aviso", "Torcida independente. Sem vínculo oficial com o Clube Atlético Mineiro."),
            },
            ["linksModuleData"] = new JsonObject
            {
                ["uris"] = new JsonArray
                {
                    new JsonObject { ["id"] = "socio", ["uri"] = $"{SiteUrl}/member", ["description"] = "Área do sócio" },
                },
            },
        };
    }

    /// <summary>Em dia → ativo. Assinatura encerrada → passe vencido (vai para "Vencidos" no Wallet). Senão, pendente.</summary>
    private static (string Text, string State) Situation(MembershipState state) => state switch
    {
        { IsActive: true } => ("Em dia", "ACTIVE"),
        { Status: "canceled" or "incomplete_expired" or "none" } => ("Encerrada", "EXPIRED"),
        _ => ("Pendente", "ACTIVE"),
    };

    private string SiteUrl => configuration["Site:PublicUrl"] ?? "";

    private static JsonObject Text(string value) => new()
    {
        ["defaultValue"] = new JsonObject { ["language"] = "pt-BR", ["value"] = value },
    };

    private static JsonObject Image(string uri, string description) => new()
    {
        ["sourceUri"] = new JsonObject { ["uri"] = uri },
        ["contentDescription"] = Text(description),
    };

    private static JsonObject Module(string id, string header, string body) => new()
    {
        ["id"] = id, ["header"] = header, ["body"] = body,
    };
}
