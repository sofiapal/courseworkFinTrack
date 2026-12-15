using System.Globalization;
using System.Text.RegularExpressions;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace FinTrack.SeleniumTests.Pages;

public abstract class BasePage
{
    protected readonly IWebDriver Driver;
    protected readonly WebDriverWait Wait;
    protected readonly string BaseUrl;
    protected readonly string ScreenshotsDirectory;

    protected BasePage(IWebDriver driver, string baseUrl, string screenshotsDirectory)
    {
        Driver = driver;
        BaseUrl = baseUrl.TrimEnd('/');
        ScreenshotsDirectory = screenshotsDirectory;
        Wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));
    }

    protected static By ByTestId(string testId) => By.CssSelector($"[data-testid='{testId}']");

    protected void NavigateTo(string relativePath)
    {
        var path = relativePath.StartsWith('/') ? relativePath : "/" + relativePath;
        Driver.Navigate().GoToUrl(BaseUrl + path);
        WaitForDocumentReady();
    }

    protected void WaitForDocumentReady()
    {
        Wait.Until(d =>
        {
            var state = ((IJavaScriptExecutor)d).ExecuteScript("return document.readyState")?.ToString();
            return string.Equals(state, "complete", StringComparison.OrdinalIgnoreCase);
        });
    }

    protected IWebElement WaitForElement(By by)
    {
        return Wait.Until(d =>
        {
            var elements = d.FindElements(by);
            return elements.FirstOrDefault(e => e.Displayed);
        }) ?? throw new NoSuchElementException($"Елемент не знайдено або не видимий: {by}");
    }

    protected IWebElement WaitForTestId(string testId) => WaitForElement(ByTestId(testId));

    protected void ClearAndType(string testId, string value)
    {
        var input = WaitForTestId(testId);
        input.Clear();
        if (!string.IsNullOrEmpty(value))
        {
            input.SendKeys(value);
        }
    }

    protected void SetInputValueViaJs(string testId, string value)
    {
        var input = WaitForTestId(testId);
        ((IJavaScriptExecutor)Driver).ExecuteScript(
            "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('input', { bubbles: true })); arguments[0].dispatchEvent(new Event('change', { bubbles: true }));",
            input,
            value);
    }

    protected void SelectByValue(string testId, string value)
    {
        var select = new SelectElement(WaitForTestId(testId));
        select.SelectByValue(value);
    }

    protected void SelectByText(string testId, string text)
    {
        var select = new SelectElement(WaitForTestId(testId));
        select.SelectByText(text);
    }

    public bool HasSuccessAlert() => Driver.FindElements(ByTestId("alert-success")).Any(e => e.Displayed);
    public bool HasWarningAlert() => Driver.FindElements(ByTestId("alert-warning")).Any(e => e.Displayed);
    public bool HasErrorAlert() => Driver.FindElements(ByTestId("alert-error")).Any(e => e.Displayed);

    public string GetSuccessAlertText() => WaitForTestId("alert-success").Text.Trim();
    public string GetWarningAlertText() => WaitForTestId("alert-warning").Text.Trim();
    public string GetErrorAlertText() => WaitForTestId("alert-error").Text.Trim();

    public string SaveScreenshot(string fileName)
    {
        WaitForDocumentReady();
        Directory.CreateDirectory(ScreenshotsDirectory);
        var fullPath = Path.Combine(ScreenshotsDirectory, fileName);
        var screenshot = ((ITakesScreenshot)Driver).GetScreenshot();
        screenshot.SaveAsFile(fullPath);
        return fullPath;
    }

    public static decimal ParseMoney(string formatted)
    {
        var cleaned = Regex.Replace(formatted, @"[^\d\-.,]", string.Empty);
        cleaned = cleaned.Replace(",", ".");
        // Якщо залишилось кілька крапок (роздільники тисяч), лишаємо лише останню як десяткову
        var lastDot = cleaned.LastIndexOf('.');
        if (lastDot > 0)
        {
            var intPart = cleaned[..lastDot].Replace(".", string.Empty);
            var fracPart = cleaned[(lastDot + 1)..];
            cleaned = $"{intPart}.{fracPart}";
        }

        return decimal.Parse(cleaned, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }
}
