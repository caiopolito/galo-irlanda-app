using System.Net;
using System.Net.Http.Json;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Paging;
using GaloIrlanda.Api.Domain;
using GaloIrlanda.Api.Features.Events;
using GaloIrlanda.Api.Features.Fixtures;
using GaloIrlanda.Api.Tests.Support;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Tests.Features.Fixtures;

public sealed class EventFromFixtureTests(ApiFactory api) : IAsyncLifetime
{
    private static readonly DateTimeOffset Kickoff = new(2026, 11, 8, 0, 30, 0, TimeSpan.Zero);
    private CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await api.ResetAsync();
        await api.SeedAsync(new City { Code = "DUB", Name = "Dublin" });
        api.Clock.Advance(TimeSpan.FromMinutes(5));
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    private Task<Fixture> SeedFixtureAsync(string externalId, string opponent = "Bahia", bool home = false,
        DateTimeOffset? at = null, FixtureStatus status = FixtureStatus.Scheduled) =>
        api.SeedAsync(new Fixture
        {
            ExternalId = externalId, StartsAt = at ?? Kickoff, Opponent = opponent, IsHome = home,
            Competition = "Brasileirão", Round = "38", Status = status, SyncedAt = api.Clock.GetUtcNow(),
        });

    private static CreateEvent.Request Create(Guid? fixtureId, string title = "Qualquer coisa") => new(
        Kind: EventKind.Meetup, Title: title, StartsAt: DateTimeOffset.UnixEpoch, CityCode: "DUB", VenueId: null,
        VenueNote: "Pub parceiro", Opponent: null, Competition: null, HomeTrip: null, DescriptionMd: null,
        CoverPhotoId: null, Status: EventStatus.Scheduled, Capacity: 40, SpotsTaken: 0, Publish: false,
        FixtureId: fixtureId);

    private async Task<HttpResponseMessage> PostAsync(CreateEvent.Request request) =>
        await (await api.CreateClientAsAsync(Roles.Editor)).PostAsJsonAsync("/api/admin/events", request, Json.Options, Ct);

