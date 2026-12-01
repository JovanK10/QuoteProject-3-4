using System.ComponentModel.DataAnnotations;
using Quotovi.Api.Domain;

namespace Quotovi.Api.Contracts;

public sealed class RegisterRequest
{
    [Required]
    [RegularExpression(AppUser.EmailPattern, ErrorMessage = AppUser.EmailErrorMessage)]
    [StringLength(AppUser.MaxEmailLength)]
    public string Email { get; init; } = "";

    [Required]
    [StringLength(128, MinimumLength = 8)]
    public string Password { get; init; } = "";
}
