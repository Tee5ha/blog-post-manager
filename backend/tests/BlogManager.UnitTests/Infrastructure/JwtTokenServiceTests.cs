using BlogManager.Domain.Users;
using BlogManager.Infrastructure.Auth;
using BlogManager.UnitTests.Support;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BlogManager.UnitTests.Infrastructure;

public sealed class JwtTokenServiceTests
{
    private readonly JwtOptions _options = new() { SigningKey = new string('k', 48) };
    private readonly JwtTokenService _service;

    public JwtTokenServiceTests()
    {
        _service = new JwtTokenService(Options.Create(_options), new FixedClock());
    }

    [Fact]
    public async Task Access_token_carries_identity_claims_and_expires_after_fifteen_minutes()
    {
        var user = TestData.User(UserRole.Admin);

        var token = _service.CreateAccessToken(user);

        token.ExpiresAt.ShouldBe(FixedClock.Start.AddMinutes(15));
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = _options.Issuer,
            ValidAudience = _options.Audience,
            IssuerSigningKey = _options.CreateSigningKey(),
            ValidateLifetime = false,
        });

        result.IsValid.ShouldBeTrue();
        result.Claims[AuthClaims.Subject].ShouldBe(user.Id.ToString());
        result.Claims[AuthClaims.Role].ShouldBe("Admin");
        result.Claims[AuthClaims.Name].ShouldBe(user.DisplayName);
    }

    [Fact]
    public async Task Token_signed_with_another_key_is_rejected()
    {
        var token = _service.CreateAccessToken(TestData.User());

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = _options.Issuer,
            ValidAudience = _options.Audience,
            IssuerSigningKey = new JwtOptions { SigningKey = new string('x', 48) }.CreateSigningKey(),
            ValidateLifetime = false,
        });

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Refresh_tokens_are_random_and_url_safe()
    {
        var first = _service.GenerateRefreshToken();
        var second = _service.GenerateRefreshToken();

        first.ShouldNotBe(second);
        first.Length.ShouldBe(43);
        first.ShouldMatch("^[A-Za-z0-9_-]+$");
    }

    [Fact]
    public void Refresh_token_hash_is_a_stable_sha256()
    {
        var hash = _service.HashRefreshToken("token");

        hash.ShouldBe(_service.HashRefreshToken("token"));
        hash.Length.ShouldBe(64);
        hash.ShouldNotContain("token");
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("short", false)]
    [InlineData("0123456789abcdef0123456789abcdef", true)]
    public void Signing_key_must_be_at_least_256_bits(string? key, bool strongEnough)
    {
        JwtOptions.IsStrongEnough(key).ShouldBe(strongEnough);
    }
}
