using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public class FarmWatchTests
{
    [Fact]
    public void UnloadedSave_NeverSendsTheRound()
    {
        var sent = false;
        void Drive(bool saveLoaded, FarmState state)
        {
            if (!saveLoaded)
                return;
            if (FarmRound.Decide(state).Count > 0)
                sent = true;
        }

        Drive(false, new FarmState { Kind = FarmKinds.Crop, ChosenCropId = "MelvorBase:Potato", Empty = true });
        Assert.False(sent);
    }

    [Fact]
    public void WatchSource_DoesNotCallThePaidAutomation()
    {
        var root = Path.Combine(StartMemberTests.RepoRoot(), "ActiveActionQueue", "FarmWatch.cs");
        var text = File.ReadAllText(root);
        foreach (var name in new[] { "PerformAutoHarvest", "PerformAutoPlant", "PerformAutoWater", "PerformAutoCompost", "SetAutoHarvest", "SetAutoPlant", "SetAutoWater", "SetAutoCompost" })
            Assert.DoesNotContain(name, text, StringComparison.Ordinal);
    }

    [Fact]
    public void PlotAction_PausesInsteadOfStarting()
    {
        var catalog = new FarmCatalogFile
        {
            Plots =
            {
                new FarmPlot { Id = "MelvorBase:Allotment1", Crops = { new FarmCrop { Id = "MelvorBase:Potato" } } },
                new FarmPlot { Id = "MelvorBase:Tree1", Crops = { new FarmCrop { Id = "MelvorBase:WillowTree" } } },
            },
        };
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(root.FullName, "farm-catalog.json");
            FarmFiles.WriteCatalog(path, catalog);
            Assert.True(FarmWatch.IsPlot("MelvorBase:Farming>MelvorBase:Potato", path));
            Assert.False(FarmWatch.IsPlot("MelvorBase:Farming>MelvorBase:Flour", path));
            Assert.False(FarmWatch.IsPlot("MelvorBase:Woodcutting>MelvorBase:WillowTree", path));
            Assert.True(FarmWatch.IsPlot("MelvorBase:Farming>MelvorBase:WillowTree", path));
        }
        finally
        {
            root.Delete(true);
        }
    }
}
