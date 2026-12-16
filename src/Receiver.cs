using System.Diagnostics;
using System.Text;

namespace PocketPane;

internal sealed class Receiver(Control owner) : IDisposable
{
    private Process? worker;
    private readonly Process shell = Process.GetCurrentProcess();
    private TimeSpan previous;
    private long sampled;
    public event Action<string>? Message;
    public string Code { get; private set; } = "";

    public void Start(nint handle)
    {
        string root = AppContext.BaseDirectory;
        string runtime = File.ReadAllText(Path.Combine(root, "runtime.txt")).Trim();
        if (!Directory.Exists(Path.Combine(runtime, "bin"))) throw new DirectoryNotFoundException();
        var info = new ProcessStartInfo(Path.Combine(root, "PocketPane.Receiver.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
            RedirectStandardInput = true, RedirectStandardError = true, WorkingDirectory = root,
            Arguments = "-n PocketPane -nh -pw -p 35000 -fps 60 -reset 12 -vs d3d11videosink -as wasapisink"
        };
        info.Environment["POCKETPANE_HWND"] = handle.ToString();
        info.Environment["PATH"] = Path.Combine(runtime, "bin") + ";" + Environment.SystemDirectory;
        info.Environment["GST_PLUGIN_SYSTEM_PATH_1_0"] = Path.Combine(runtime, "lib", "gstreamer-1.0");
        info.Environment["GST_PLUGIN_PATH_1_0"] = "";
        var p = new Process { StartInfo = info, EnableRaisingEvents = true };
        void Send(string line)
        {
            if (owner.IsDisposed || !owner.IsHandleCreated) return;
            try { owner.BeginInvoke(() => { if (worker == p) Message?.Invoke(line); }); }
            catch (InvalidOperationException) { /* Closing */ }
        }
        p.OutputDataReceived += (_, e) => { if (e.Data != null) Send(e.Data); };
        p.Exited += (_, _) => Send("exit");
        if (!p.Start()) throw new IOException();
        worker = p;
        Code = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        p.StandardInput.WriteLine(Code);
        p.StandardInput.Close();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        sampled = Environment.TickCount64;
        previous = shell.TotalProcessorTime;
    }

    public string Sample()
    {
        if (worker == null || worker.HasExited) return "";
        try
        {
            shell.Refresh();
            worker.Refresh();
            long now = Environment.TickCount64;
            var cpu = shell.TotalProcessorTime + worker.TotalProcessorTime;
            var load = (cpu - previous).TotalMilliseconds * 100 / Math.Max(1, now - sampled) / Environment.ProcessorCount;
            previous = cpu;
            sampled = now;
            return $"{load:F1}% CPU   {(shell.WorkingSet64 + worker.WorkingSet64) / 1048576} MiB";
        }
        catch (InvalidOperationException) { return ""; }
    }

    public async Task Stop()
    {
        var p = worker;
        worker = null;
        if (p == null) return;
        using (p)
        {
            if (!p.HasExited) p.Kill();
            await p.WaitForExitAsync();
        }
    }

    public void Dispose()
    {
        _ = Stop();
        shell.Dispose();
    }
}
