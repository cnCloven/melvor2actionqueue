namespace MelvorLauncher;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Contains("--layout-check"))
        {
            Environment.Exit(LayoutCheck.Run());
            return;
        }

        Application.Run(new MainForm());
    }
}
