using Quotovi.Api.Domain;

namespace Quotovi.Api.Contracts;

public sealed record CategoryResponse(string Slug, string Name)
{
    public static CategoryResponse From(CategoryInfo category) => new(category.Slug, category.Name);
}
