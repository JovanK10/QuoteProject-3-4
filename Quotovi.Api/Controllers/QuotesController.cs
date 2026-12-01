using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Quotovi.Api.Auth;
using Quotovi.Api.Contracts;
using Quotovi.Api.Domain;
using Quotovi.Api.Persistence;

namespace Quotovi.Api.Controllers;

[ApiController]
[Route("api/v1/quotes")]
public sealed class QuotesController(IQuoteRepository quotes) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType<PagedResponse<QuoteResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<QuoteResponse>>> List(
        [FromQuery] QuoteListQuery query,
        CancellationToken ct)
    {
        QuoteCategory? category = string.IsNullOrEmpty(query.Category)
            ? null
            : CategoryCatalog.FromSlug(query.Category);

        var (items, totalCount) = await quotes.ListAsync(category, query.Page, query.PageSize, ct);

        return new PagedResponse<QuoteResponse>(
            items.Select(QuoteResponse.From).ToList(),
            query.Page,
            query.PageSize,
            totalCount);
    }

    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    [ProducesResponseType<QuoteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuoteResponse>> GetById(Guid id, CancellationToken ct)
    {
        var quote = await quotes.GetByIdAsync(id, ct);
        if (quote is null)
        {
            return NotFound();
        }

        return QuoteResponse.From(quote);
    }

    [HttpPost]
    [ProducesResponseType<QuoteResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<QuoteResponse>> Create(QuoteRequest request, CancellationToken ct)
    {
        var quote = Quote.Create(
            request.Text,
            request.Author,
            CategoryCatalog.FromSlug(request.Category),
            User.GetUserId(),
            DateTimeOffset.UtcNow);

        await quotes.AddAsync(quote, ct);

        return CreatedAtAction(nameof(GetById), new { id = quote.Id }, QuoteResponse.From(quote));
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType<QuoteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuoteResponse>> Update(Guid id, QuoteRequest request, CancellationToken ct)
    {
        var quote = await quotes.GetByIdAsync(id, ct);
        if (quote is null)
        {
            return NotFound();
        }

        if (!quote.CanBeChangedBy(User.GetUserId(), User.IsAdmin()))
        {
            return Forbid();
        }

        var edited = quote.WithEdit(
            request.Text,
            request.Author,
            CategoryCatalog.FromSlug(request.Category),
            DateTimeOffset.UtcNow);

        if (!await quotes.UpdateAsync(edited, ct))
        {
            return NotFound();
        }

        return QuoteResponse.From(edited);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var quote = await quotes.GetByIdAsync(id, ct);
        if (quote is null)
        {
            return NotFound();
        }

        if (!quote.CanBeChangedBy(User.GetUserId(), User.IsAdmin()))
        {
            return Forbid();
        }

        if (!await quotes.DeleteAsync(id, ct))
        {
            return NotFound();
        }

        return NoContent();
    }
}
