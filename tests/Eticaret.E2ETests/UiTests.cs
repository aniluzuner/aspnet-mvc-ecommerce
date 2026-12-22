using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Playwright;
using NUnit.Framework;

namespace Eticaret.E2ETests;

public class UiTests : TestBase
{
    [Test]
    public async Task HomePage_Loads()
    {
        var response = await Page.GotoAsync("/");
        Assert.That(response!.Status, Is.EqualTo(200));
    }

    [Test]
    public async Task CartPage_ShowsHeading()
    {
        await Page.GotoAsync("/Sepet");
        await Expect(Page.Locator("h2", new() { HasText = "SEPETİNİZDE ÜRÜN YOK" })).ToBeVisibleAsync();
    }

    [Test]
    public async Task Orders_Anonymous_RedirectsToLogin()
    {
        await Page.GotoAsync("/Main/Orders");
        await Expect(Page).ToHaveURLAsync(new Regex("/giris", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Admin_Anonymous_RedirectsToAdminLogin()
    {
        await Page.GotoAsync("/Admin");
        await Expect(Page).ToHaveURLAsync(new Regex("admingiris|AdminLogin", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Admin_ValidCredentials_OpensPanel()
    {
        await AdminLogin("admin");
        await Expect(Page).ToHaveURLAsync(new Regex("/Admin(/Index)?/?$", RegexOptions.IgnoreCase));
    }

    [Test]
    public async Task Customer_CanRegisterAndLogin()
    {
        var email = $"t{Guid.NewGuid():N}"[..12] + "@test.com";

        await Page.GotoAsync("/giris");
        await Page.Locator("#nav-profile-tab").ClickAsync();
        var register = Page.Locator("#nav-profile");
        await register.Locator("input[name=Name]").FillAsync("Test");
        await register.Locator("input[name=Surname]").FillAsync("User");
        await register.Locator("input[name=Email]").FillAsync(email);
        await register.Locator("input[name=Password]").FillAsync("Test1234");
        await register.Locator("button[name=Register]").ClickAsync();
        await Page.WaitForLoadStateAsync();

        await SubmitCustomerLogin(email, "Test1234");

        var cookies = await Context.CookiesAsync();
        Assert.That(cookies, Has.Some.Matches<BrowserContextCookiesResult>(c => c.Name == ".ASPXAUTH"));
    }

    [Test]
    public async Task Customer_WrongPassword_IsRejected()
    {
        var response = await SubmitCustomerLogin("nobody@test.com", "wrong");
        Assert.That(response.Status, Is.EqualTo(400));
    }

    [Test, Category("KnownBug")]
    public async Task Admin_WrongPassword_DoesNotCrash()
    {
        var response = await AdminLogin("wrong");
        Assert.That(response.Status, Is.LessThan(500));
    }

    [Test, Category("KnownBug")]
    public async Task Seller_Register_DoesNotEndOn404()
    {
        await Page.GotoAsync("/saticigiris");
        await Page.Locator("#nav-profile-tab").ClickAsync();
        var register = Page.Locator("#nav-profile");
        await register.Locator("input[name=name]").FillAsync("Test Store");
        await register.Locator("input[name=email]").FillAsync($"s{Guid.NewGuid():N}"[..12] + "@test.com");
        await register.Locator("input[name=password]").FillAsync("Test1234");

        var response = await Page.RunAndWaitForResponseAsync(
            () => register.Locator("button[name=Register]").ClickAsync(),
            r => r.Request.IsNavigationRequest && (r.Status < 300 || r.Status >= 400));

        Assert.That(response.Status, Is.EqualTo(200));
    }

    private async Task<IResponse> AdminLogin(string password)
    {
        await Page.GotoAsync("/admingiris");
        await Page.Locator("input[name=username]").FillAsync("admin");
        await Page.Locator("input[name=password]").FillAsync(password);
        return await SubmitAndGetFinalResponse(Page.Locator("button[name=submit]"));
    }

    private async Task<IResponse> SubmitCustomerLogin(string email, string password)
    {
        await Page.GotoAsync("/giris");
        var login = Page.Locator("#nav-home");
        await login.Locator("input[name=Email]").FillAsync(email);
        await login.Locator("input[name=Password]").FillAsync(password);
        return await SubmitAndGetFinalResponse(login.Locator("button[name=Login]"));
    }

    // Yönlendirmeleri (3xx) atlayıp son sayfanın yanıtını döndürür.
    private async Task<IResponse> SubmitAndGetFinalResponse(ILocator button)
    {
        var response = await Page.RunAndWaitForResponseAsync(
            () => button.ClickAsync(),
            r => r.Request.IsNavigationRequest && (r.Status < 300 || r.Status >= 400));
        await Page.WaitForLoadStateAsync();
        return response;
    }
}
