using BlogManager.Application.Auth;

namespace BlogManager.UnitTests.Application;

public sealed class AuthValidatorTests
{
    private readonly RegisterRequestValidator _register = new();
    private readonly LoginRequestValidator _login = new();

    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void Password_length_boundaries(int length, bool valid)
    {
        _register.Validate(new RegisterRequest("a@example.com", new string('p', length), "Name")).IsValid.ShouldBe(valid);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    public void Email_must_be_valid(string email)
    {
        _register.Validate(new RegisterRequest(email, "long-enough-password", "Name")).Errors.ShouldContain(e => e.PropertyName == "Email");
    }

    [Theory]
    [InlineData("A")]
    [InlineData("  ")]
    public void Display_name_must_have_two_characters(string name)
    {
        _register.Validate(new RegisterRequest("a@example.com", "long-enough-password", name)).Errors.ShouldContain(e => e.PropertyName == "DisplayName");
    }

    [Fact]
    public void Login_needs_both_fields()
    {
        _login.Validate(new LoginRequest(null, null)).Errors.Count.ShouldBe(2);
        _login.Validate(new LoginRequest("a@example.com", "x")).IsValid.ShouldBeTrue();
    }
}
