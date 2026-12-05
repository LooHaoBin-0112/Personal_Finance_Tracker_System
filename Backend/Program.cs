
using Microsoft.EntityFrameworkCore;
using Backend.Data;

var builder = WebApplication.CreateBuilder(args);

// ==========================================
// 1. Register Services
// ==========================================

// Register API Controllers
builder.Services.AddControllers();

// Register OpenAPI
builder.Services.AddOpenApi();

// Register PostgreSQL Database Context
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Register CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy
            .SetIsOriginAllowed(origin =>
            {
                if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri)) return false;
                var isLocalHost = uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                    || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase);
                return isLocalHost && uri.Scheme == Uri.UriSchemeHttp && uri.Port >= 5173 && uri.Port <= 5179;
            })
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// ==========================================
// 2. Build Application
// ==========================================

var app = builder.Build();

// ==========================================
// 3. Configure HTTP Request Pipeline
// ==========================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Keep local Vite development on HTTP. Redirecting API calls to the
// development HTTPS certificate can make browser fetch() fail before CORS.

app.UseCors("FrontendPolicy");

app.UseAuthorization();

app.MapControllers();

// ==========================================
// 4. Start Application
// ==========================================

app.Run();
