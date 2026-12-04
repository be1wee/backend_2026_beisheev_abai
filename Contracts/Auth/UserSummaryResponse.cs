using Library.Api.Domain;

namespace Library.Api.Contracts.Auth;

public record UserSummaryResponse(int Id, string Email, string Name, UserRole Role)
{
    public static UserSummaryResponse From(User user) =>
        new(user.Id, user.Email, user.Name, user.Role);
}
