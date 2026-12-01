using System.ComponentModel.DataAnnotations;
using Quotovi.Api.Domain;

namespace Quotovi.Api.Contracts;

// Namerno bez minimalne duzine lozinke: kratka pogresna lozinka je 401, a ne 400.
public sealed class LoginRequest
{
    [Required]
    [StringLength(AppUser.MaxEmailLength)]
    public string Email { get; init; } = "";

    [Required]
    [StringLength(128)]
    public string Password { get; init; } = "";
}
