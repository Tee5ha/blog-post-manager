using BlogManager.Application.Auth;

namespace BlogManager.UnitTests.Application;

public sealed class AuthValidatorTests
{
    private const string StrongPassword = "Quiet-Harbour-42";

    private readonly RegisterRequestValidator _register = new();
    private readonly LoginRequestValidator _login = new();

    [Fact]
    public void A_strong_password_with_a_valid_email_passes()
    {
        _register.Validate(new RegisterRequest("reader@example.com", StrongPassword, "Reader Name")).IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData(11, false)]
    [InlineData(12, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void Password_length_boundaries(int length, bool valid)
    {
        var password = "Ab1!" + string.Concat(Enumerable.Range(0, length - 4).Select(i => (char)('c' + (i % 20))));

        _register.Validate(new RegisterRequest("a@example.com", password, "Name")).IsValid.ShouldBe(valid);
    }

    [Theory]
    [InlineData("quiet-harbour-42", "uppercase")]
    [InlineData("QUIET-HARBOUR-42", "lowercase")]
    [InlineData("Quiet-Harbour-xx", "number")]
    [InlineData("QuietHarbour42xy", "symbol")]
    public void Weak_passwords_are_rejected_with_a_specific_reason(string password, string reason)
    {
        var errors = _register.Validate(new RegisterRequest("a@example.com", password, "Name")).Errors;

        errors.ShouldHaveSingleItem().PropertyName.ShouldBe("Password");
        errors[0].ErrorMessage.ShouldContain(reason);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    [InlineData("name@domain")]
    [InlineData("name@@example.com")]
    [InlineData(".name@example.com")]
    [InlineData("na..me@example.com")]
    [InlineData("name@-example.com")]
    [InlineData("name@example.c")]
    [InlineData("na me@example.com")]
    public void Email_must_be_valid(string email)
    {
        _register.Validate(new RegisterRequest(email, StrongPassword, "Name")).Errors.ShouldContain(e => e.PropertyName == "Email");
    }

    [Theory]
    [InlineData("first.last@example.co.uk")]
    [InlineData("first+tag@sub.example.com")]
    [InlineData("  MixedCase@Example.COM ")]
    public void Real_world_email_formats_are_accepted(string email)
    {
        _register.Validate(new RegisterRequest(email, StrongPassword, "Name")).Errors.ShouldNotContain(e => e.PropertyName == "Email");
    }

    [Theory]
    [InlineData("A")]
    [InlineData("  ")]
    public void Display_name_must_have_two_characters(string name)
    {
        _register.Validate(new RegisterRequest("a@example.com", StrongPassword, name)).Errors.ShouldContain(e => e.PropertyName == "DisplayName");
    }

    [Fact]
    public void Login_needs_both_fields_and_a_well_formed_email()
    {
        _login.Validate(new LoginRequest(null, null)).Errors.Count.ShouldBe(2);
        _login.Validate(new LoginRequest("not-an-email", "x")).Errors.ShouldContain(e => e.PropertyName == "Email");
        _login.Validate(new LoginRequest("a@example.com", "x")).IsValid.ShouldBeTrue();
    }
}
