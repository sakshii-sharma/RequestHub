using Microsoft.EntityFrameworkCore;
using RequestHub.Application.Auth;
using RequestHub.Domain.Entities;
using RequestHub.Domain.Enums;
using RequestHub.Infrastructure.Auth;
using RequestHub.Infrastructure.Persistence;


namespace RequestHub.UnitTests.Auth;

public class AuthServiceTests
{
    private const string Email = "admin@requesthub.local";
    private const string Password = "Correct#123";

    // xUnit creates a new instance of this class for every test,
    // so every test gets its own empty in-memory database.
    private readonly DbContextOptions<AppDbContext> _options =
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

    // ---------- login tests ----------

    [Fact]
    public async Task Login_UnknownEmail_ReturnsInvalidCredentials()
    {
        var result = await LoginAsync(Password, "nobody@requesthub.local");

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
    }

    [Fact]
    public async Task Login_DisabledUser_ReturnsInvalidCredentials()
    {
        await SeedUserAsync(isActive: false);

        var result = await LoginAsync(Password);

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
    }

    [Fact]
    public async Task Login_WrongPassword_IncrementsFailedLoginCount()
    {
        await SeedUserAsync(failedLoginCount: 0);

        var result = await LoginAsync("wrong-password");

        var user = await GetUserAsync();
        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Equal(1, user.FailedLoginCount);
        Assert.Null(user.LockoutEnd);
    }

    [Fact]
    public async Task Login_FifthWrongPassword_LocksAccountForFifteenMinutes()
    {
        await SeedUserAsync(failedLoginCount: 4);

        var result = await LoginAsync("wrong-password");

        var user = await GetUserAsync();
        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Equal(0, user.FailedLoginCount);
        Assert.NotNull(user.LockoutEnd);
        Assert.InRange(user.LockoutEnd.Value, DateTime.UtcNow.AddMinutes(14), DateTime.UtcNow.AddMinutes(16));
    }

