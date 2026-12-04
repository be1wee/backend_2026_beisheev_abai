using System.ComponentModel.DataAnnotations;

namespace Library.Api.Contracts.Auth;

public record RegisterRequest(
    [param: Required, EmailAddress, MaxLength(256)] string Email,
    [param: Required, MinLength(8), MaxLength(128)] string Password,
    [param: Required, MaxLength(200)] string Name);
