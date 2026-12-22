using System;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;

namespace Eticaret.E2ETests;

public class TestBase : PageTest
{
    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = Environment.GetEnvironmentVariable("BASE_URL") ?? "https://localhost:44334",
        IgnoreHTTPSErrors = true
    };
}
