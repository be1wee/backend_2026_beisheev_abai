namespace Library.Api.Contracts.Auth;

public record LoginResponse(string Token, UserSummaryResponse User);
