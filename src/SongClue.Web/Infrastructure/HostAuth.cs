using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

namespace SongClue.Web.Infrastructure;

public static class HostAuth
{
    public const string PolicyName = "Host";
    public const string Scheme = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string HostClaimType = "songclue:role";
    public const string HostClaimValue = "host";

    public static ClaimsPrincipal CreatePrincipal()
    {
        var identity = new ClaimsIdentity(
            [new Claim(HostClaimType, HostClaimValue), new Claim(ClaimTypes.Name, "Host")],
            Scheme);

        return new ClaimsPrincipal(identity);
    }

    public static string SanitizeReturnUrl(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return "/";
        }

        return returnUrl.StartsWith('/') && !returnUrl.StartsWith("//", StringComparison.Ordinal)
            && !returnUrl.StartsWith("/\\", StringComparison.Ordinal)
            ? returnUrl
            : "/";
    }
}

/// <summary>
/// Single-host passcode configuration. Open in Development when no passcode is set so local
/// Aspire runs stay zero-friction, and fail-closed in Production if the passcode is missing.
/// </summary>
public sealed class HostAuthOptions
{
    private readonly byte[]? _passcodeHash;

    public HostAuthOptions(IConfiguration configuration, IHostEnvironment environment)
    {
        var passcode = configuration["SongClue:HostPasscode"];
        var allowAnonymous = configuration.GetValue<bool>("SongClue:AllowAnonymousHost");

        IsPasscodeConfigured = !string.IsNullOrWhiteSpace(passcode);
        IsOpenForDevelopment = !IsPasscodeConfigured && (environment.IsDevelopment() || allowAnonymous);
        IsMisconfiguredProduction = !IsPasscodeConfigured && !IsOpenForDevelopment;

        if (IsPasscodeConfigured)
        {
            _passcodeHash = Hash(passcode!);
        }
    }

    public bool IsPasscodeConfigured { get; }

    public bool IsOpenForDevelopment { get; }

    public bool IsMisconfiguredProduction { get; }

    public bool VerifyPasscode(string? candidate)
    {
        if (_passcodeHash is null || string.IsNullOrEmpty(candidate))
        {
            return false;
        }

        var candidateHash = Hash(candidate);

        return CryptographicOperations.FixedTimeEquals(_passcodeHash, candidateHash);
    }

    private static byte[] Hash(string value) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(value));
}

public sealed class HostRequirement : IAuthorizationRequirement;

public sealed class HostAuthorizationHandler(HostAuthOptions options) : AuthorizationHandler<HostRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        HostRequirement requirement)
    {
        if (options.IsOpenForDevelopment
            || (context.User.Identity?.IsAuthenticated == true
                && context.User.HasClaim(HostAuth.HostClaimType, HostAuth.HostClaimValue)))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
