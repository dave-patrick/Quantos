using System.IO.Pipes;

namespace Quantos.Client;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var paths = ClientPaths.Resolve(Arg(args, "--client-data"));
        AppDomain.CurrentDomain.UnhandledException += (_, e) => paths.Log("Fatal: " + e.ExceptionObject);
        // Before anything loads from them (PowerShell's modules): see PackedFolders.
        PackedFolders.EnsureUnpacked(ClientPaths.AppDirectory, paths.Log);

        if (args.Contains("--background"))
        {
            var ok = BackendConnection.EnsureBackgroundStartedAsync(paths).GetAwaiter().GetResult();
            return ok ? 0 : 1;
        }

        ApplicationConfiguration.Initialize();

        if (args.Contains("--selfcheck"))
        {
            if (args.Contains("--quiet"))
            {
                // Writes the report to client-data\logs and exits; for scripted or IT-run checks.
                // WebView2 needs the UI thread, so run the checks inside a hidden window's message loop.
                var exit = 2;
                var host = new Form { ShowInTaskbar = false, WindowState = FormWindowState.Minimized, Opacity = 0 };
                host.Load += async (_, _) =>
                {
                    try
                    {
                        var report = await SelfCheck.RunAsync(paths);
                        exit = report.Contains("[FAIL]") ? 1 : 0;
                        paths.Log("Self-check finished" + (exit == 1 ? " with failures" : ""));
                    }
                    catch (Exception ex) { paths.Log("Self-check crashed: " + ex); }
                    host.Close();
                };
                Application.Run(host);
                return exit;
            }
            SelfCheck.RunAndShow(paths, null).GetAwaiter().GetResult();
            return 0;
        }

        // One live client window per user; a second launch brings a responsive instance forward,
        // while a dead/zombie OS process that no longer answers will not block starting a new one.
        var pipeName = "Quantos.Client.Show." + Environment.UserName;
        if (args.Contains("--after-update"))
        {
            var deadline = Environment.TickCount64 + 30_000;
            while (Environment.TickCount64 < deadline && TrySignalExisting(pipeName, 250))
                Thread.Sleep(250);
        }
        else if (TrySignalExisting(pipeName, 400))
        {
            return 0;
        }

        var form = new MainForm(paths, ClientPrefs.Load(paths));
        using var stopPipe = new CancellationTokenSource();
        var watcher = new Thread(() => ListenForShow(pipeName, () =>
        {
            if (form.IsHandleCreated) form.BeginInvoke(form.ShowMain);
        }, stopPipe.Token))
        { IsBackground = true, Name = "quantos-show" };
        watcher.Start();

        Application.ThreadException += (_, e) => paths.Log("Unhandled: " + e.Exception);
        Application.Run(form);
        stopPipe.Cancel();
        return 0;
    }

    internal static bool TrySignalExisting(string pipeName, int timeoutMs = 400)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            client.Connect(timeoutMs);
            var buf = new byte[] { 1 };
            using var cts = new CancellationTokenSource(1000);
            client.WriteAsync(buf, cts.Token).AsTask().GetAwaiter().GetResult();
            client.FlushAsync(cts.Token).GetAwaiter().GetResult();
            var read = client.ReadAsync(buf, cts.Token).AsTask().GetAwaiter().GetResult();
            return read == 1 && buf[0] == 1;
        }
        catch
        {
            return false;
        }
    }

    internal static void ListenForShow(string pipeName, Action onShow, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var server = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                server.WaitForConnectionAsync(ct).GetAwaiter().GetResult();
                var b = server.ReadByte();
                if (b == 1) onShow();
                server.WriteByte(1);
                server.Flush();
            }
            catch (OperationCanceledException) { break; }
            catch (IOException) { if (ct.IsCancellationRequested) break; Thread.Sleep(100); }
            catch { if (ct.IsCancellationRequested) break; }
        }
    }

    private static string? Arg(string[] args, string name)
    {
        var i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
    }
}
