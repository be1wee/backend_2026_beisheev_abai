using System.ComponentModel.DataAnnotations;

namespace Library.Api.Contracts.Auth;

public record LoginRequest(
    [param: Required] string Email,
    [param: Required] string Password);
