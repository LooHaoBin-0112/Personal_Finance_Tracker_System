using Backend.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
var builder=WebApplication.CreateBuilder(args);
builder.Services.AddControllers();builder.Services.AddAuthorization();builder.Services.AddOpenApi();
builder.Services.AddDbContext<ApplicationDbContext>(o=>o.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IPasswordHasher<Backend.Models.User>,PasswordHasher<Backend.Models.User>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o=>{
o.Cookie.Name="EasyFin.Auth";o.Cookie.HttpOnly=true;o.Cookie.SameSite=SameSiteMode.Lax;o.Cookie.SecurePolicy=CookieSecurePolicy.SameAsRequest;o.ExpireTimeSpan=TimeSpan.FromHours(8);o.SlidingExpiration=true;
o.Events.OnRedirectToLogin=c=>{c.Response.StatusCode=401;return Task.CompletedTask;};o.Events.OnRedirectToAccessDenied=c=>{c.Response.StatusCode=403;return Task.CompletedTask;};});
builder.Services.AddCors(o=>o.AddPolicy("FrontendPolicy",p=>p.SetIsOriginAllowed(origin=>Uri.TryCreate(origin,UriKind.Absolute,out var u)&&(u.Host=="localhost"||u.Host=="127.0.0.1")&&(u.Scheme=="http"||u.Scheme=="https")).AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
var app=builder.Build();if(app.Environment.IsDevelopment())app.MapOpenApi();app.UseCors("FrontendPolicy");app.UseAuthentication();app.UseAuthorization();app.MapControllers();app.Run();