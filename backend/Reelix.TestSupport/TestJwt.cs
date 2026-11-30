using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Reelix.TestSupport;

/// <summary>
/// The only token factory of the test hosts (spec 0021, R8): it signs Supabase-like JWTs with an
/// RSA key or an HS256 secret and configures <see cref="JwtBearerOptions"/> to trust exactly that
/// key, without reaching the Supabase metadata endpoint. The lifetime uses the system clock on
/// purpose: the JwtBearer handler validates expiry against it, not against the app's TimeProvider.
/// </summary>
public sealed class TestJwt : IDisposable
{
    public const string DefaultIssuer = "https://reelix-test.supabase.co/auth/v1";
    public const string Audience = "authenticated";

    /// <summary>A token the API must accept.</summary>
    public const string Valid = "valid";

    /// <summary>Signed correctly but issued by another Supabase project.</summary>
    public const string WrongIssuer = "wrong-issuer";

    /// <summary>Signed correctly but meant for another audience.</summary>
    public const string WrongAudience = "wrong-audience";

    /// <summary>Signed correctly but already expired.</summary>
    public const string Expired = "expired";

    /// <summary>Same claims, signed with a key the API does not trust.</summary>
    public const string InvalidSignature = "invalid-signature";

    private readonly SecurityKey _signingKey;
    private readonly SecurityKey _foreignKey;
    private readonly string _algorithm;
    private readonly IDisposable[] _owned;

    private TestJwt(SecurityKey signingKey, SecurityKey foreignKey, string algorithm, string issuer, params IDisposable[] owned)
    {
        _signingKey = signingKey;
        _foreignKey = foreignKey;
        _algorithm = algorithm;
        Issuer = issuer;
        _owned = owned;
    }

    public string Issuer { get; }

    /// <summary>RS256 tokens, as Supabase projects with asymmetric keys issue them.</summary>
    public static TestJwt Rsa(string issuer = DefaultIssuer)
    {
        var signing = NewRsaKey();
        var foreign = NewRsaKey();
        return new TestJwt(new RsaSecurityKey(signing), new RsaSecurityKey(foreign), SecurityAlgorithms.RsaSha256, issuer, signing, foreign);
    }

    /// <summary>HS256 tokens signed with the project's JWT secret (the E2E host uses this).</summary>
    public static TestJwt Hs256(string secret, string issuer = DefaultIssuer)
    {
        if (Encoding.UTF8.GetByteCount(secret) < 32)
        {
            throw new ArgumentException("An HS256 secret needs at least 32 bytes.", nameof(secret));
        }

        return new TestJwt(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret)),
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes($"{secret}-foreign")),
            SecurityAlgorithms.HmacSha256,
            issuer);
    }

    /// <summary>A valid token for the subject.</summary>
    public string Create(Guid subject) => Create(Valid, subject.ToString());

    /// <summary>A valid token for the subject that carries the <c>iat</c> claim (a recent sign-in, for example).</summary>
    public string Create(Guid subject, DateTimeOffset issuedAt) =>
        Create(Valid, subject.ToString(), issuedAt);

    /// <summary>A token for one of the scenarios above; a null subject omits the <c>sub</c> claim.</summary>
    public string Create(string scenario, string? subject, DateTimeOffset? issuedAt = null)
    {
        var now = DateTime.UtcNow;
        var issuer = scenario == WrongIssuer ? "https://untrusted.example/auth/v1" : Issuer;
        var audience = scenario == WrongAudience ? "untrusted" : Audience;
        var notBefore = scenario == Expired ? now.AddMinutes(-5) : now.AddMinutes(-1);
        var expires = scenario == Expired ? now.AddMinutes(-2) : now.AddMinutes(5);
        var key = scenario == InvalidSignature ? _foreignKey : _signingKey;
        var token = new JwtSecurityToken(
            issuer,
            audience,
            ClaimsOf(subject, issuedAt),
            notBefore,
            expires,
            new SigningCredentials(key, _algorithm));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static List<Claim> ClaimsOf(string? subject, DateTimeOffset? issuedAt)
    {
        var claims = new List<Claim>();
        if (subject is not null)
        {
            claims.Add(new Claim("sub", subject));
        }

        if (issuedAt is { } instant)
        {
            claims.Add(new Claim("iat", instant.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture), ClaimValueTypes.Integer64));
        }

        return claims;
    }

    /// <summary>Makes the API trust this key and issuer only, with no metadata download.</summary>
    public void ApplyTo(JwtBearerOptions options)
    {
        options.Authority = null;
        options.ConfigurationManager = null;
        options.TokenValidationParameters.ValidIssuer = Issuer;
        options.TokenValidationParameters.ValidAudience = Audience;
        options.TokenValidationParameters.IssuerSigningKey = _signingKey;
    }

    public void Dispose()
    {
        foreach (var owned in _owned)
        {
            owned.Dispose();
        }
    }

    // The single place where a test RSA key is generated (spec 0021, R8).
    private static RSA NewRsaKey() => RSA.Create(2048);
}
