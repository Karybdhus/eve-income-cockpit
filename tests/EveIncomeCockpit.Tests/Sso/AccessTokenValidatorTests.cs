using EveIncomeCockpit.Infrastructure.Sso;
using EveIncomeCockpit.Tests.Storage;

namespace EveIncomeCockpit.Tests.Sso;

public sealed class AccessTokenValidatorTests
{
    private static readonly FixedTimeProvider Clock = new();
    private static readonly AccessTokenValidator Validator = new(new SsoOptions("test-client-id"), Clock);

    [Fact]
    public void A_valid_token_yields_character_owner_and_granted_scopes()
    {
        using var jwt = new TestJwt();

        var identity = Validator.Validate(jwt.Sign(TestJwt.ValidClaims(Clock.GetUtcNow())), jwt.Keys);

        Assert.Equal("90000001", identity.CharacterId);
        Assert.Equal("Test Pilot", identity.Name);
        Assert.Equal("owner-hash", identity.OwnerHash);
        Assert.Equal(["esi-wallet.read_character_wallet.v1"], identity.GrantedScopes);
    }

    [Fact]
    public void A_token_signed_with_another_key_is_rejected()
    {
        using var trusted = new TestJwt();
        using var attacker = new TestJwt();

        var token = attacker.Sign(TestJwt.ValidClaims(Clock.GetUtcNow()));

        Assert.Throws<SsoException>(() => Validator.Validate(token, trusted.Keys));
    }

    [Fact]
    public void A_tampered_payload_breaks_the_signature()
    {
        using var jwt = new TestJwt();
        var parts = jwt.Sign(TestJwt.ValidClaims(Clock.GetUtcNow())).Split('.');
        var otherPayload = jwt.Sign(OtherCharacter()).Split('.')[1];

        Assert.Throws<SsoException>(() => Validator.Validate($"{parts[0]}.{otherPayload}.{parts[2]}", jwt.Keys));
    }

    [Theory]
    [InlineData("iss", "https://evil.example")]
    [InlineData("sub", "CORPORATION:EVE:1")]
    public void Wrong_issuer_or_subject_is_rejected(string claim, string value)
    {
        using var jwt = new TestJwt();
        var claims = TestJwt.ValidClaims(Clock.GetUtcNow());
        claims[claim] = value;

        Assert.Throws<SsoException>(() => Validator.Validate(jwt.Sign(claims), jwt.Keys));
    }

    [Fact]
    public void Both_audiences_are_required()
    {
        using var jwt = new TestJwt();
        var claims = TestJwt.ValidClaims(Clock.GetUtcNow());
        claims["aud"] = "test-client-id";

        Assert.Throws<SsoException>(() => Validator.Validate(jwt.Sign(claims), jwt.Keys));
    }

    [Fact]
    public void An_expired_token_is_rejected()
    {
        using var jwt = new TestJwt();
        var claims = TestJwt.ValidClaims(Clock.GetUtcNow());
        claims["exp"] = Clock.GetUtcNow().AddSeconds(-1).ToUnixTimeSeconds();

        Assert.Throws<SsoException>(() => Validator.Validate(jwt.Sign(claims), jwt.Keys));
    }

    [Theory]
    [InlineData("not-a-jwt")]
    [InlineData("a.b.c")]
    public void Malformed_tokens_are_rejected_without_crashing(string token)
    {
        using var jwt = new TestJwt();

        Assert.Throws<SsoException>(() => Validator.Validate(token, jwt.Keys));
    }

    [Fact]
    public void Non_rs256_algorithms_are_rejected()
    {
        using var jwt = new TestJwt();

        var token = jwt.Sign(TestJwt.ValidClaims(Clock.GetUtcNow()), algorithm: "none");

        Assert.Throws<SsoException>(() => Validator.Validate(token, jwt.Keys));
    }

    private static Dictionary<string, object> OtherCharacter()
    {
        var claims = TestJwt.ValidClaims(Clock.GetUtcNow());
        claims["sub"] = "CHARACTER:EVE:90000002";

        return claims;
    }
}
