using System.ComponentModel.DataAnnotations;

namespace Library.Api.DTOs.Auth;

public record LoginRequest(
    [param: Required] string Email,
    [param: Required] string Password);
