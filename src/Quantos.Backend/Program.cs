using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text.Json.Serialization;
using Microsoft.Extensions.FileProviders;
using Quantos.Backend.Api;
using Quantos.Backend.Hosting;
using Quantos.Core;
using Quantos.Core.Security;
using Quantos.Core.Storage;

namespace Quantos.Backend;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        BackendOptions options;
        try { options = BackendOptions.Parse(args); }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); Console.Error.WriteLine(BackendOptions.Usage); return 2; }
        if (options.Help) { Console.WriteLine(BackendOptions.Usage); return 0; }

        var paths = QuantosPaths.Resolve(options.ClientData);

        if (options.SelfCheck)
        {
            var results = SelfCheck.Run(paths);
            SelfCheck.Print(results, Console.Out);
            return results.Any(r => r.Status == "fail") ? 1 : 0;
        }

        paths.EnsureCreated();

        // Serialize startup per client-data folder so concurrent background launches (e.g., two MCP agents
        // starting at once) never race to start two writers. A FileStream lock has no thread affinity across awaits.
        var lockPath = Path.Combine(paths.Settings, "backend.start.lock");
        FileStream? startLock = null;
        var lockDeadline = DateTime.UtcNow.AddSeconds(30);
        while (startLock is null && DateTime.UtcNow < lockDeadline)
        {
            try { startLock = new FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { await Task.Delay(100); }
        }

        WebApplication app;
        try
        {
            // One backend per client-data folder: hand off to a running one instead of starting a second writer.
            var existing = Discovery.Read(paths);
            if (existing is not null && await Discovery.IsAliveAsync(existing))
            {
                Console.WriteLine($"Quantos is already running at {existing.Url} (process {existing.Pid}).");
                if (options.OpenBrowser) await NativeControl.OpenBrowserAsync(paths.ClientData, existing.Pid, Core.Agents.McpService.AppDirectory());
                return 0;
            }

            app = Build(args, options, paths);
            await app.StartAsync();
        }
        finally
        {
            startLock?.Dispose();
        }

        await app.WaitForShutdownAsync();
        await app.DisposeAsync();
        return 0;
    }

    public static WebApplication Build(string[] args, BackendOptions options, QuantosPaths paths, AccessTokens? tokens = null, Action<IServiceCollection>? configureServices = null)
    {
        var settings = ClientSettings.Load(paths);
        var port = PickPort(options.Port ?? settings.Port ?? BackendOptions.DefaultPort);

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = [], ContentRootPath = AppContext.BaseDirectory });
        builder.WebHost.UseKestrel(k =>
        {
            k.Limits.MaxRequestBodySize = 210L * 1024 * 1024;
            k.Listen(IPAddress.Loopback, port); // local machine only (BUILD-PLAN section 10.6)
            k.AddServerHeader = false;
        });
        builder.Logging.AddProvider(new FileLoggerProvider(paths.Logs));
        // Request logging would record the query string of the Google sign-in redirect (code and state). Not left to appsettings.json,
        // which the Android build does not carry.
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
        builder.Services.ConfigureHttpJsonOptions(o =>
        {
            o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
        });
        builder.Services.Configure<HostOptions>(o => o.ShutdownTimeout = TimeSpan.FromSeconds(5));
        builder.Services.AddSingleton(paths);
        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton(tokens ?? new AccessTokens());
        builder.Services.AddSingleton<ClientCredentials>();
        builder.Services.AddSingleton(new ServerAddress { Port = port });
        builder.Services.AddSingleton<VaultHost>();
        builder.Services.AddSingleton(new Quantos.Core.Updates.UpdateService(Api.SystemEndpoints.Version, paths.ClientData));
        builder.Services.AddSingleton<ClientPresence>();
        builder.Services.AddSingleton<SyncCoordinator>();
        builder.Services.AddSingleton<FolderBridgeCoordinator>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<FolderBridgeCoordinator>());
        builder.Services.AddHostedService(sp => sp.GetRequiredService<SyncCoordinator>());
        builder.Services.AddSingleton(Quantos.Core.GoogleTasks.BuiltInGoogleClient.Load());
        builder.Services.AddSingleton(new Quantos.Core.GoogleTasks.GoogleTasksSettingsStore(paths.Settings));
        builder.Services.AddSingleton(new Quantos.Core.GoogleTasks.GoogleOAuth(new HttpClient { Timeout = TimeSpan.FromSeconds(30) }));
        builder.Services.AddSingleton<Quantos.Core.GoogleTasks.IGoogleTasksApiFactory>(sp =>
            new GoogleTasksApiFactory(new HttpClient(), sp.GetRequiredService<Quantos.Core.GoogleTasks.GoogleOAuth>(), sp.GetRequiredService<Quantos.Core.GoogleTasks.GoogleTasksSettingsStore>()));
        builder.Services.AddSingleton<GoogleTasksCoordinator>();
        builder.Services.AddHostedService(sp => sp.GetRequiredService<GoogleTasksCoordinator>());
        configureServices?.Invoke(builder.Services);
        builder.Services.AddHostedService(sp => new NativeControlServer(paths, sp.GetRequiredService<ServerAddress>(), sp.GetRequiredService<AccessTokens>(), sp.GetRequiredService<ILogger<NativeControlServer>>()));

        var app = builder.Build();
        var log = app.Services.GetRequiredService<ILogger<VaultHost>>();
        var host = app.Services.GetRequiredService<VaultHost>();
        if (options.DevelopmentCli)
        {
#if DEBUG
            var credentialFile = ClientCredentialFile.PathFor(paths.ClientData, "Cli", "cli");
            var credentials = app.Services.GetRequiredService<ClientCredentials>();
            var cached = ClientCredentialFile.Read(credentialFile);
            if (cached is null || credentials.Authenticate(cached.Token)?.Kind != ActorKind.Cli)
                ClientCredentialFile.Write(credentialFile, new("Cli", "cli", credentials.Issue(ActorKind.Cli, "cli").Token));
            log.LogWarning("Explicit development CLI access enabled for this Debug backend. Do not use it with your personal vault.");
#else
            throw new InvalidOperationException("Development CLI access is supported only by a Debug backend.");
#endif
        }

        app.Use(HandleErrors);
        app.UseMiddleware<RequestSecurity>();

        var files = new ManifestEmbeddedFileProvider(typeof(Program).Assembly, "wwwroot");
        app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = files,
            OnPrepareResponse = ctx =>
            {
                // Hashed assets can be cached; the shell must always be fresh.
                ctx.Context.Response.Headers.CacheControl = ctx.File.Name.EndsWith(".html") ? "no-store" : "public, max-age=31536000, immutable";
            }
        });

        NodeEndpoints.Map(app);
        SystemEndpoints.Map(app);
        TaskEndpoints.Map(app);
        VaultEndpoints.Map(app);
        StructureEndpoints.Map(app);
        RelationEndpoints.Map(app);
        ExtensibilityEndpoints.Map(app);
        AiEndpoints.Map(app);
        BackupEndpoints.Map(app);
        ReplaceEndpoints.Map(app);
        FocusEndpoints.Map(app);
        HabitEndpoints.Map(app);
        PlanningEndpoints.Map(app);
        UpdateEndpoints.Map(app);
        SyncEndpoints.Map(app);
        FolderBridgeEndpoints.Map(app);
        ImportEndpoints.Map(app);
        GoogleTasksEndpoints.Map(app);
        McpHttpEndpoints.Map(app);
        app.MapFallback("/api/{**rest}", () => Results.NotFound(new { error = "No such endpoint." }));
        app.MapFallback(async ctx =>
        {
            // Client-side routes all load the shell.
            ctx.Response.ContentType = "text/html; charset=utf-8";
            ctx.Response.Headers.CacheControl = "no-store";
            await using var stream = files.GetFileInfo("index.html").CreateReadStream();
            await stream.CopyToAsync(ctx.Response.Body);
        });

        var vaultPath = options.Vault ?? settings.VaultPath;
        if (vaultPath is not null)
        {
            try { host.Open(vaultPath); }
            catch (Exception ex) { log.LogError(ex, "Couldn't open vault {Vault}", vaultPath); }
        }

        var address = app.Services.GetRequiredService<ServerAddress>();
        var accessTokens = app.Services.GetRequiredService<AccessTokens>();
        app.Lifetime.ApplicationStarted.Register(() =>
        {
            Discovery.Write(paths, new DiscoveryInfo(port, Environment.ProcessId, accessTokens.LaunchToken, address.Url, host.Session?.Vault.Root, DateTimeOffset.Now, SystemEndpoints.Version));
            log.LogInformation("Quantos backend listening on {Url}", address.Url);
            Console.WriteLine($"Quantos backend {SystemEndpoints.Version} listening on {address.Url}");
            if (options.OpenBrowser) OpenBrowser(address.Url, accessTokens);
        });
        app.Lifetime.ApplicationStopping.Register(() =>
        {
            Discovery.Remove(paths, Environment.ProcessId);
            host.Dispose();
            log.LogInformation("Quantos backend stopped");
        });

        if (options.ParentPid is { } parent) WatchParent(parent, app.Lifetime);
        StartReminderLoop(host, log, app.Lifetime.ApplicationStopping);
        return app;
    }

    private static async Task HandleErrors(HttpContext ctx, Func<Task> next)
    {
        try { await next(); }
        catch (Exception ex) when (!ctx.Response.HasStarted)
        {
            var (status, body) = ex switch
            {
                QuantosException q => (q.Status, (object)new { error = q.Message }),
                ApprovalRequiredException a => (StatusCodes.Status428PreconditionRequired, new { error = a.Message, approval = a.Approval }),
                PermissionDeniedException p => (StatusCodes.Status403Forbidden, new { error = p.Message }),
                VaultLockedException v => (StatusCodes.Status409Conflict, new { error = v.Message }),
                BadHttpRequestException b => (b.StatusCode, new { error = b.Message }),
                FormatException f => (StatusCodes.Status400BadRequest, new { error = f.Message }),
                ArgumentException a => (StatusCodes.Status400BadRequest, new { error = a.Message }),
                UnauthorizedAccessException u => (StatusCodes.Status403Forbidden, new { error = u.Message }),
                IOException io => (StatusCodes.Status503ServiceUnavailable, new { error = "The file system refused the operation: " + io.Message }),
                _ => (StatusCodes.Status500InternalServerError, new { error = "Unexpected error: " + ex.Message })
            };
            if (status >= 500) ctx.RequestServices.GetRequiredService<ILogger<VaultHost>>().LogError(ex, "Request {Path} failed", ctx.Request.Path);
            ctx.Response.StatusCode = status;
            await ctx.Response.WriteAsJsonAsync(body);
        }
    }

    /// <summary>Checks reminders every 20 seconds. A missed reminder (sleep, restart) fires on the next tick.</summary>
    private static void StartReminderLoop(VaultHost host, ILogger log, CancellationToken stopping)
    {
        _ = Task.Run(async () =>
        {
            while (!stopping.IsCancellationRequested)
            {
                try { host.Session?.Reminders.Tick(); }
                catch (Exception ex) { log.LogWarning(ex, "Reminder check failed"); }
                try { await Task.Delay(TimeSpan.FromSeconds(20), stopping); } catch (OperationCanceledException) { }
            }
        }, stopping);
    }

    private static int PickPort(int preferred)
    {
        foreach (var candidate in new[] { preferred, 0 })
        {
            try
            {
                var listener = new TcpListener(IPAddress.Loopback, candidate);
                listener.Start();
                var port = ((IPEndPoint)listener.LocalEndpoint).Port;
                listener.Stop();
                return port;
            }
            catch (SocketException) { }
        }
        throw new InvalidOperationException("No local port is available.");
    }

    private static void WatchParent(int pid, IHostApplicationLifetime lifetime)
    {
        try
        {
            var parent = Process.GetProcessById(pid);
            parent.EnableRaisingEvents = true;
            parent.Exited += (_, _) => lifetime.StopApplication();
        }
        catch (ArgumentException) { lifetime.StopApplication(); }
    }

    /// <summary>The owning process can open a browser without exposing native authority in discovery.</summary>
    private static void OpenBrowser(string url, AccessTokens tokens)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url + "auth/open?code=" + tokens.IssueCode(SessionKind.Browser)) { UseShellExecute = true });
        }
        catch (Exception ex) { Console.Error.WriteLine("Couldn't open the browser: " + ex.Message); }
    }

}