    [Fact]
    public async Task Login_LockedAccountWithCorrectPassword_ReturnsAccountLocked()
    {
        var lockoutEnd = DateTime.UtcNow.AddMinutes(10);
        await SeedUserAsync(lockoutEnd: lockoutEnd);

        var result = await LoginAsync(Password);

        Assert.Equal(LoginStatus.AccountLocked, result.Status);
        Assert.Equal(lockoutEnd, result.LockoutEnd);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task Login_LockedAccountWithWrongPassword_DoesNotIncrementCount()
    {
        await SeedUserAsync(failedLoginCount: 0, lockoutEnd: DateTime.UtcNow.AddMinutes(10));

        await LoginAsync("wrong-password");

        var user = await GetUserAsync();
        Assert.Equal(0, user.FailedLoginCount);
    }

    [Fact]
    public async Task Login_WrongPassword_DoesNotReturnToken()
    {
        await SeedUserAsync();

        var result = await LoginAsync("wrong-password");

        Assert.Equal(LoginStatus.InvalidCredentials, result.Status);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task Login_ExpiredLockWithCorrectPassword_Succeeds()
    {
        await SeedUserAsync(lockoutEnd: DateTime.UtcNow.AddMinutes(-1));

        var result = await LoginAsync(Password);

        Assert.Equal(LoginStatus.Success, result.Status);
    }

    [Fact]
    public async Task Login_CorrectPassword_ResetsFailureStateAndReturnsUserDetails()
    {
        await SeedUserAsync(failedLoginCount: 3, lockoutEnd: DateTime.UtcNow.AddMinutes(-1));

        var result = await LoginAsync(Password);

        var user = await GetUserAsync();
        Assert.Equal(LoginStatus.Success, result.Status);
        Assert.NotNull(result.Response);
        Assert.Equal(Email, result.Response.Email);
        Assert.Contains("Admin", result.Response.Roles);
        Assert.Equal("fake-token", result.Response.AccessToken);
        Assert.Equal(0, user.FailedLoginCount);
        Assert.Null(user.LockoutEnd);
    }

    [Fact]
    public async Task Login_EmailWithSpacesAndUpperCase_IsNormalisedAndSucceeds()
    {
        await SeedUserAsync();

        var result = await LoginAsync(Password, "  ADMIN@RequestHub.local ");

        Assert.Equal(LoginStatus.Success, result.Status);
    }

    // ---------- refresh token and logout tests ----------

    [Fact]
    public async Task Login_Success_StoresOnlyTheHashOfTheRefreshToken()
    {
        await SeedUserAsync();

        var login = await LoginSuccessAsync();

        var stored = Assert.Single(await GetRefreshTokensAsync());
        Assert.Equal("hash:" + login.RefreshToken, stored.TokenHash);
        Assert.NotEqual(login.RefreshToken, stored.TokenHash);
        Assert.Null(stored.RevokedAt);
        Assert.InRange(stored.ExpiresAt, DateTime.UtcNow.AddDays(6), DateTime.UtcNow.AddDays(8));
    }

    [Fact]
    public async Task Refresh_ValidToken_IssuesNewTokenAndRetiresTheOldOne()
    {
        await SeedUserAsync();
        var login = await LoginSuccessAsync();

        var refreshed = await RefreshAsync(login.RefreshToken);

        Assert.NotNull(refreshed);
        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);

        var tokens = await GetRefreshTokensAsync();
        Assert.Equal(2, tokens.Count);
        var old = tokens.Single(t => t.TokenHash == "hash:" + login.RefreshToken);
        var current = tokens.Single(t => t.TokenHash == "hash:" + refreshed.RefreshToken);
        Assert.NotNull(old.RevokedAt);
        Assert.Equal(current.TokenHash, old.ReplacedByTokenHash);
        Assert.Null(current.RevokedAt);
    }

    [Fact]
    public async Task Refresh_UnknownToken_ReturnsNull()
    {
        await SeedUserAsync();

        var result = await RefreshAsync("does-not-exist");

        Assert.Null(result);
    }

    [Fact]
    public async Task Refresh_ExpiredToken_ReturnsNull()
    {
        await SeedUserAsync();
        await SeedRefreshTokenAsync("expired-token", DateTime.UtcNow.AddMinutes(-1));

        var result = await RefreshAsync("expired-token");

        Assert.Null(result);
    }

    [Fact]
    public async Task Refresh_DisabledUser_ReturnsNull()
    {
        await SeedUserAsync();
        var login = await LoginSuccessAsync();

        await using (var db = NewContext())
        {
            var user = await db.Users.SingleAsync();
            user.IsActive = false;
            await db.SaveChangesAsync();
        }

        var result = await RefreshAsync(login.RefreshToken);

        Assert.Null(result);
    }

    [Fact]
    public async Task Refresh_RotatedTokenUsedAgain_RevokesEveryActiveToken()
    {
        await SeedUserAsync();
        var login = await LoginSuccessAsync();
        var refreshed = await RefreshAsync(login.RefreshToken);          // the old token is now retired
        Assert.NotNull(refreshed);

        var replay = await RefreshAsync(login.RefreshToken);             // someone replays the old one

        Assert.Null(replay);
        Assert.All(await GetRefreshTokensAsync(), t => Assert.NotNull(t.RevokedAt));
        Assert.Null(await RefreshAsync(refreshed.RefreshToken));         // the newest token is dead too
    }

    [Fact]
    public async Task Logout_ActiveToken_RevokesIt()
    {
        await SeedUserAsync();
        var login = await LoginSuccessAsync();

        await LogoutAsync(login.RefreshToken);

        var stored = Assert.Single(await GetRefreshTokensAsync());
        Assert.NotNull(stored.RevokedAt);
        Assert.Null(stored.ReplacedByTokenHash);
        Assert.Null(await RefreshAsync(login.RefreshToken));
    }

    [Fact]
    public async Task Refresh_AfterLogout_ReturnsNullButKeepsOtherSessionsAlive()
    {
        await SeedUserAsync();
        var laptop = await LoginSuccessAsync();
        var phone = await LoginSuccessAsync();                           // a second login: its own chain

        await LogoutAsync(laptop.RefreshToken);
        var attempt = await RefreshAsync(laptop.RefreshToken);

        Assert.Null(attempt);
        var phoneToken = (await GetRefreshTokensAsync()).Single(t => t.TokenHash == "hash:" + phone.RefreshToken);
        Assert.Null(phoneToken.RevokedAt);                               // logout is not theft, so no family revoke
    }

    [Fact]
    public async Task Logout_UnknownToken_DoesNotThrow()
    {
        await SeedUserAsync();

        var error = await Record.ExceptionAsync(() => LogoutAsync("does-not-exist"));

        Assert.Null(error);
    }

    // ---------- helpers ----------

    private AppDbContext NewContext() => new AppDbContext(_options);

    // the one place that builds the service under test
    private static AuthService CreateService(AppDbContext db) =>
        new(db, new FakePasswordHasher(), new FakeTokenService());

    // Arrange: put one user in the database
    private async Task SeedUserAsync(int failedLoginCount = 0, DateTime? lockoutEnd = null, bool isActive = true)
    {
        await using var db = NewContext();

        db.Users.Add(new User
        {
            FullName = "Test User",
            Email = Email,
            PasswordHash = new FakePasswordHasher().Hash(Password),
            IsActive = isActive,
            FailedLoginCount = failedLoginCount,
            LockoutEnd = lockoutEnd,
            DepartmentId = 1,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Roles = new List<Role> { new Role { Id = 1, Name = AppRole.Admin } }
        });

        await db.SaveChangesAsync();
    }

    //  put a refresh token for the seeded user straight into the database
    private async Task SeedRefreshTokenAsync(string token, DateTime expiresAt)
    {
        await using var db = NewContext();
        var user = await db.Users.SingleAsync();

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = "hash:" + token,
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            ExpiresAt = expiresAt
        });

