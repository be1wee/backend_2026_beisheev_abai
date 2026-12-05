namespace Library.Api.DTOs.Auth;

public record LoginResponse(string Token, UserSummaryResponse User);