    private async Task<Event> CreatedEventAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<CreateEvent.Response>(Json.Options, Ct))!;
        await using var db = api.CreateDbContext();
        return await db.Events.SingleAsync(e => e.Id == created.Id, Ct);
    }

    private static UpdateEvent.Request Update(Event ev, string? title = null, DateTimeOffset? startsAt = null,
        string? opponent = null) => new(
        ev.Kind, title ?? ev.Title, startsAt ?? ev.StartsAt, ev.CityCode, ev.VenueId, ev.VenueNote,
        opponent ?? ev.Opponent, ev.Competition, ev.HomeTrip, ev.DescriptionMd, ev.CoverPhotoId, ev.Status,
        ev.Capacity, ev.SpotsTaken, ev.Version);

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData(Roles.Member, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Editor, HttpStatusCode.OK)]
    public async Task List_is_for_editors_only(string? role, HttpStatusCode expected)
    {
        var response = await (await api.CreateClientAsAsync(role)).GetAsync("/api/admin/fixtures", Ct);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task List_shows_upcoming_fixtures_with_their_event_and_can_hide_the_taken_ones()
    {
        var past = await SeedFixtureAsync("espn:1", "Santos", at: api.Clock.GetUtcNow().AddDays(-10));
        var taken = await SeedFixtureAsync("espn:2", "Bahia", at: api.Clock.GetUtcNow().AddDays(2));
        var free = await SeedFixtureAsync("espn:3", "Vasco", at: api.Clock.GetUtcNow().AddDays(9));
        var ev = await CreatedEventAsync(await PostAsync(Create(taken.Id)));
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        var upcoming = (await editor.GetFromJsonAsync<PagedResponse<ListFixtures.Item>>("/api/admin/fixtures", Json.Options, Ct))!;
        var freeOnly = (await editor.GetFromJsonAsync<PagedResponse<ListFixtures.Item>>("/api/admin/fixtures?freeOnly=true", Json.Options, Ct))!;
        var all = (await editor.GetFromJsonAsync<PagedResponse<ListFixtures.Item>>("/api/admin/fixtures?scope=all", Json.Options, Ct))!;

        Assert.Equal(["Bahia", "Vasco"], upcoming.Items.Select(i => i.Opponent));
        Assert.Equal(ev.Id, upcoming.Items[0].EventId);
        Assert.Null(upcoming.Items[1].EventId);
        Assert.Equal([free.Id], freeOnly.Items.Select(i => i.Id));
        Assert.Contains(past.Id, all.Items.Select(i => i.Id));
    }

    [Theory]
    [InlineData(false, "Bahia")]
    [InlineData(true, "Vasco")]
    public async Task Creating_from_a_fixture_copies_the_match_and_puts_atletico_first(bool home, string opponent)
    {
        var fixture = await SeedFixtureAsync("espn:1", opponent, home);

        var ev = await CreatedEventAsync(await PostAsync(Create(fixture.Id)));

        Assert.Equal($"Atlético x {opponent}", ev.Title);
        Assert.Equal(EventKind.Match, ev.Kind);
        Assert.Equal(Kickoff, ev.StartsAt);
        Assert.Equal(opponent, ev.Opponent);
        Assert.Equal("Brasileirão", ev.Competition);
        Assert.Equal(fixture.Id, ev.FixtureId);
        Assert.Contains("atletico-x", ev.Slug);
    }

    [Fact]
    public async Task Creating_from_a_postponed_fixture_starts_postponed()
    {
        var fixture = await SeedFixtureAsync("espn:1", status: FixtureStatus.Postponed);

        var ev = await CreatedEventAsync(await PostAsync(Create(fixture.Id)));

        Assert.Equal(EventStatus.Postponed, ev.Status);
    }

    [Fact]
    public async Task Creating_twice_from_the_same_fixture_or_from_a_missing_one_is_rejected()
    {
        var fixture = await SeedFixtureAsync("espn:1");
        await CreatedEventAsync(await PostAsync(Create(fixture.Id)));

        var twice = await PostAsync(Create(fixture.Id));
        var missing = await PostAsync(Create(Guid.NewGuid()));

        foreach (var response in new[] { twice, missing })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(Ct);
            Assert.Contains("fixtureId", problem!.Errors.Keys);
        }
    }

    [Fact]
    public async Task Linked_event_keeps_editable_fields_but_rejects_changes_to_the_match()
    {
        var fixture = await SeedFixtureAsync("espn:1");
        var ev = await CreatedEventAsync(await PostAsync(Create(fixture.Id)));
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        var retitled = await editor.PutAsJsonAsync($"/api/admin/events/{ev.Id}", Update(ev, title: "Galo em Dublin"), Json.Options, Ct);
        var moved = await editor.PutAsJsonAsync($"/api/admin/events/{ev.Id}", Update(ev, startsAt: Kickoff.AddHours(1)), Json.Options, Ct);
        var renamed = await editor.PutAsJsonAsync($"/api/admin/events/{ev.Id}", Update(ev, opponent: "Outro"), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, retitled.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, moved.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, renamed.StatusCode);
        await using var db = api.CreateDbContext();
        var saved = await db.Events.SingleAsync(e => e.Id == ev.Id, Ct);
        Assert.Equal("Galo em Dublin", saved.Title);
        Assert.Equal(Kickoff, saved.StartsAt);
    }

    [Fact]
    public async Task Unlinking_frees_the_match_fields_for_manual_editing_and_the_fixture_for_the_picker()
    {
        var fixture = await SeedFixtureAsync("espn:1");
        var ev = await CreatedEventAsync(await PostAsync(Create(fixture.Id)));
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        var unlinked = await editor.DeleteAsync($"/api/admin/events/{ev.Id}/fixture", Ct);
        await using var db = api.CreateDbContext();
        var current = await db.Events.AsNoTracking().SingleAsync(e => e.Id == ev.Id, Ct);
        var moved = await editor.PutAsJsonAsync($"/api/admin/events/{ev.Id}", Update(current, startsAt: Kickoff.AddHours(1)), Json.Options, Ct);
        var free = (await editor.GetFromJsonAsync<PagedResponse<ListFixtures.Item>>("/api/admin/fixtures?freeOnly=true", Json.Options, Ct))!;

        Assert.Equal(HttpStatusCode.NoContent, unlinked.StatusCode);
        Assert.Null(current.FixtureId);
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        Assert.Equal([fixture.Id], free.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task Linking_an_existing_match_takes_the_fixture_data_and_keeps_the_title()
    {
        var fixture = await SeedFixtureAsync("espn:1", "Bahia", at: Kickoff.AddDays(1));
        var ev = await api.SeedAsync(new Event
        {
            Slug = "jogo-digitado", Kind = EventKind.Match, Title = "Galo no pub", Opponent = "[Adversário]",
            StartsAt = Kickoff, CityCode = "DUB", VenueNote = "Pub parceiro",
        });
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        var response = await editor.PutAsJsonAsync($"/api/admin/events/{ev.Id}/fixture",
            new LinkEventFixture.Request(fixture.Id, ev.Version), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        await using var db = api.CreateDbContext();
        var saved = await db.Events.SingleAsync(e => e.Id == ev.Id, Ct);
        Assert.Equal((fixture.Id, "Galo no pub", "Bahia", Kickoff.AddDays(1)), (saved.FixtureId, saved.Title, saved.Opponent, saved.StartsAt));
    }

    [Fact]
    public async Task Linking_rejects_meetups_taken_fixtures_and_stale_versions()
    {
        var fixture = await SeedFixtureAsync("espn:1");
        var taken = await CreatedEventAsync(await PostAsync(Create(fixture.Id)));
        var meetup = await api.SeedAsync(new Event
        {
            Slug = "churrasco", Kind = EventKind.Meetup, Title = "Churrasco", StartsAt = Kickoff,
            CityCode = "DUB", VenueNote = "Parque",
        });
        var match = await api.SeedAsync(new Event
        {
            Slug = "outro-jogo", Kind = EventKind.Match, Title = "Outro", Opponent = "X", StartsAt = Kickoff,
            CityCode = "DUB", VenueNote = "Pub",
        });
        var free = await SeedFixtureAsync("espn:2", "Vasco");
        var editor = await api.CreateClientAsAsync(Roles.Editor);

        var asMeetup = await editor.PutAsJsonAsync($"/api/admin/events/{meetup.Id}/fixture", new LinkEventFixture.Request(free.Id, meetup.Version), Json.Options, Ct);
        var alreadyTaken = await editor.PutAsJsonAsync($"/api/admin/events/{match.Id}/fixture", new LinkEventFixture.Request(taken.FixtureId!.Value, match.Version), Json.Options, Ct);
        var stale = await editor.PutAsJsonAsync($"/api/admin/events/{match.Id}/fixture", new LinkEventFixture.Request(free.Id, match.Version + 1000), Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, asMeetup.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, alreadyTaken.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData(Roles.Member, HttpStatusCode.Forbidden)]
    public async Task Link_and_unlink_are_for_editors_only(string? role, HttpStatusCode expected)
    {
        var client = await api.CreateClientAsAsync(role);
        var link = await client.PutAsJsonAsync($"/api/admin/events/{Guid.NewGuid()}/fixture", new LinkEventFixture.Request(Guid.NewGuid(), 0), Json.Options, Ct);
        var unlink = await client.DeleteAsync($"/api/admin/events/{Guid.NewGuid()}/fixture", Ct);

        Assert.Equal(expected, link.StatusCode);
        Assert.Equal(expected, unlink.StatusCode);
    }
}
