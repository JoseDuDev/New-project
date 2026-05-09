using System.Security.Claims;
using System.Text.Json;

namespace AuthTemplate.Api.Models;

public sealed record FirebaseProfile(
    string FirebaseUid,
    string Email,
    string? DisplayName,
    string? PhotoUrl,
    string Provider)
{
    public static FirebaseProfile FromClaims(ClaimsPrincipal principal)
    {
        var uid = principal.FindFirstValue("user_id")
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub")
            ?? string.Empty;

        var email = principal.FindFirstValue("email")
            ?? principal.FindFirstValue(ClaimTypes.Email)
            ?? string.Empty;
        var name = principal.FindFirstValue("name");
        var picture = principal.FindFirstValue("picture");
        var provider = ResolveFirebaseProvider(principal) ?? "google.com";

        return new FirebaseProfile(uid, email, name, picture, provider);
    }

    private static string? ResolveFirebaseProvider(ClaimsPrincipal principal)
    {
        var flatProvider = principal.FindFirstValue("firebase.sign_in_provider");
        if (!string.IsNullOrWhiteSpace(flatProvider))
        {
            return flatProvider;
        }

        var firebaseClaim = principal.FindFirstValue("firebase");
        if (string.IsNullOrWhiteSpace(firebaseClaim))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(firebaseClaim);
            return document.RootElement.TryGetProperty("sign_in_provider", out var provider)
                ? provider.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
