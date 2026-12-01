namespace Quotovi.Api.Domain;

// Zove se AppUser, a ne User, jer ControllerBase vec ima svojstvo User.
public sealed class AppUser
{
    public const int MaxEmailLength = 254;

    // Tacno jedan @, tacka u domenu, bez razmaka, kontrolnih i nevidljivih znakova.
    public const string EmailPattern = @"^[^\s@\p{Cc}\p{Cf}]+@[^\s@\p{Cc}\p{Cf}]+\.[^\s@\p{Cc}\p{Cf}]+$";
    public const string EmailErrorMessage = "Email must be a valid address.";

    private AppUser(Guid id, string email, UserRole role, DateTimeOffset createdAt)
    {
        var normalized = NormalizeEmail(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(normalized, nameof(email));
        if (normalized.Length > MaxEmailLength)
        {
            throw new ArgumentException($"Email cannot exceed {MaxEmailLength} characters.", nameof(email));
        }

        Id = id;
        Email = normalized;
        Role = role;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }
    public string Email { get; }
    public string PasswordHash { get; private set; } = "";
    public UserRole Role { get; }
    public DateTimeOffset CreatedAt { get; }

    public static AppUser CreateRegular(string email, DateTimeOffset now) =>
        new(Guid.CreateVersion7(), email, UserRole.User, now);

    public static AppUser CreateAdmin(string email, DateTimeOffset now) =>
        new(Guid.CreateVersion7(), email, UserRole.Admin, now);

    // Za repozitorijume: vraca korisnika iz sacuvanih vrednosti.
    public static AppUser Restore(Guid id, string email, string passwordHash, UserRole role, DateTimeOffset createdAt)
    {
        var user = new AppUser(id, email, role, createdAt);
        user.SetPasswordHash(passwordHash);
        return user;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public void SetPasswordHash(string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(passwordHash);
        PasswordHash = passwordHash;
    }
}
