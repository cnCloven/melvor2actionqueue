using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public class FarmRoundTests
{
    static FarmState Crop(string chosen, params FarmStock[] bank) => new()
    {
        Kind = FarmKinds.Crop,
        ChosenCropId = chosen,
        Empty = true,
        BestCompostId = "MelvorBase:UltraCompost",
        Bank = bank.ToList(),
        Costs = { new FarmCost { ItemId = "MelvorBase:PotatoSeed", Name = "土豆种子", Quantity = 3 } },
    };

    static string[] Acts(FarmState state) => FarmRound.Decide(state).Select(step => step.Act).ToArray();

    [Fact]
    public void BlankPlot_DoesNothing()
    {
        var state = Crop("MelvorBase:Potato");
        state.ChosenCropId = null;
        Assert.Empty(FarmRound.Decide(state));
    }

    [Fact]
    public void ReadyAllotment_HarvestsCompostsPlantsAndWaters()
    {
        var state = Crop("MelvorBase:Potato",
            new FarmStock { ItemId = "MelvorBase:PotatoSeed", Quantity = 3 },
            new FarmStock { ItemId = "MelvorBase:Compost", Quantity = 5 },
            new FarmStock { ItemId = "MelvorBase:UltraCompost", Quantity = 2 });
        state.Empty = false;
        state.Ready = true;
        state.PlantedCropId = "MelvorBase:Potato";
        var steps = FarmRound.Decide(state);
        Assert.Equal(new[] { FarmStep.Harvest, FarmStep.Compost, FarmStep.Plant, FarmStep.Water }, Acts(state));
        Assert.Equal("MelvorBase:UltraCompost", steps[1].ItemId);
    }

    [Fact]
    public void AlreadyComposted_SkipsCompost()
    {
        var state = Crop("MelvorBase:Potato", new FarmStock { ItemId = "MelvorBase:PotatoSeed", Quantity = 3 });
        state.HasCompost = true;
        Assert.Equal(new[] { FarmStep.Plant, FarmStep.Water }, Acts(state));
    }

    [Fact]
    public void NoCompost_StillPlants_AndSaysSo()
    {
        var state = Crop("MelvorBase:Potato", new FarmStock { ItemId = "MelvorBase:PotatoSeed", Quantity = 3 });
        state.BestCompostId = "";
        var steps = FarmRound.Decide(state);
        Assert.Equal(new[] { FarmStep.Wait, FarmStep.Plant, FarmStep.Water }, Acts(state));
        Assert.Equal("没施肥", steps[0].Note);
    }

    [Fact]
    public void GrowingCrop_GetsWateredOnALaterRound()
    {
        var state = Crop("MelvorBase:Potato", new FarmStock { ItemId = "MelvorBase:PotatoSeed", Quantity = 3 });
        state.Empty = false;
        state.PlantedCropId = "MelvorBase:Potato";
        Assert.Equal(new[] { FarmStep.Water }, Acts(state));
        state.Watered = true;
        Assert.Empty(FarmRound.Decide(state));
    }

    [Fact]
    public void ShortOfSeed_WaitsOnThisPlotOnly()
    {
        var steps = FarmRound.Decide(Crop("MelvorBase:Potato"));
        Assert.Equal(new[] { FarmStep.Wait }, Acts(Crop("MelvorBase:Potato")));
        Assert.Equal("缺土豆种子", steps[0].Note);
    }

    [Fact]
    public void FullBank_DoesNotHarvest()
    {
        var state = Crop("MelvorBase:Potato", new FarmStock { ItemId = "MelvorBase:PotatoSeed", Quantity = 3 });
        state.Empty = false;
        state.Ready = true;
        state.BankFull = true;
        Assert.Equal("银行满了", FarmRound.Decide(state).Single().Note);
    }

    [Fact]
    public void RegrowingTree_OnlyHarvests_ThenReplantsWhenSpent()
    {
        var ripe = new FarmState
        {
            Kind = FarmKinds.Regrow,
            ChosenCropId = "MelvorBase:AppleTree",
            PlantedCropId = "MelvorBase:AppleTree",
            Ready = true,
            RegrowsLeft = 3,
        };
        Assert.Equal(new[] { FarmStep.Harvest }, Acts(ripe));

        var spent = new FarmState
        {
            Kind = FarmKinds.Regrow,
            ChosenCropId = "MelvorBase:AppleTree",
            Empty = true,
            BestCompostId = "MelvorBase:UltraCompost",
            Bank = { new FarmStock { ItemId = "MelvorBase:AppleSeed", Quantity = 1 } },
            Costs = { new() { ItemId = "MelvorBase:AppleSeed", Name = "苹果种子", Quantity = 1 } },
        };
        Assert.Equal(new[] { FarmStep.Compost, FarmStep.Plant, FarmStep.Water }, Acts(spent));
    }

    [Fact]
    public void GrownFlower_Stays_UntilTheChoiceChanges()
    {
        var grown = new FarmState { Kind = FarmKinds.Flower, ChosenCropId = "MelvorBase:Sunflower", PlantedCropId = "MelvorBase:Sunflower" };
        Assert.Empty(FarmRound.Decide(grown));

        var changed = new FarmState
        {
            Kind = FarmKinds.Flower,
            ChosenCropId = "MelvorBase:Marigold",
            PlantedCropId = "MelvorBase:Sunflower",
            Ready = true,
            Bank = { new FarmStock { ItemId = "MelvorBase:MarigoldSeed", Quantity = 1 } },
            Costs = { new FarmCost { ItemId = "MelvorBase:MarigoldSeed", Name = "金盏花种子", Quantity = 1 } },
        };
        Assert.Equal(new[] { FarmStep.Harvest, FarmStep.Plant }, Acts(changed));
    }

    [Fact]
    public void CompostBin_CollectsAndRestarts_OrNamesTheShortage()
    {
        var ready = new FarmState
        {
            Kind = FarmKinds.Compost,
            ChosenCropId = "MelvorBase:Compost",
            PlantedCropId = "MelvorBase:Compost",
            Ready = true,
            Bank = { new FarmStock { ItemId = "MelvorBase:Onion", Quantity = 200 } },
            Costs = { new FarmCost { ItemId = "MelvorBase:Onion", Name = "洋葱", Quantity = 200 } },
        };
        Assert.Equal(new[] { FarmStep.Harvest, FarmStep.Plant }, Acts(ready));

        var shortBin = new FarmState
        {
            Kind = FarmKinds.Compost,
            ChosenCropId = "MelvorBase:Compost",
            Empty = true,
            Costs = { new FarmCost { ItemId = "MelvorBase:Onion", Name = "洋葱", Quantity = 200 } },
        };
        var steps = FarmRound.Decide(shortBin);
        Assert.Equal(new[] { FarmStep.Wait }, Acts(shortBin));
        Assert.Equal("缺洋葱", steps[0].Note);
    }
}
