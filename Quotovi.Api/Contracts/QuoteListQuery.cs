using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Quotovi.Api.Domain;

namespace Quotovi.Api.Contracts;

// Name je tu da bi kljucevi u validacionim greskama bili camelCase i za query parametre.
public sealed class QuoteListQuery
{
    [FromQuery(Name = "category")]
    [RegularExpression(CategoryCatalog.SlugPattern, ErrorMessage = CategoryCatalog.SlugErrorMessage)]
    public string? Category { get; set; }

    [FromQuery(Name = "page")]
    [Range(1, 100000)]
    public int Page { get; set; } = 1;

    [FromQuery(Name = "pageSize")]
    [Range(1, 100)]
    public int PageSize { get; set; } = 20;
}
