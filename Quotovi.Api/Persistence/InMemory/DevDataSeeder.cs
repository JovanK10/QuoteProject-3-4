using Microsoft.AspNetCore.Identity;
using Quotovi.Api.Domain;

namespace Quotovi.Api.Persistence.InMemory;

// Samo za Development. Pravi admin nalog i ocigledno probne quotove, a pravi sadrzaj nije posao backenda.
public static class DevDataSeeder
{
    private const int PlaceholderQuotesPerCategory = 2;

    public static async Task SeedAsync(WebApplication app)
    {
        var email = app.Configuration["Seed:AdminEmail"];
        var password = app.Configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            app.Logger.LogWarning("Seed:AdminEmail or Seed:AdminPassword is missing, so dev data was not seeded.");
            return;
        }

        // Scope je tu da seeder radi i kada baza registruje scoped repozitorijume.
        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var users = services.GetRequiredService<IUserRepository>();
        var quotes = services.GetRequiredService<IQuoteRepository>();
        var passwordHasher = services.GetRequiredService<IPasswordHasher<AppUser>>();

        var now = DateTimeOffset.UtcNow;
        var admin = AppUser.CreateAdmin(email, now);
        admin.SetPasswordHash(passwordHasher.HashPassword(admin, password));
        if (!await users.TryAddAsync(admin, CancellationToken.None))
        {
            return;
        }

        foreach (var category in CategoryCatalog.All)
        {
            for (var number = 1; number <= PlaceholderQuotesPerCategory; number++)
            {
                var quote = Quote.Create(
                    $"Primer citata ({category.Slug}) {number}",
                    "Probni autor",
                    category.Category,
                    admin.Id,
                    now);
                await quotes.AddAsync(quote, CancellationToken.None);
            }
        }
    }
}
