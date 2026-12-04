using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Benefits;
using GaloIrlanda.Api.Features.Cities;
using GaloIrlanda.Api.Features.Events;
using GaloIrlanda.Api.Features.Landing;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Features.Membership;
using GaloIrlanda.Api.Features.Milestones;
using GaloIrlanda.Api.Features.Polls;
using GaloIrlanda.Api.Features.Settings;
using GaloIrlanda.Api.Tests.Support;

namespace GaloIrlanda.Api.Tests.Features.Content;

/// <summary>Campos opcionais em inglês no conteúdo do admin (ADR 0031 e 0032): vazios, vale o português.</summary>
public sealed class EnglishContentTests(ApiFactory api) : IAsyncLifetime
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin", Blurb = "Sede da bagunça.", IsActive = true });
        await api.SeedAsync(new SiteSettings { KitContents = "Camisa e adesivo" });
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private static HttpClient English(HttpClient client)
    {
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
        return client;
    }

    private DateTimeOffset Soon => api.Clock.GetUtcNow().AddDays(3);

    private CreateEvent.Request Meetup(string? titleEn, string? placeEn) => new(
        EventKind.Meetup, "Pelada no parque", Soon, "DUB", null, "Na casa do Zé", null, null, null, null, null,
        EventStatus.Confirmed, null, 0, true, TitleEn: titleEn, VenueNoteEn: placeEn);

    [Fact]
    public async Task Public_pages_show_english_when_it_was_written_and_portuguese_otherwise()
    {
        var editor = await api.CreateClientAsAsync(Roles.Editor);
        var city = Assert.Single((await editor.GetFromJsonAsync<List<ListCities.Item>>("/api/admin/cities", Json.Options, Ct))!);
        await editor.PutAsJsonAsync("/api/admin/cities/DUB",
            new UpdateCity.Request("Dublin", city.Blurb, null, 1, true, city.Version, BlurbEn: "Where the noise lives."), Json.Options, Ct);
        await editor.PostAsJsonAsync("/api/admin/milestones",
            new CreateMilestone.Request(1908, "O Galo nasce.", null, 0, true, TextEn: "  "), Json.Options, Ct);
        await editor.PostAsJsonAsync("/api/admin/events", Meetup("Kickabout in the park", null), Json.Options, Ct);

        var english = await English(api.CreateClient()).GetFromJsonAsync<GetLanding.Response>("/api/public/landing", Json.Options, Ct);
        var portuguese = await api.CreateClient().GetFromJsonAsync<GetLanding.Response>("/api/public/landing", Json.Options, Ct);

        Assert.Equal("Where the noise lives.", Assert.Single(english!.Cities).Blurb);
        Assert.Equal("Sede da bagunça.", Assert.Single(portuguese!.Cities).Blurb);
        Assert.Equal("O Galo nasce.", Assert.Single(english.Milestones).Text);
        var board = Assert.Single(english.Events);
        Assert.Equal(("Kickabout in the park", "Na casa do Zé"), (board.Title, board.Place));
        Assert.Equal("Pelada no parque", Assert.Single(portuguese.Events).Title);
    }

    [Fact]
    public async Task Calendar_download_follows_the_language_in_the_address()
    {
        var editor = await api.CreateClientAsAsync(Roles.Editor);
        await editor.PostAsJsonAsync("/api/admin/events", Meetup("Kickabout in the park", "At Joe's"), Json.Options, Ct);

        var ics = await api.CreateClient().GetStringAsync("/api/public/events.ics?ui-culture=en", Ct);

        Assert.Contains("SUMMARY:Kickabout in the park", ics);
        Assert.Contains("At Joe's", ics);
        Assert.Contains("/en/#matches", ics);
    }

    [Fact]
    public async Task Kit_benefits_and_polls_reach_the_member_in_their_language()
    {
        var editor = await api.CreateClientAsAsync(Roles.Editor);
        var settings = await editor.GetFromJsonAsync<GetSiteSettings.Response>("/api/admin/settings", Json.Options, Ct);
        var saved = await editor.PutAsJsonAsync("/api/admin/settings", new
        {
            membershipCurrency = "EUR", kitContents = settings!.KitContents, kitContentsEn = "Shirt and sticker",
            version = settings.Version,
        }, Json.Options, Ct);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        await editor.PostAsJsonAsync("/api/admin/benefits",
            new SaveBenefit.Request("Mesa", "No pub", "Reservada", null, false, 0, true, null,
                HeadlineEn: "Table", TitleEn: "At the pub"), Json.Options, Ct);
        await editor.PostAsJsonAsync("/api/admin/polls",
            new CreatePoll.Request("Onde ver o jogo?", null, "se chover, é no pub mesmo", true,
                api.Clock.GetUtcNow().AddDays(-1), Soon, ["No pub", "No parque"], true,
                TitleEn: "Where do we watch?", HandNoteEn: "if it rains, pub it is",
                OptionsEn: ["At the pub", "In the park"]), Json.Options, Ct);
        var (member, _) = await api.CreateMemberClientAsync();
        English(member);

        var benefit = Assert.Single((await member.GetFromJsonAsync<List<ListMemberBenefits.Item>>("/api/member/benefits", Json.Options, Ct))!);
        var poll = Assert.Single((await member.GetFromJsonAsync<List<ListMemberPolls.Item>>("/api/member/polls", Json.Options, Ct))!);
        var plans = await English(api.CreateClient()).GetFromJsonAsync<ListMembershipPlans.Response>("/api/public/membership/plans", Json.Options, Ct);

        Assert.Equal(("Table", "At the pub", "Reservada"), (benefit.Headline, benefit.Title, benefit.Description));
        Assert.Equal(("Where do we watch?", "if it rains, pub it is"), (poll.Title, poll.HandNote));
        Assert.Equal(["At the pub", "In the park"], poll.Options.Select(o => o.Label));
        Assert.Equal("Shirt and sticker", plans!.KitContents);
    }

    [Fact]
    public async Task English_options_can_be_added_after_voting_started_without_touching_the_votes()
    {
        var editor = await api.CreateClientAsAsync(Roles.Editor);
        var opens = api.Clock.GetUtcNow().AddDays(-1);
        await editor.PostAsJsonAsync("/api/admin/polls",
            new CreatePoll.Request("Onde?", null, null, true, opens, Soon, ["Pub", "Parque"], true), Json.Options, Ct);
        var (member, _) = await api.CreateMemberClientAsync();
        var before = Assert.Single((await editor.GetFromJsonAsync<List<ListPolls.Item>>("/api/admin/polls", Json.Options, Ct))!);
        var vote = await member.PostAsJsonAsync($"/api/member/polls/{before.Id}/vote", new VotePoll.Request(before.Options[0].Id), Json.Options, Ct);
        Assert.True(vote.IsSuccessStatusCode);
        before = Assert.Single((await editor.GetFromJsonAsync<List<ListPolls.Item>>("/api/admin/polls", Json.Options, Ct))!);
        api.Clock.Advance(TimeSpan.FromMinutes(1));

        var response = await editor.PutAsJsonAsync($"/api/admin/polls/{before.Id}",
            new UpdatePoll.Request("Onde?", null, null, true, opens, Soon, ["Pub", "Parque"], true, before.Version,
                OptionsEn: ["Pub", "Park"]), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = Assert.Single((await editor.GetFromJsonAsync<List<ListPolls.Item>>("/api/admin/polls", Json.Options, Ct))!);
        Assert.Equal(before.Options.Select(o => (o.Id, o.Votes)), after.Options.Select(o => (o.Id, o.Votes)));
        Assert.Equal(["Pub", "Park"], after.Options.Select(o => o.LabelEn));
        Assert.NotEqual(before.Version, after.Version);
    }

    [Fact]
    public async Task English_options_come_one_for_each_option_and_only_editors_write_them()
    {
        var editor = English(await api.CreateClientAsAsync(Roles.Editor));
        var request = new CreatePoll.Request("Onde?", null, null, true, api.Clock.GetUtcNow(), Soon, ["Pub", "Parque"], true,
            OptionsEn: ["Pub"]);

        var uneven = await editor.PostAsJsonAsync("/api/admin/polls", request, Json.Options, Ct);
        var anonymous = await api.CreateBrowserClient().PostAsJsonAsync("/api/admin/polls", request, Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, uneven.StatusCode);
        var problem = JsonNode.Parse(await uneven.Content.ReadAsStringAsync(Ct))!;
        Assert.StartsWith("In English", (string)problem["errors"]!["optionsEn"]![0]!);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task English_text_respects_the_same_limits()
    {
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        var response = await editor.PostAsJsonAsync("/api/admin/benefits",
            new SaveBenefit.Request("Mesa", "No pub", null, null, false, 0, true, null, HeadlineEn: new string('x', 21)),
            Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
