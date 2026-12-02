using GaloIrlanda.Api.Common.Auth;
using GaloIrlanda.Api.Data;
using GaloIrlanda.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace GaloIrlanda.Api.Features.Auth;

/// <summary>
/// Cria o primeiro admin a partir de <c>ADMIN_BOOTSTRAP_EMAIL</c> (segredo do Fly) quando ainda não há
/// nenhum. Depois disso, novos usuários entram por convite no admin. Nenhum e-mail fica no repositório.
/// </summary>
public static class BootstrapAdmin
{
    public static async Task EnsureAsync(IServiceProvider services, CancellationToken ct = default)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var log = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(BootstrapAdmin));
        // O appsettings.json traz Admin:BootstrapEmail = "": vazio não é null, então `??` não serve aqui.
        var email = new[] { configuration["Admin:BootstrapEmail"], configuration["ADMIN_BOOTSTRAP_EMAIL"] }
            .FirstOrDefault(e => !string.IsNullOrWhiteSpace(e))?.Trim();

        // Sem e-mail, só a produção confere o banco para avisar (nos testes a API sobe antes das migrations).
        if (email is null && !services.GetRequiredService<IHostEnvironment>().IsProduction()) return;

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (await db.UserRoles.AnyAsync(r => r.Role == Roles.Admin, ct)) return;

        if (email is null)
        {
            log.LogWarning("Nenhum admin cadastrado e ADMIN_BOOTSTRAP_EMAIL vazio: ninguém consegue entrar no /admin.");
            return;
        }

        var user = await db.Users.Include(u => u.Roles).FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
        {
            user = new User { Email = email, DisplayName = "Admin" };
            db.Users.Add(user);
        }

        user.Roles.Add(new UserRole
        {
            UserId = user.Id,
            Role = Roles.Admin,
            GrantedAt = services.GetRequiredService<TimeProvider>().GetUtcNow(),
        });
        await db.SaveChangesAsync(ct);

        log.LogInformation("Primeiro admin criado a partir de ADMIN_BOOTSTRAP_EMAIL.");
    }
}
