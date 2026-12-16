namespace PocketPane;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var single = new Mutex(true, @"Local\PocketPane.Alpha", out bool first);
        if (!first) return;
        using var window = new Pane();
        Application.Run(window);
    }
}
