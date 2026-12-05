using System.ComponentModel.DataAnnotations;

namespace Library.Api.DTOs.Auth;

public record RegisterRequest(
    [param: Required, EmailAddress, MaxLength(300)] string Email,
    [param: Required, MinLength(8), MaxLength(128)] string Password,
    [param: Required, MaxLength(300)] string Name);
