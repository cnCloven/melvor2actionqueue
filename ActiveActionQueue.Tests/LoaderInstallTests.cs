using System.IO.Compression;
using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public sealed class LoaderInstallTests
{
    [Fact]
    public void CopyFrom_PutsLoaderBesideExe_AndLeavesGameFiles()
    {
        var root = Directory.CreateTempSubdirectory("melvor-loader");
        try
        {
            var payload = Path.Combine(root.FullName, "payload");
            var game = Path.Combine(root.FullName, "game");
            WritePayload(payload, dll: new byte[] { 1, 2, 3 });
            Directory.CreateDirectory(Path.Combine(payload, "mods", "ExampleMod"));
            File.WriteAllText(Path.Combine(payload, "mods", "ExampleMod", "ExampleMod.dll"), "nope");

            Directory.CreateDirectory(Path.Combine(game, "data_GamesByMalcs.Melvor2_windows_x86_64"));
            File.WriteAllBytes(Path.Combine(game, "Melvor2.exe"), new byte[] { 9 });
            var gameDll = Path.Combine(game, "data_GamesByMalcs.Melvor2_windows_x86_64", "GamesByMalcs.Melvor2.dll");
            File.WriteAllBytes(gameDll, new byte[] { 8 });

            Assert.False(LoaderInstall.IsReady(game));
            var result = LoaderInstall.CopyFrom(game, payload);
            Assert.True(result.Ok);
            Assert.True(LoaderInstall.IsReady(game));
            Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(game, LoaderInstall.FolderName, LoaderInstall.DllName)));
            Assert.Contains("MelvorLoader", File.ReadAllText(Path.Combine(game, LoaderInstall.OverrideName)));
            Assert.Equal(new byte[] { 9 }, File.ReadAllBytes(Path.Combine(game, "Melvor2.exe")));
            Assert.Equal(new byte[] { 8 }, File.ReadAllBytes(gameDll));
            Assert.False(Directory.Exists(Path.Combine(game, "mods")));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void CopyFrom_IncompletePayload_WritesNothing()
    {
        var root = Directory.CreateTempSubdirectory("melvor-loader-missing");
        try
        {
            var payload = Path.Combine(root.FullName, "payload");
            var game = Path.Combine(root.FullName, "game");
            Directory.CreateDirectory(payload);
            Directory.CreateDirectory(game);
            File.WriteAllText(Path.Combine(payload, LoaderInstall.OverrideName), "x");

            var result = LoaderInstall.CopyFrom(game, payload);
            Assert.False(result.Ok);
            Assert.Equal("加载器产物不完整", result.Error);
            Assert.False(File.Exists(Path.Combine(game, LoaderInstall.OverrideName)));
            Assert.False(LoaderInstall.IsReady(game));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void ExtractZip_ThenCopy_InstallsLoader_AndSkipsExampleMod()
    {
        var root = Directory.CreateTempSubdirectory("melvor-loader-zip");
        try
        {
            using var buffer = new MemoryStream();
            using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
            {
                WriteEntry(zip, LoaderInstall.OverrideName, "[dotnet]\nproject/assembly_name=\"MelvorLoader\"\n");
                WriteEntry(zip, LoaderInstall.FolderName + "/" + LoaderInstall.DllName, "dll");
                WriteEntry(zip, "mods/ExampleMod/ExampleMod.dll", "nope");
            }

            buffer.Position = 0;
            var payload = Path.Combine(root.FullName, "payload");
            Assert.True(LoaderInstall.ExtractZip(buffer, payload));
            var game = Path.Combine(root.FullName, "game");
            Directory.CreateDirectory(game);
            var copied = LoaderInstall.CopyFrom(game, payload);
            Assert.True(copied.Ok);
            Assert.True(LoaderInstall.IsReady(game));
            Assert.False(File.Exists(Path.Combine(game, "mods", "ExampleMod", "ExampleMod.dll")));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void MissingLoader_BlocksAdd_AndSaysSo()
    {
        var state = QueueUiState.Create(new GameLocation("C:\\game\\Melvor2.exe", null), true, true, true, loaderPresent: false);
        Assert.False(state.AddEnabled);
        Assert.Equal(LoaderInstall.MissingReason, state.Reason);
    }

    static void WritePayload(string payload, byte[] dll)
    {
        Directory.CreateDirectory(Path.Combine(payload, LoaderInstall.FolderName));
        File.WriteAllText(Path.Combine(payload, LoaderInstall.OverrideName), "[dotnet]\nproject/assembly_name=\"MelvorLoader\"\n");
        File.WriteAllBytes(Path.Combine(payload, LoaderInstall.FolderName, LoaderInstall.DllName), dll);
    }

    static void WriteEntry(ZipArchive zip, string name, string text)
    {
        var entry = zip.CreateEntry(name);
        using var writer = new StreamWriter(entry.Open());
        writer.Write(text);
    }
}
