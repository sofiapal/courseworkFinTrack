using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace FinTrack.SeleniumTests.Fixtures;

public sealed class WebServerFixture : IDisposable
{
    private readonly Process _serverProcess;
    private readonly string _dbPath;
    private readonly List<string> _serverLogs = new();
    private bool _disposed;

    public string BaseUrl { get; }
    public string ScreenshotsDirectory { get; }
    public IWebDriver Driver { get; }

    public WebServerFixture()
    {
        var repoRoot = FindRepositoryRoot();
        var webProjectDir = Path.Combine(repoRoot, "src", "FinTrack.Web");
        var webDllPath = Path.Combine(AppContext.BaseDirectory, "FinTrack.Web.dll");

        if (!File.Exists(webDllPath))
        {
            webDllPath = Path.Combine(webProjectDir, "bin", "Debug", "net9.0", "FinTrack.Web.dll");
        }

        if (!File.Exists(webDllPath))
        {
            throw new FileNotFoundException($"Не знайдено збірку FinTrack.Web.dll за шляхом: {webDllPath}");
        }

        ScreenshotsDirectory = Path.Combine(repoRoot, "docs", "screenshots");
        Directory.CreateDirectory(ScreenshotsDirectory);

        var port = GetAvailablePort(5199);
        BaseUrl = $"http://127.0.0.1:{port}";
        _dbPath = Path.Combine(Path.GetTempPath(), $"fintrack_selenium_{Guid.NewGuid():N}.db");

        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"\"{webDllPath}\" --urls \"{BaseUrl}\" --contentroot \"{webProjectDir}\"",
            WorkingDirectory = webProjectDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
        startInfo.Environment["ConnectionStrings__DefaultConnection"] = $"Data Source={_dbPath}";

        _serverProcess = new Process { StartInfo = startInfo };
        _serverProcess.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                lock (_serverLogs) { _serverLogs.Add(e.Data); }
            }
        };
        _serverProcess.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                lock (_serverLogs) { _serverLogs.Add("[ERR] " + e.Data); }
            }
        };

        if (!_serverProcess.Start())
        {
            throw new InvalidOperationException("Не вдалося запустити процес FinTrack.Web.");
        }

        _serverProcess.BeginOutputReadLine();
        _serverProcess.BeginErrorReadLine();

        WaitForServerReadyAsync(BaseUrl, TimeSpan.FromSeconds(30)).GetAwaiter().GetResult();

        Driver = CreateChromeDriver();
    }

    private static IWebDriver CreateChromeDriver()
    {
        var options = new ChromeOptions
        {
            BinaryLocation = "/usr/bin/chromium"
        };
        options.AddArgument("--headless=new");
        options.AddArgument("--no-sandbox");
        options.AddArgument("--disable-dev-shm-usage");
        options.AddArgument("--disable-gpu");
        options.AddArgument("--window-size=1440,900");
        options.AddArgument("--lang=uk-UA");

        var service = ChromeDriverService.CreateDefaultService("/usr/bin", "chromedriver");
        service.SuppressInitialDiagnosticInformation = true;
        service.HideCommandPromptWindow = true;

        var driver = new ChromeDriver(service, options, TimeSpan.FromSeconds(60));
        driver.Manage().Window.Size = new System.Drawing.Size(1440, 900);
        driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(30);
        return driver;
    }

    private async Task WaitForServerReadyAsync(string url, TimeSpan timeout)
    {
        using var httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline)
        {
            if (_serverProcess.HasExited)
            {
                string logs;
                lock (_serverLogs) { logs = string.Join(Environment.NewLine, _serverLogs); }
                throw new InvalidOperationException(
                    $"FinTrack.Web завершився завчасно з кодом {_serverProcess.ExitCode}.\nЛоги:\n{logs}");
            }

            try
            {
                var response = await httpClient.GetAsync(url);
                if (response.StatusCode == HttpStatusCode.OK)
                {
                    return;
                }
            }
            catch
            {
                // Сервер ще піднімається
            }

            await Task.Delay(250);
        }

        string timeoutLogs;
        lock (_serverLogs) { timeoutLogs = string.Join(Environment.NewLine, _serverLogs); }
        throw new TimeoutException($"FinTrack.Web не відповів HTTP 200 за {timeout.TotalSeconds}s на {url}.\nЛоги:\n{timeoutLogs}");
    }

    private static int GetAvailablePort(int preferredPort)
    {
        try
        {
            using var preferred = new TcpListener(IPAddress.Loopback, preferredPort);
            preferred.Start();
            preferred.Stop();
            return preferredPort;
        }
        catch
        {
            using var fallback = new TcpListener(IPAddress.Loopback, 0);
            fallback.Start();
            var port = ((IPEndPoint)fallback.LocalEndpoint).Port;
            fallback.Stop();
            return port;
        }
    }

    private static string FindRepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "FinTrack.sln")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Не вдалося знайти кореневу папку репозиторію з FinTrack.sln.");
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        try
        {
            Driver.Quit();
            Driver.Dispose();
        }
        catch
        {
            // Ігноруємо помилки закриття браузера
        }

        try
        {
            if (!_serverProcess.HasExited)
            {
                _serverProcess.Kill(entireProcessTree: true);
                _serverProcess.WaitForExit(5000);
            }
            _serverProcess.Dispose();
        }
        catch
        {
            // Ігноруємо помилки зупинки процесу
        }

        TryDeleteFile(_dbPath);
        TryDeleteFile(_dbPath + "-wal");
        TryDeleteFile(_dbPath + "-shm");
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Ігноруємо помилки очищення тимчасової БД
        }
    }
}

[CollectionDefinition("Selenium")]
public sealed class SeleniumCollection : ICollectionFixture<WebServerFixture>
{
}
