using Quotovi.Api.Domain;

namespace Quotovi.Api.Contracts;

public sealed record UserResponse(Guid Id, string Email, string Role)
{
    public static UserResponse From(AppUser user) => new(user.Id, user.Email, user.Role.ToString());
}
