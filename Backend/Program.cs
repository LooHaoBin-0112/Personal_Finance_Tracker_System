// Backend startup module: configure PostgreSQL, authentication, authorization, CORS, and API endpoints.
using Backend.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register API and persistence services.
builder.Services.AddControllers();
builder.Services.AddAuthorization();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IPasswordHasher<Backend.Models.User>, PasswordHasher<Backend.Models.User>>();

// Configure a browser-session-only cookie. No persistent expiry is written to the browser.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Use a new cookie name to invalidate older persistent EasyFin login cookies after deployment.
        options.Cookie.Name = "EasyFin.Auth.SessionOnly";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // APIs return HTTP status codes instead of redirecting fetch requests to HTML login pages.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = 403;
            return Task.CompletedTask;
        };
    });

// Permit the local Vue development server to call the API with authentication cookies.
builder.Services.AddCors(options => options.AddPolicy("FrontendPolicy", policy =>
    policy.SetIsOriginAllowed(origin =>
            Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            && (uri.Host == "localhost" || uri.Host == "127.0.0.1")
            && (uri.Scheme == "http" || uri.Scheme == "https"))
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

var app = builder.Build();

// Expose the OpenAPI document only in the development environment.
if (app.Environment.IsDevelopment())
    app.MapOpenApi();

// Apply middleware in the required order so CORS and authentication run before controller authorization.
app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
