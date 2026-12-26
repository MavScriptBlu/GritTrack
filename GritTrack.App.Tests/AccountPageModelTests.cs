using GritTrack.App.Tests.Support;
using GritTrack.PageModels;
using GritTrack.Services;
using GritTrack.Services.Api;

namespace GritTrack.App.Tests;

// the sign in and create account screens: which box turns pink, and where you land after
public class AccountPageModelTests
{
    private readonly FakeAuthService _authService = new();
    private readonly FakeNavigationService _navigation = new();

    // made up fresh every run, 36 characters
    private readonly string _password = Guid.NewGuid().ToString();

    private CreateAccountPageModel CreateFilledInPage() => new(_authService, _navigation)
    {
        Email = "blu@example.com",
        Password = _password,
        PasswordAgain = _password
    };

    // ---- create account ----

    [Fact]
    public void CreateAccount_Works_ClosesBothPages_AndLetsTheWaitingSaveCarryOn()
    {
        CreateAccountPageModel page = CreateFilledInPage();

        page.CreateAccountCommand.Execute(null);

        Assert.Equal(new[] { "register blu@example.com" }, _authService.Attempts);
        Assert.Equal(new[] { Routes.BackTwice }, _navigation.Routes);
        Assert.True(_authService.CompletedWith);
        Assert.Empty(page.Password);
        Assert.Empty(page.PasswordAgain);
    }

    [Fact]
    public void CreateAccount_EmptyBoxes_AllLightUp_AndNothingGetsSent()
    {
        CreateAccountPageModel page = new CreateAccountPageModel(_authService, _navigation) { PasswordAgain = _password };

        page.CreateAccountCommand.Execute(null);

        Assert.Equal("Email is required.", page.EmailError);
        Assert.Equal("Password is required.", page.PasswordError);
        Assert.Equal("The two passwords don't match.", page.PasswordAgainError);
        Assert.Empty(_authService.Attempts);
        Assert.Empty(_navigation.Routes);
    }

    [Fact]
    public void CreateAccount_EmailTaken_StaysOnThePage_AndSaysWhy()
    {
        _authService.LoginError = new ApiValidationException(new[] { "There's already an account with that email." });
        CreateAccountPageModel page = CreateFilledInPage();

        page.CreateAccountCommand.Execute(null);

        Assert.True(page.HasError);
        Assert.Equal("There's already an account with that email.", page.ErrorMessage);
        Assert.False(page.IsBusy);
        Assert.Empty(_navigation.Routes);
        Assert.Null(_authService.CompletedWith);
    }

    [Fact]
    public void BackToSignIn_WipesThePasswords_AndKeepsTheLoginWaiting()
    {
        CreateAccountPageModel page = CreateFilledInPage();

        page.BackToSignInCommand.Execute(null);

        Assert.Empty(page.Password);
        Assert.Equal(new[] { Routes.Back }, _navigation.Routes);
        Assert.Null(_authService.CompletedWith);
    }

    [Theory]
    [InlineData("blu@example.com", true)]
    [InlineData("  blu@example.com  ", true)]
    [InlineData("", false)]
    [InlineData("blu", false)]
    [InlineData("blu@", false)]
    public void CheckEmail_OnlyTakesSomethingThatLooksLikeAnEmail(string email, bool isFine)
        => Assert.Equal(isFine, AccountRules.CheckEmail(email).Length == 0);

    [Theory]
    [InlineData(7, false)]
    [InlineData(8, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void CheckNewPassword_ChecksTheLength(int length, bool isFine)
        => Assert.Equal(isFine, AccountRules.CheckNewPassword(new string('x', length)).Length == 0);

    // ---- sign in ----

    [Fact]
    public void SignIn_Works_GoesBack_AndLetsTheWaitingSaveCarryOn()
    {
        LoginPageModel page = new LoginPageModel(_authService, _navigation) { Email = "blu@example.com", Password = _password };

        page.SignInCommand.Execute(null);

        Assert.Equal(new[] { "sign in blu@example.com" }, _authService.Attempts);
        Assert.Equal(new[] { Routes.Back }, _navigation.Routes);
        Assert.True(_authService.CompletedWith);
    }

    [Fact]
    public void SignIn_OpensCreateAccount_WithoutCancellingTheWaitingSave()
    {
        LoginPageModel page = new LoginPageModel(_authService, _navigation);

        page.CreateAccountCommand.Execute(null);

        Assert.Equal(new[] { Routes.CreateAccount }, _navigation.Routes);
        Assert.Null(_authService.CompletedWith);
    }
}
