public static class StartupHook
{
    public static void Initialize()
    {
        try
        {
            string? dir = Path.GetDirectoryName(typeof(StartupHook).Assembly.Location);
            if (string.IsNullOrEmpty(dir))
            {
                return;
            }

            string path = Path.Combine(dir, "plugin.log");
            File.AppendAllText(path, $"{DateTimeOffset.Now:O} startup hook loaded{Environment.NewLine}");
        }
        catch
        {
            // A throw here aborts the process. The hook only writes its own log.
        }
    }
}
