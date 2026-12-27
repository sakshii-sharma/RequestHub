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

    // ---------- tests ----------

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

    // ---------- helpers ----------

    private AppDbContext NewContext() => new AppDbContext(_options);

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

    // Act: call the service with its own fresh context
    private async Task<LoginResult> LoginAsync(string password, string email = Email)
    {
        await using var db = NewContext();
        var service = new AuthService(db, new FakePasswordHasher(), new FakeTokenService());

        return await service.LoginAsync(
            new LoginRequest { Email = email, Password = password },
            CancellationToken.None);
    }

    // Assert helper: read what was really saved, using yet another fresh context
    private async Task<User> GetUserAsync()
    {
        await using var db = NewContext();
        return await db.Users.SingleAsync();
    }

    // Fast fake: real BCrypt at work factor 12 is deliberately slow
    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string inputPassword) => "hashed:" + inputPassword;
        public bool Verify(string inputPassword, string hashedPassword) => hashedPassword == "hashed:" + inputPassword;
    }

    // tests login rules, not JWT creation, so a fixed string is enough
    private sealed class FakeTokenService : ITokenService
    {
        public string CreateAccessToken(User user, IReadOnlyCollection<string> roles) => "fake-token";
        public RefreshTokenData CreateRefreshToken(DateTime now) => new("fake-refresh", "hash:fake-refresh", now.AddDays(7));

        public string HashToken(string token) => "hash:" + token;
    }
}