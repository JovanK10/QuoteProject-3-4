namespace Quotovi.Api.Domain;

// Nepromenljiva klasa: izmena pravi novu instancu, pa se u skladistu nista ne menja
// dok se ne pozove repozitorijum. Tako in-memory skladiste ne krije greske tipa "zaboravljen save".
public sealed class Quote
{
    public const int MaxTextLength = 500;
    public const int MaxAuthorLength = 100;

    // Bar jedan vidljiv znak i nijedan NUL. Cs (surogati) nije iskljucen, da bi emoji prosao.
    public const string VisibleTextPattern = @"^[^\0]*[^\s\p{Cc}\p{Cf}][^\0]*$";
    public const string VisibleTextErrorMessage = "The value must contain visible text and no NUL characters.";

    private Quote(
        Guid id,
        string text,
        string author,
        QuoteCategory category,
        Guid createdByUserId,
        DateTimeOffset createdAt,
        DateTimeOffset? updatedAt)
    {
        Id = id;
        Text = Clean(text, MaxTextLength, nameof(text));
        Author = Clean(author, MaxAuthorLength, nameof(author));
        Category = Enum.IsDefined(category)
            ? category
            : throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown category.");
        CreatedByUserId = createdByUserId;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public Guid Id { get; }
    public string Text { get; }
    public string Author { get; }
    public QuoteCategory Category { get; }
    public Guid CreatedByUserId { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? UpdatedAt { get; }

    public static Quote Create(
        string text,
        string author,
        QuoteCategory category,
        Guid createdByUserId,
        DateTimeOffset now) =>
        new(Guid.CreateVersion7(), text, author, category, createdByUserId, now, null);

    // Za repozitorijume: vraca quote iz sacuvanih vrednosti, uz ista pravila kao Create.
    public static Quote Restore(
        Guid id,
        string text,
        string author,
        QuoteCategory category,
        Guid createdByUserId,
        DateTimeOffset createdAt,
        DateTimeOffset? updatedAt) =>
        new(id, text, author, category, createdByUserId, createdAt, updatedAt);

    public Quote WithEdit(string text, string author, QuoteCategory category, DateTimeOffset now) =>
        new(Id, text, author, category, CreatedByUserId, CreatedAt, now);

    public bool CanBeChangedBy(Guid userId, bool isAdmin) => isAdmin || CreatedByUserId == userId;

    private static string Clean(string value, int maxLength, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength
            ? trimmed
            : throw new ArgumentException($"Value cannot exceed {maxLength} characters.", paramName);
    }
}
