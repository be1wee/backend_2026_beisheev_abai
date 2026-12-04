using Library.Api.Contracts.Auth;
using Library.Api.Data;
using Library.Api.Domain;
using Library.Api.Errors;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Library.Api.Services;

public class AuthService(
    LibraryDbContext db,
    IPasswordHasher<User> passwordHasher,
    JwtTokenService tokenService,
    TimeProvider timeProvider)
{
    private const string EmailTakenMessage = "Email is already registered";
    private const string InvalidCredentialsMessage = "Invalid email or password";

    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var name = request.Name.Trim();

        if (await db.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            throw new AppException(409, EmailTakenMessage);
        }

        var user = new User
        {
            Email = email,
            Name = name,
            PasswordHash = string.Empty,
            Role = UserRole.Reader,
            IsActive = true,
            CreatedAt = timeProvider.GetUtcNow(),
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        db.Users.Add(user);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
        })
        {
            throw new AppException(409, EmailTakenMessage);
        }

        return UserResponse.From(user);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, cancellationToken);

        if (user is null || !user.IsActive)
        {
            throw new AppException(401, InvalidCredentialsMessage);
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            throw new AppException(401, InvalidCredentialsMessage);
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            await db.SaveChangesAsync(cancellationToken);
        }

        return new LoginResponse(tokenService.CreateToken(user), UserSummaryResponse.From(user));
    }
}
