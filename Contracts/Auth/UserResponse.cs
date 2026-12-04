using Library.Api.Domain;

namespace Library.Api.Contracts.Auth;

public record UserResponse(
    int Id,
    string Email,
    string Name,
    UserRole Role,
    bool IsActive,
    DateTimeOffset CreatedAt)
{
    public static UserResponse From(User user) =>
        new(user.Id, user.Email, user.Name, user.Role, user.IsActive, user.CreatedAt);
}
