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

// Authentication module: registration, browser-session login/logout, profile maintenance, and password changes.

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private static readonly Regex EmailPattern = new(@"^[A-Za-z0-9]{1,20}@gmail\.com$", RegexOptions.Compiled);
    // Login accepts standard email addresses from any provider; this is deliberately not the Signup Gmail rule.
    private static readonly Regex LoginEmailPattern = new(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.Compiled);
    private readonly ApplicationDbContext _db;
    private readonly IPasswordHasher<User> _passwordHasher;

    // Inject persistence and the framework password hasher; passwords are never stored in plain text.
    public AuthController(ApplicationDbContext db, IPasswordHasher<User> passwordHasher)
    {
        _db = db;
        _passwordHasher = passwordHasher;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    // Register a new account after validating the email, password, and confirmation.
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var email = request.Email ?? string.Empty;

        // Signup email validation: 1–20 ASCII letters/digits followed by @gmail.com; spaces and symbols are rejected.
        if (!EmailPattern.IsMatch(email))
            return BadRequest(new { message = "Please enter a valid email address." });

        if (await _db.Users.AnyAsync(x => x.Email.ToLower() == email.ToLowerInvariant()))
            return Conflict(new { message = "Email is already registered." });

        // Password validation: allow 6–20 characters, including spaces and special characters.
        if (!IsValidPassword(request.Password))
            return BadRequest(new { message = "Password must be 6–20 characters." });

        // Confirmation must exactly match the submitted password.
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
            // If the database reports the unique email constraint, return a clear duplicate-account validation error.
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
    // Authenticate credentials and issue a non-persistent cookie that expires with the browser session.
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var email = request.Email?.Trim() ?? string.Empty;
        // Login validation intentionally checks only required fields and storage limits, not the Signup Gmail format.
        if (email.Length == 0 || string.IsNullOrEmpty(request.Password))
            return BadRequest(new { message = "Email and password are required." });
        // Reject malformed email input before opening a database query; this remains provider-neutral, not Signup-specific.
        if (!LoginEmailPattern.IsMatch(email))
            return BadRequest(new { message = "Please enter a valid email address." });
        // Enforce the database email column limit before querying.
        if (email.Length > 30)
            return BadRequest(new { message = "Email address cannot exceed 30 characters." });
        // Enforce the agreed maximum password length for login.
        if (request.Password.Length > 20)
            return BadRequest(new { message = "Password cannot exceed 20 characters." });

        var user = await _db.Users.SingleOrDefaultAsync(x => x.Email == email.ToLowerInvariant());

        // A missing email match is a credential failure; do not reveal whether an account exists.
        if (user is null)
            return Unauthorized(new { message = "Invalid account or password." });

        var utcNow = DateTime.SpecifyKind(DateTime.UtcNow, DateTimeKind.Unspecified);
        // Reject authentication while the account's temporary lockout is active.
        if (user.LockoutUntil.HasValue && user.LockoutUntil.Value > utcNow)
            return StatusCode(423, new { message = "Account temporarily locked. Please try again later." });

        // Verify the password hash; failed attempts are counted and trigger a temporary lockout.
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
                // IsPersistent=false deliberately omits a persistent Expires attribute: closing the browser ends this login.
                IsPersistent = false,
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
    // Revoke the current browser-session authentication cookie.
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { message = "Logged out." });
    }

    [HttpGet("me")]
    [Authorize]
    // Return the authenticated user's current profile details.
    public async Task<IActionResult> Me()
    {
        var user = await GetCurrentUser();
        // Require a valid authenticated user record before reading or updating profile data.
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
    // Validate and save required profile fields after the first successful login.
    public async Task<IActionResult> UpdateProfile(ProfileRequest request)
    {
        var user = await GetCurrentUser();
        if (user is null)
            return Unauthorized();

        var firstName = request.FirstName?.Trim() ?? string.Empty;
        var lastName = request.LastName?.Trim() ?? string.Empty;

        // Name validation: both names must contain 1–30 characters after trimming.
        if (firstName.Length is < 1 or > 30 || lastName.Length is < 1 or > 30)
            return BadRequest(new { message = "First and last name must each contain 1–30 characters." });

        // Gender validation: accept only the two values supported by the database design.
        if (request.Gender is not ("Male" or "Female"))
            return BadRequest(new { message = "Select Male or Female." });

        // Date-of-birth validation: require a date that is not in the future.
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
    // Change the password only after verifying the current password and validating the replacement.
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

        // New password validation follows the same 6–20 character policy as registration.
        if (!IsValidPassword(request.NewPassword))
            return BadRequest(new { message = "New password must be 6–20 characters." });

        // Require an exact confirmation match before saving the new hash.
        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
            return BadRequest(new { message = "New passwords do not match." });

        if (_passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.NewPassword!)
            != PasswordVerificationResult.Failed)
            return BadRequest(new { message = "Choose a different password." });

        user.PasswordHash = _passwordHasher.HashPassword(user, request.NewPassword!);
        await _db.SaveChangesAsync();

        // Keep the current browser-session cookie valid after a password change.
        return Ok(new { message = "Password changed successfully." });
    }

    // Resolve the current user from the authenticated identity claim, never from client-supplied IDs.
    private Task<User?> GetCurrentUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId is null
            ? Task.FromResult<User?>(null)
            : _db.Users.SingleOrDefaultAsync(user => user.UserId == userId);
    }

    // Generate a CUS-prefixed seven-digit identifier for a new account.
    private static string GenerateUserId() =>
        $"CUS{RandomNumberGenerator.GetInt32(0, 10_000_000):D7}";

    // Determine whether all required profile fields have been completed.
    private static bool IsProfileComplete(User user) =>
        !string.IsNullOrWhiteSpace(user.FirstName)
        && !string.IsNullOrWhiteSpace(user.LastName)
        && !string.IsNullOrWhiteSpace(user.Gender)
        && user.DateOfBirth.HasValue;

    // Central password rule: 6–20 characters; spaces and symbols remain valid characters.
    private static bool IsValidPassword(string? password) =>
        password is { Length: >= 6 and <= 20 };
}

// Request DTO for account registration.
public sealed class RegisterRequest
{
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
}

// Request DTO for login; no Remember Me option is accepted.
public sealed class LoginRequest
{
    public string? Email { get; set; }
    public string? Password { get; set; }
}

// Request DTO for first-login profile completion and later profile updates.
public sealed class ProfileRequest
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
}

// Request DTO for authenticated password changes.
public sealed class PasswordRequest
{
    public string? CurrentPassword { get; set; }
    public string? NewPassword { get; set; }
    public string? ConfirmPassword { get; set; }
}