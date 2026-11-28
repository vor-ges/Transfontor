namespace Tramsfontor;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // 二重起動するとフックとホットキーが重複するので、既に常駐中なら何もしない。
        using var mutex = new Mutex(true, @"Local\Tramsfontor.SingleInstance", out var createdNew);
        if (!createdNew)
        {
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm(showWelcome: args.Contains("--first-run")));
    }
}
