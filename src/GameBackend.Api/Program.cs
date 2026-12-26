using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using GameBackend.Api.Auth;
using GameBackend.Api.Data;
using GameBackend.Api.Players;
using GameBackend.Api.Sms;
using GameBackend.Api.Wallet;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDbContext<GameDb>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("GameDb")
        ?? throw new InvalidOperationException("Set ConnectionStrings:GameDb")));
builder.Services.AddSingleton<IPasswordHasher<Player>, PasswordHasher<Player>>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<WalletService>();
builder.Services.AddScoped<PlayerFactory>();
builder.Services.AddScoped<PhoneCodeService>();
if (builder.Environment.IsDevelopment())
    builder.Services.AddSingleton<ISmsSender, ConsoleSmsSender>();

// The signing key never goes to git. Development gets a new random key on every start.
byte[] keyBytes = builder.Configuration["Jwt:Key"] is { Length: >= 32 } secret ? Encoding.UTF8.GetBytes(secret)
    : builder.Environment.IsDevelopment() ? RandomNumberGenerator.GetBytes(32)
    : throw new InvalidOperationException("Set Jwt:Key to a secret of at least 32 characters");
var jwtKey = new SymmetricSecurityKey(keyBytes);
builder.Services.AddSingleton(jwtKey);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = TokenService.Issuer,
        ValidAudience = TokenService.Issuer,
        IssuerSigningKey = jwtKey,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.FromSeconds(30)
    };
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    void PerMinute(string name, int limit) => options.AddPolicy(name, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue($"Limits:{name}", limit), Window = TimeSpan.FromMinutes(1) }));
    PerMinute("login", 10);
    PerMinute("register", 10); // every new account costs a slow password hash and a gift
});

builder.Services.AddOpenApi();

var app = builder.Build();

bool smsLogin = app.Configuration.GetValue<bool>("Login:Sms");
if (!smsLogin && !app.Configuration.GetValue<bool>("Login:Password"))
    throw new InvalidOperationException("Turn on at least one of Login:Password and Login:Sms");
if (smsLogin && app.Services.GetService<ISmsSender>() is null)
    throw new InvalidOperationException("Login:Sms needs an ISmsSender for your SMS provider");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:MigrateOnStart"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<GameDb>().Database.Migrate();
}

// A small page to try the API by hand. Leave DemoPage off on a real server.
if (app.Configuration.GetValue<bool>("DemoPage"))
    app.UseFileServer();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
