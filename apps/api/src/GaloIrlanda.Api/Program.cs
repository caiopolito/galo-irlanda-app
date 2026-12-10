using System.Text.Json;
using System.Text.Json.Serialization;
using FluentValidation;
using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Common.Http;
using GaloIrlanda.Api.Common.Localization;
using GaloIrlanda.Api.Common.Observability;
using GaloIrlanda.Api.Common.OpenApi;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Features.Account;
using GaloIrlanda.Api.Features.Auth;
using GaloIrlanda.Api.Features.Benefits;
using GaloIrlanda.Api.Features.Cities;
using GaloIrlanda.Api.Features.Documents;
using GaloIrlanda.Api.Features.Events;
using GaloIrlanda.Api.Features.Fixtures;
using GaloIrlanda.Api.Features.AppConfig;
using GaloIrlanda.Api.Features.Health;
using GaloIrlanda.Api.Features.History;
using GaloIrlanda.Api.Features.Kits;
using GaloIrlanda.Api.Features.Landing;
using GaloIrlanda.Api.Features.MemberArea;
using GaloIrlanda.Api.Features.Members;
using GaloIrlanda.Api.Features.Membership;
using GaloIrlanda.Api.Features.Milestones;
using GaloIrlanda.Api.Features.Photos;
using GaloIrlanda.Api.Features.Polls;
using GaloIrlanda.Api.Features.Posts;
using GaloIrlanda.Api.Features.Publishing;
using GaloIrlanda.Api.Features.Seed;
using GaloIrlanda.Api.Features.Settings;
using GaloIrlanda.Api.Features.Shop;
using GaloIrlanda.Api.Features.Users;
using GaloIrlanda.Api.Features.Venues;
using GaloIrlanda.Api.Integrations.Email;
using GaloIrlanda.Api.Integrations.AppleWallet;
using GaloIrlanda.Api.Integrations.GoogleWallet;
using GaloIrlanda.Api.Integrations.Storage;
using GaloIrlanda.Api.Integrations.Stripe;
using GaloIrlanda.Api.Integrations.Turnstile;
using GaloIrlanda.Api.Integrations.AppStore;
using GaloIrlanda.Api.Integrations.AwsLocation;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;

builder.AddErrorTracking();

services.AddProblemDetails();
services.AddExceptionHandler<BadRequestExceptionHandler>();
services.AddExceptionHandler<DbExceptionHandler>();
services.AddGaloOpenApi();
services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
    // Números só como números: o client TypeScript gerado fica com "number", não "number | string".
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
services.AddSingleton(TimeProvider.System);
services.AddValidatorsFromAssemblyContaining<Program>(includeInternalTypes: true);
services.AddGaloData(builder.Configuration);
services.AddGaloAuth(builder.Environment);
services.AddAuthFeature(builder.Configuration);
services.AddExternalSignIn(builder.Configuration, builder.Environment);
services.AddEmail(builder.Configuration, builder.Environment);
services.AddGaloCors(builder.Configuration);
services.AddPublishing();
services.AddStorage(builder.Configuration);
services.AddPhotos();
services.AddStripe(builder.Configuration);
services.AddTurnstile(builder.Configuration);
services.AddAwsLocation(builder.Configuration);
services.AddGoogleWallet(builder.Configuration);
services.AddAppleWallet(builder.Configuration);
services.AddAppStore(builder.Configuration);
services.AddMembership();
services.AddMemberArea();
services.AddAccount();
services.AddShop();

var app = builder.Build();

// dotnet run -- seed-layout [pasta-das-fotos]: cadastra o conteúdo do layout e sai.
if (args is [SeedLayoutContent.Command, ..])
{
    var photosPath = args.Length > 1 ? args[1] : Path.Combine(app.Environment.ContentRootPath, "../../../web/src/assets/photos");
    Console.WriteLine(await SeedLayoutContent.RunAsync(app.Services, Path.GetFullPath(photosPath)));
    return;
}

// Antes de tudo, para até o tratamento de erro responder no idioma pedido.
app.UseGaloLanguages();
app.UseExceptionHandler();
app.UseLocalMedia();
app.UseStatusCodePages();
app.UseCors(CorsSetup.PolicyName);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

GetHealth.Map(app);
GetReadiness.Map(app);

var groups = app.MapEndpointGroups();
groups.MapAuthEndpoints();
StartExternalSignIn.Map(app);
groups.MapEventsEndpoints();
groups.MapPostsEndpoints();
groups.MapPhotosEndpoints();
groups.MapCitiesEndpoints();
groups.MapVenuesEndpoints();
groups.MapMilestonesEndpoints();
groups.MapSettingsEndpoints();
groups.MapUsersEndpoints();
groups.MapHistoryEndpoints();
groups.MapPublishingEndpoints();
groups.MapFixturesEndpoints();
groups.MapLandingEndpoints();
groups.MapAppConfigEndpoints();
groups.MapMembershipEndpoints(app);
groups.MapMemberAreaEndpoints(app);
groups.MapPollsEndpoints();
groups.MapBenefitsEndpoints();
groups.MapDocumentsEndpoints();
groups.MapMembersEndpoints();
groups.MapKitsEndpoints();
groups.MapShopEndpoints();
groups.MapAccountEndpoints();

await BootstrapAdmin.EnsureAsync(app.Services);

app.Run();
