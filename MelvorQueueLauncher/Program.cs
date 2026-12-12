using System.Reflection;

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
        if (args.Contains("--farm-page-check"))
        {
            Environment.Exit(FarmPageCheck.Run());
            return;
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => RunLog.Line("界面线程异常 " + e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => RunLog.Line("未处理异常 " + e.ExceptionObject);
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        RunLog.Line("启动 版本 " + version + " 系统 " + Environment.OSVersion + " 目录 " + AppContext.BaseDirectory);
        Application.Run(new MainForm());
    }
}
