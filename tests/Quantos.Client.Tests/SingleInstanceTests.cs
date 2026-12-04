using Xunit;

namespace Quantos.Client.Tests;

public sealed class SingleInstanceTests
{
    [Fact]
    public void Unresponsive_or_absent_instance_does_not_block_new_launch()
    {
        var pipe = "Quantos.Client.Test." + Guid.NewGuid().ToString("N");
        Assert.False(Program.TrySignalExisting(pipe, timeoutMs: 100));
    }

    [Fact]
    public void Live_instance_receives_show_signal_and_acknowledges()
    {
        var pipe = "Quantos.Client.Test." + Guid.NewGuid().ToString("N");
        using var cts = new CancellationTokenSource();
        using var shown = new ManualResetEventSlim(false);
        var listener = new Thread(() => Program.ListenForShow(pipe, () => shown.Set(), cts.Token)) { IsBackground = true };
        listener.Start();

        try
        {
            var signaled = false;
            for (var i = 0; i < 20 && !signaled; i++)
            {
                signaled = Program.TrySignalExisting(pipe, timeoutMs: 250);
                if (!signaled) Thread.Sleep(50);
            }
            Assert.True(signaled);
            Assert.True(shown.Wait(TimeSpan.FromSeconds(2)));
        }
        finally
        {
            cts.Cancel();
            listener.Join(TimeSpan.FromSeconds(2));
        }
    }
}
