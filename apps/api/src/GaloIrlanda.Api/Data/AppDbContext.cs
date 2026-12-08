using GaloIrlanda.Api.Domain;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<ExternalLogin> ExternalLogins => Set<ExternalLogin>();
    public DbSet<AppleToken> AppleTokens => Set<AppleToken>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductBatch> ProductBatches => Set<ProductBatch>();
    public DbSet<ShippingRate> ShippingRates => Set<ShippingRate>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<LoginToken> LoginTokens => Set<LoginToken>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Photo> Photos => Set<Photo>();
    public DbSet<City> Cities => Set<City>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Fixture> Fixtures => Set<Fixture>();
    public DbSet<PostCategory> PostCategories => Set<PostCategory>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Milestone> Milestones => Set<Milestone>();
    public DbSet<SiteSettings> SiteSettings => Set<SiteSettings>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<SiteRebuildRequest> SiteRebuildRequests => Set<SiteRebuildRequest>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<AppleWalletRegistration> AppleWalletRegistrations => Set<AppleWalletRegistration>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<KitOrder> KitOrders => Set<KitOrder>();
    public DbSet<NewsletterSubscriber> NewsletterSubscribers => Set<NewsletterSubscriber>();
    public DbSet<SignupRequest> SignupRequests => Set<SignupRequest>();
    public DbSet<StripeEvent> StripeEvents => Set<StripeEvent>();
    public DbSet<EventRsvp> EventRsvps => Set<EventRsvp>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<Poll> Polls => Set<Poll>();
    public DbSet<PollOption> PollOptions => Set<PollOption>();
    public DbSet<PollParticipation> PollParticipations => Set<PollParticipation>();
    public DbSet<PollBallot> PollBallots => Set<PollBallot>();
    public DbSet<Benefit> Benefits => Set<Benefit>();
    public DbSet<PhotoTag> PhotoTags => Set<PhotoTag>();

    /// <summary>Chaves do cookie de sessão: sem persistir, cada restart no Fly desloga todo mundo.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("citext");
        modelBuilder.HasSequence<int>(MemberConfiguration.NumberSequence);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