        await db.SaveChangesAsync();
    }

    // Act: call the service with its own fresh context
    // CHANGED: uses CreateService
    private async Task<LoginResult> LoginAsync(string password, string email = Email)
    {
        await using var db = NewContext();

        return await CreateService(db).LoginAsync(
            new LoginRequest { Email = email, Password = password },
            CancellationToken.None);
    }

    //  log in with the right password and return the response (tokens included)
    private async Task<LoginResponse> LoginSuccessAsync()
    {
        var result = await LoginAsync(Password);
        Assert.Equal(LoginStatus.Success, result.Status);
        return result.Response!;
    }

 
    private async Task<LoginResponse?> RefreshAsync(string refreshToken)
    {
        await using var db = NewContext();
        return await CreateService(db).RefreshAsync(refreshToken, CancellationToken.None);
    }


    private async Task LogoutAsync(string refreshToken)
    {
        await using var db = NewContext();
        await CreateService(db).LogoutAsync(refreshToken, CancellationToken.None);
    }

    // Assert helper: read what was really saved, using yet another fresh context
    private async Task<User> GetUserAsync()
    {
        await using var db = NewContext();
        return await db.Users.SingleAsync();
    }

    //  read the saved refresh tokens
    private async Task<List<RefreshToken>> GetRefreshTokensAsync()
    {
        await using var db = NewContext();
        return await db.RefreshTokens.OrderBy(t => t.Id).ToListAsync();
    }

    // Fast fake: real BCrypt at work factor 12 is deliberately slow
    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string inputPassword) => "hashed:" + inputPassword;
        public bool Verify(string inputPassword, string hashedPassword) => hashedPassword == "hashed:" + inputPassword;
    }

    // tests login and refresh rules, not JWT creation:
    // a fixed access token, and a UNIQUE refresh token every time so rotation can be seen
    private sealed class FakeTokenService : ITokenService
    {
        public string CreateAccessToken(User user, IReadOnlyCollection<string> roles) => "fake-token";

        // CHANGED: was a constant before
        public RefreshTokenData CreateRefreshToken(DateTime now)
        {
            var token = "fake-refresh-" + Guid.NewGuid();
            return new RefreshTokenData(token, HashToken(token), now.AddDays(7));
        }

        public string HashToken(string token) => "hash:" + token;
    }
}