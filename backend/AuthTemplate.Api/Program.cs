using System.Security.Claims;
using AuthTemplate.Api.Data;
using AuthTemplate.Api.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var firebaseProjectId = builder.Configuration["Firebase:ProjectId"];
if (string.IsNullOrWhiteSpace(firebaseProjectId) || firebaseProjectId == "seu-project-id")
{
    throw new InvalidOperationException("Configure Firebase:ProjectId antes de iniciar a API.");
}

var postgresConnectionString = builder.Configuration.GetConnectionString("Postgres");
if (string.IsNullOrWhiteSpace(postgresConnectionString))
{
    throw new InvalidOperationException("Configure ConnectionStrings:Postgres antes de iniciar a API.");
}

builder.Services.AddSingleton(NpgsqlDataSource.Create(postgresConnectionString));
builder.Services.AddScoped<UserRepository>();
builder.Services.AddHostedService<DatabaseInitializer>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:5173"];

        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = $"https://securetoken.google.com/{firebaseProjectId}";
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = $"https://securetoken.google.com/{firebaseProjectId}",
            ValidateAudience = true,
            ValidAudience = firebaseProjectId,
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/api/auth/firebase", async (
    ClaimsPrincipal principal,
    UserRepository users,
    CancellationToken cancellationToken) =>
{
    var profile = FirebaseProfile.FromClaims(principal);
    if (string.IsNullOrWhiteSpace(profile.FirebaseUid) || string.IsNullOrWhiteSpace(profile.Email))
    {
        return Results.Unauthorized();
    }

    var appUser = await users.UpsertFromFirebaseAsync(profile, cancellationToken);
    return Results.Ok(new AuthenticatedUserResponse(
        appUser.Id,
        appUser.FirebaseUid,
        appUser.Email,
        appUser.DisplayName,
        appUser.PhotoUrl,
        appUser.Provider,
        appUser.CreatedAt,
        appUser.LastLoginAt));
}).RequireAuthorization();

app.Run();

internal sealed record AuthenticatedUserResponse(
    Guid Id,
    string FirebaseUid,
    string Email,
    string? DisplayName,
    string? PhotoUrl,
    string Provider,
    DateTime CreatedAt,
    DateTime LastLoginAt);
