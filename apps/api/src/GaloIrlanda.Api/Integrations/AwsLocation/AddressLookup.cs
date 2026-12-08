using Microsoft.Extensions.Options;

namespace GaloIrlanda.Api.Integrations.AwsLocation;

public sealed class AwsLocationOptions
{
    /// <summary>Chave de API do Amazon Location que só permite <c>geo-places:Geocode</c>.</summary>
    public string? ApiKey { get; set; }

    public string Region { get; set; } = "eu-west-1";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}

public sealed record FoundAddress(string? Line1, string? Line2, string? Town, string? County);

/// <summary>Endereço a partir do Eircode. Interface para os testes não falarem com a AWS.</summary>
public interface IAddressLookup
{
    /// <summary><c>null</c> quando não acha ou o serviço falha: a pessoa digita. Nunca lança.</summary>
    Task<FoundAddress?> FindAsync(string eircode, CancellationToken ct);
}

public sealed class AwsAddressLookup(
    HttpClient http, IOptions<AwsLocationOptions> options, ILogger<AwsAddressLookup> log) : IAddressLookup
{
    private sealed record Query(string PostalCode);

    private sealed record Body(Query QueryComponents, int MaxResults, string Language, string IntendedUse);

    private sealed record Area(string? Name);

    private sealed record Address(
        string? PostalCode, string? AddressNumber, string? Street, string? Building, string? SubDistrict,
        string? District, string? Locality, Area? SubRegion);

    private sealed record Item(Address? Address);

    private sealed record Reply(IReadOnlyList<Item>? ResultItems);

    public async Task<FoundAddress?> FindAsync(string eircode, CancellationToken ct)
    {
        var url = $"https://places.geo.{options.Value.Region}.amazonaws.com/v2/geocode" +
                  $"?key={Uri.EscapeDataString(options.Value.ApiKey!)}";
        // "Storage": o endereço fica no pedido, e os termos da AWS exigem avisar (cobrança maior).
        var body = new Body(new Query(eircode), 1, "en", "Storage");
        try
        {
            // Os nomes vão como a AWS escreve (PascalCase), não no camelCase padrão.
            using var response = await http.PostAsJsonAsync(url, body, System.Text.Json.JsonSerializerOptions.Default, ct);
            if (!response.IsSuccessStatusCode)
            {
                log.LogError("Amazon Location respondeu {Status} à busca de endereço", (int)response.StatusCode);
                return null;
            }
            var reply = await response.Content.ReadFromJsonAsync<Reply>(ct);
            return Read(reply?.ResultItems?.FirstOrDefault()?.Address, eircode);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            // Sem o Eircode nem o endereço da chamada (leva a chave) no log.
            log.LogError("Não foi possível consultar o Amazon Location: {Error}", ex.GetType().Name);
            return null;
        }
    }

    private static FoundAddress? Read(Address? address, string eircode)
    {
        if (address is null) return null;
        var wanted = eircode.Replace(" ", "");
        var got = address.PostalCode?.Replace(" ", "") ?? "";
        // Resultado de outro lugar não serve. Só a área (3 primeiros) dá cidade e condado, sem a rua.
        if (got.Length < 3 || !wanted.StartsWith(got, StringComparison.OrdinalIgnoreCase)) return null;
        var exact = got.Length == wanted.Length;

        var street = Join(address.AddressNumber, address.Street);
        var line1 = exact ? street ?? address.Building : null;
        var line2 = exact && street is not null ? address.Building : null;
        // Em Dublin o distrito postal ("Dublin 2") é o que vai no envelope.
        var town = address.District?.StartsWith("Dublin ", StringComparison.Ordinal) == true
            ? address.District
            : address.Locality ?? address.District;
        if (exact && line2 is null && address.SubDistrict != town) line2 = address.SubDistrict;
        var county = address.SubRegion?.Name?.Replace("County ", "");

        return line1 is null && town is null && county is null ? null : new FoundAddress(line1, line2, town, county);
    }

    private static string? Join(string? number, string? street) =>
        street is null ? null : number is null ? street : $"{number} {street}";
}

internal sealed class NoAddressLookup : IAddressLookup
{
    public Task<FoundAddress?> FindAsync(string eircode, CancellationToken ct) => Task.FromResult<FoundAddress?>(null);
}

public static class AwsLocationSetup
{
    public static IServiceCollection AddAwsLocation(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection("AwsLocation");
        services.Configure<AwsLocationOptions>(section);
        if (string.IsNullOrWhiteSpace(section["ApiKey"]))
            services.AddSingleton<IAddressLookup, NoAddressLookup>();
        else
            services.AddHttpClient<IAddressLookup, AwsAddressLookup>(c => c.Timeout = TimeSpan.FromSeconds(5));
        return services;
    }
}
