using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quotovi.Api.Contracts;
using Quotovi.Api.Domain;

namespace Quotovi.Api.Controllers;

[ApiController]
[Route("api/v1/categories")]
public sealed class CategoriesController : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    public IReadOnlyList<CategoryResponse> List() =>
        CategoryCatalog.All.Select(CategoryResponse.From).ToList();
}
