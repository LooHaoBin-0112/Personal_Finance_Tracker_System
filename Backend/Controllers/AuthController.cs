using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Backend.Data;
using Backend.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Backend.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private static readonly Regex EmailPattern = new(@"^[A-Za-z0-9]{1,20}@gmail\.com$", RegexOptions.Compiled);
    private readonly ApplicationDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;

    public AuthController(ApplicationDbContext db, IPasswordHasher<User> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var email = request.Email ?? string.Empty;

        if (!EmailPattern.IsMatch(email))
            return BadRequest(new { message = "Please enter a valid email address." });

        if (await _db.Users.AnyAsync(x => x.Email.ToLower() == email.ToLowerInvariant()))
            return Conflict(new { message = "Email is already registered." });

        if (!IsValidPassword(request.Password))
            return BadRequest(new { message = "Password must be 6–20 characters." });

        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
            return BadRequest(new { message = "Passwords do not match." });

        // The unique database constraint is the authoritative duplicate check.
        // Avoid a separate SELECT before INSERT to reduce registration round trips.
        var user = new User
        {
            UserId = GenerateUserId(),
            Email = email.ToLowerInvariant()
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, request.Password!);

        _db.Users.Add(user);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            if (exception.InnerException is PostgresException postgresException
                && postgresException.ConstraintName == "UQ_User_Email")
                return Conflict(new { message = "Email is already registered." });

            return Conflict(new { message = "Unable to create your account. Please try again." });
        }

        return StatusCode(201, new
        {
            message = "Registration successful.",
            userId = user.UserId,
            email = user.Email
        });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var email = request.Email?.Trim() ?? string.Empty;
        if (email.Length == 0 || string.IsNullOrEmpty(request.Password))
            return BadRequest(new { message = "Email and password are required." });
        if (email.Length > 30)
            return BadRequest(new { message = "Email address cannot exceed 30 characters." });
        if (request.Password.Length > 20)
            return BadRequest(new { message = "Password cannot exceed 20 characters." });

        var user = await _db.Users.SingleOrDefaultAsync(x => x.Email == email.ToLowerInvariant());

        if (user is null)
            return Unauthorized(new { message = "Invalid account or password." });

        var utcNow = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        if (user.LockoutUntil.HasValue && user.LockoutUntil.Value > utcNow)
            return StatusCode(423, new { message = "Account temporarily locked. Please try again later." });

        if (_passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password)
            == PasswordVerificationResult.Failed)
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
            {
                user.FailedLoginAttempts = 0;
                user.LockoutUntil = utcNow.AddMinutes(15);
            }

            await _db.SaveChangesAsync();
            return Unauthorized(new { message = "Invalid account or password." });
        }

        user.FailedLoginAttempts = 0;
        user.LockoutUntil = null;
        await _db.SaveChangesAsync();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, $"{user.FirstName} {user.LastName}".Trim())
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties
            {
                IsPersistent = request.RememberMe,
                AllowRefresh = true
            });

        return Ok(new
        {
            userId = user.UserId,
            email = user.Email,
            firstName = user.FirstName,
            lastName = user.LastName,
            profileCompleted = IsProfileComplete(user)
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { message = "Logged out." });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var user = await GetCurrentUser();
        if (user is null)
            return Unauthorized();

        return Ok(new
        {
            userId = user.UserId,
            email = user.Email,
            firstName = user.FirstName,
            lastName = user.LastName,
            gender = user.Gender,
            dateOfBirth = user.DateOfBirth?.ToString("yyyy-MM-dd"),
            profileCompleted = IsProfileComplete(user)
        });
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile(ProfileRequest request)
    {
        var user = await GetCurrentUser();
        if (user is null)
            return Unauthorized();

        var firstName = request.FirstName?.Trim() ?? string.Empty;
        var lastName = request.LastName?.Trim() ?? string.Empty;

        if (firstName.Length is < 1 or > 30 || lastName.Length is < 1 or > 30)
            return BadRequest(new { message = "First and last name must each contain 1–30 characters." });

        if (request.Gender is not ("Male" or "Female"))
            return BadRequest(new { message = "Select Male or Female." });

        if (!request.DateOfBirth.HasValue
            || request.DateOfBirth.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { message = "Enter a valid date of birth." });

        user.FirstName = firstName;
        user.LastName = lastName;
        user.Gender = request.Gender;
        user.DateOfBirth = request.DateOfBirth;

        await _db.SaveChangesAsync();

        return Ok(new { profileCompleted = true, message = "Profile saved." });
    }

    [HttpPut("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(PasswordRequest request)
    {
        var user = await GetCurrentUser();
        if (user is null)
            return Unauthorized();

        // Verify the existing credential first. Do not evaluate the new password
        // or confirmation until the current password has been authenticated.
        if (string.IsNullOrEmpty(request.CurrentPassword)
            || _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword)
                == PasswordVerificationResult.Failed)
            return BadRequest(new { message = "Current password is incorrect." });

        if (!IsValidPassword(request.NewPassword))
            return BadRequest(new { message = "New password must be 6–20 characters." });

        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
            return BadRequest(new { message = "New passwords do not match." });

        if (_passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.NewPassword!)
            != PasswordVerificationResult.Failed)
            return BadRequest(new { message = "Choose a different password." });

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword!);
        await _db.SaveChangesAsync();

        // Keep the existing authenticated cookie valid after a password change.
        // The user explicitly chose to remain signed in on this device.
        return Ok(new { message = "Password changed successfully." });
    }

    private Task<User?> GetCurrentUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId is null
            ? Task.FromResult<User?>(null)
            : _db.Users.SingleOrDefaultAsync(user => user.UserId == userId);
    }

    private static string GenerateUserId() =>
        $"CUS{RandomNumberGenerator.GetInt32(0, 10_000_000):D7}";

    private static bool IsProfileComplete(User user) =>
        !string.IsNullOrWhiteSpace(user.FirstName)
        && !string.IsNullOrWhiteSpace(user.LastName)
        && !string.IsNullOrWhiteSpace(user.Gender)
        && user.DateOfBirth.HasValue;

    private static bool IsValidPassword(string? password) =>
        password is { Length: >= 6 and <= 20 };
}

public sealed class RegisterRequest
{
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
}

public sealed class LoginRequest
{
    public string? Email { get; set; }
    public string? Password { get; set; }
    public bool RememberMe { get; set; }
}

public sealed class ProfileRequest
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
}

public sealed class PasswordRequest
{
    public string? CurrentPassword { get; set; }
    public string? NewPassword { get; set; }
    public string? ConfirmPassword { get; set; }
}