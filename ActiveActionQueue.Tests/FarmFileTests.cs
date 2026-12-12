using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public class FarmFileTests
{
    [Fact]
    public void ChoosingACrop_DoesNotTouchTheQueue_OrLandInSaves()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var mod = Path.Combine(root.FullName, "mods", "ActiveActionQueue");
            var planPath = Path.Combine(mod, "plans.json");
            var plan = new QueuePlan
            {
                Started = true,
                Index = 1,
                Paused = true,
                Items = { new PlanItem { ActionId = "MelvorBase:Cooking>MelvorBase:PotatoSoup", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 3 } } },
            };
            PlanStore.Write(planPath, plan);
            var before = File.ReadAllText(planPath);

            var catalog = new FarmCatalogFile
            {
                Plots =
                {
                    new FarmPlot { Id = "MelvorBase:Allotment1", Name = "菜地 1", Crops = { new FarmCrop { Id = "MelvorBase:Potato", Name = "土豆" } } },
                },
            };
            var catalogPath = Path.Combine(mod, "farm-catalog.json");
            FarmFiles.WriteCatalog(catalogPath, catalog);

            var choicesPath = Path.Combine(mod, "farm-choices.json");
            var chosen = FarmFiles.Choose(FarmFiles.ReadCatalog(catalogPath), new FarmChoicesFile(), "MelvorBase:Allotment1", "MelvorBase:Potato");
            FarmFiles.WriteChoices(choicesPath, chosen);

            Assert.Equal(before, File.ReadAllText(planPath));
            var read = FarmFiles.ReadChoices(choicesPath);
            Assert.Equal("MelvorBase:Potato", read.Plots.Single().CropId);
            Assert.DoesNotContain(Directory.EnumerateFiles(root.FullName, "*", SearchOption.AllDirectories), path => path.Contains(Path.DirectorySeparatorChar + "saves" + Path.DirectorySeparatorChar));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void EmptyChoice_IsNotWritten_AndMissingCatalog_KeepsNothing()
    {
        var current = new FarmChoicesFile { Plots = { new FarmChoice { PlotId = "MelvorBase:Allotment1", CropId = "MelvorBase:Potato" } } };
        var catalog = new FarmCatalogFile
        {
            Plots = { new FarmPlot { Id = "MelvorBase:Allotment1", Crops = { new FarmCrop { Id = "MelvorBase:Potato" } } } },
        };
        var cleared = FarmFiles.Choose(catalog, current, "MelvorBase:Allotment1", null);
        Assert.Empty(cleared.Plots);

        var unknown = FarmFiles.Choose(null, current, "MelvorBase:Allotment1", "MelvorBase:Potato");
        Assert.Empty(unknown.Plots);
    }
}
