using Library.Api.Domain;

namespace Library.Api.Auth;

public static class Roles
{
    public const string Reader = "READER";
    public const string Librarian = "LIBRARIAN";

    public static string From(UserRole role) => role switch
    {
        UserRole.Reader => Reader,
        UserRole.Librarian => Librarian,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
    };
}
