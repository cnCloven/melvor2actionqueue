using System.Text.Json;
using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public class EnclosureWoodTests
{
    static RecipeDef Tree(string id, string product, int batch = 1, string skill = "MelvorBase:Woodcutting")
        => new()
        {
            Id = "MelvorBase:" + id,
            ActionId = skill + ">MelvorBase:" + id,
            SkillId = skill,
            Name = id,
            Fixed = true,
            ProductId = "MelvorBase:" + product,
            Batch = batch,
        };

    static EnclosureTier Tier(params (string Item, string Name, int Quantity)[] costs)
        => new()
        {
            Id = "MelvorBase:Chosen",
            Costs = costs.Select(cost => new EnclosureCost { ItemId = "MelvorBase:" + cost.Item, Name = cost.Name, Quantity = cost.Quantity }).ToList(),
        };

    static List<RecipeDef> Book() =>
    [
        Tree("NormalTree", "NormalLog"),
        Tree("OakTree", "OakLog"),
        Tree("OakTree", "OakLog", 250, "MelvorBase:Farming"),
        Tree("WoodDebris", "OakLog", 10),
        Tree("MapleTree", "MapleLog"),
    ];

    [Fact]
    public void ChickenThree_CutsOakFiveHundred_AndIgnoresOtherOaks()
    {
        var plan = EnclosureWood.Plan(Book(), Tier(("OakLog", "橡木", 500)));
        var task = Assert.Single(plan.Tasks);
        Assert.Equal("MelvorBase:Woodcutting>MelvorBase:OakTree", task.ActionId);
        Assert.Equal(500, task.Count);
        Assert.Equal(StopKind.CraftCount, task.Kind);
        Assert.Empty(plan.Bring);
        Assert.DoesNotContain(plan.Tasks, item => item.ActionId.Contains("NormalTree") || item.ActionId.Contains("Farming") || item.ActionId.Contains("WoodDebris"));
    }

    [Fact]
    public void ChickenSix_CutsMaple_AndListsAdamantite()
    {
        var plan = EnclosureWood.Plan(Book(), Tier(("MapleLog", "枫木", 625), ("AdamantiteBar", "精金锭", 40)));
        var task = Assert.Single(plan.Tasks);
        Assert.Equal("MelvorBase:Woodcutting>MelvorBase:MapleTree", task.ActionId);
        Assert.Equal(625, task.Count);
        var spare = Assert.Single(plan.Bring);
        Assert.Equal("精金锭", spare.Name);
        Assert.Equal(40, spare.Quantity);
    }

    [Fact]
    public void DragonLair_HasNoWood()
    {
        var plan = EnclosureWood.Plan(Book(), Tier(("Stone", "石头", 150), ("RuniteBar", "符文锭", 500)));
        Assert.False(plan.Ok);
        Assert.Equal(EnclosureWood.NoWood, plan.Error);
        Assert.Empty(plan.Tasks);
    }

    [Fact]
    public void TwoTreesOfOneLog_DoNotPlan()
    {
        var recipes = Book();
        recipes.Add(Tree("OtherOak", "OakLog"));
        var plan = EnclosureWood.Plan(recipes, Tier(("OakLog", "橡木", 500)));
        Assert.False(plan.Ok);
        Assert.Equal(EnclosureWood.NotUnique, plan.Error);
        Assert.Empty(plan.Tasks);
    }
}

public class EnclosureApplyTests
{
    [Fact]
    public void AddsOakAfterTheCurrentTask_AndKeepsTheIndex()
    {
        var plan = new QueuePlan
        {
            Started = true,
            Index = 0,
            Paused = true,
            Items =
            {
                new PlanItem { ActionId = "MelvorBase:Mining>MelvorBase:Iron", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 2 } },
                new PlanItem { ActionId = "MelvorBase:Smithing>MelvorBase:IronBar", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 } },
            },
        };
        var catalog = new List<CatalogNode> { CatalogNode.Leaf("MelvorBase:Woodcutting>MelvorBase:OakTree", "橡树") };
        var recipes = new List<RecipeDef>
        {
            new()
            {
                Id = "MelvorBase:OakTree",
                ActionId = "MelvorBase:Woodcutting>MelvorBase:OakTree",
                SkillId = "MelvorBase:Woodcutting",
                Fixed = true,
                ProductId = "MelvorBase:OakLog",
                Batch = 1,
            },
        };
        var edited = EnclosureApply.TryAdd(plan, catalog, recipes, new EnclosureTier
        {
            Costs = { new EnclosureCost { ItemId = "MelvorBase:OakLog", Name = "橡木", Quantity = 500 } },
        });
        Assert.True(edited.Ok);
        Assert.Equal(0, edited.Plan!.Index);
        Assert.True(edited.Plan.Started);
        Assert.True(edited.Plan.Paused);
        Assert.Equal(3, edited.Plan.Items.Count);
        Assert.Equal("MelvorBase:Woodcutting>MelvorBase:OakTree", edited.Plan.Items[2].ActionId);
        Assert.Equal(StopKind.CraftCount, edited.Plan.Items[2].Stop.Kind);
        Assert.Equal(500, edited.Plan.Items[2].Stop.Count);
    }

    [Fact]
    public void MissingTree_LeavesThePlanAlone()
    {
        var plan = new QueuePlan { Index = 0, Items = { new PlanItem { ActionId = "MelvorBase:Mining>MelvorBase:Iron" } } };
        var edited = EnclosureApply.TryAdd(plan, new List<CatalogNode>(), new List<RecipeDef>
        {
            new()
            {
                ActionId = "MelvorBase:Woodcutting>MelvorBase:OakTree",
                SkillId = "MelvorBase:Woodcutting",
                Fixed = true,
                ProductId = "MelvorBase:OakLog",
                Batch = 1,
            },
        }, new EnclosureTier { Costs = { new EnclosureCost { ItemId = "MelvorBase:OakLog", Quantity = 500 } } });
        Assert.False(edited.Ok);
        Assert.Null(edited.Plan);
        Assert.Single(plan.Items);
    }
}

public class EnclosurePickerTests
{
    static EnclosureTier Tier(string id, string name, int? level, string? next, params (string Item, string Name, int Quantity)[] costs)
        => new()
        {
            Id = "MelvorBase:" + id,
            Name = name,
            Level = level,
            UpgradesTo = next == null ? null : "MelvorBase:" + next,
            Costs = costs.Select(cost => new EnclosureCost { ItemId = "MelvorBase:" + cost.Item, Name = cost.Name, Quantity = cost.Quantity }).ToList(),
        };

    static RecipeDef Tree(string id, string name, string product)
        => new()
        {
            Id = "MelvorBase:" + id,
            ActionId = "MelvorBase:Woodcutting>MelvorBase:" + id,
            SkillId = "MelvorBase:Woodcutting",
            Name = name,
            Fixed = true,
            ProductId = "MelvorBase:" + product,
            Batch = 1,
        };

    [Fact]
    public void PastureChain_ComesBeforeChicken_AndThreeFollowsTwo()
    {
        var tiers = new List<EnclosureTier>
        {
            Tier("ChickenCoopI", "鸡舍 I", 5, "ChickenCoopII"),
            Tier("ChickenCoopIII", "鸡舍 III", 15, null),
            Tier("ChickenCoopII", "鸡舍 II", 8, "ChickenCoopIII"),
            Tier("PastureI", "牛羊牧场 I", 1, "PastureII"),
            Tier("PastureII", "牛羊牧场 II", 2, null),
        };
        var chains = EnclosurePicker.Chains(tiers);
        Assert.Equal("MelvorBase:PastureI", chains[0].Id);
        Assert.Equal("MelvorBase:ChickenCoopI", chains[1].Id);
        Assert.Equal(new[] { "MelvorBase:ChickenCoopI", "MelvorBase:ChickenCoopII", "MelvorBase:ChickenCoopIII" }, chains[1].Children.Select(child => child.Id));
    }

    [Fact]
    public void Explain_NamesTheTreeAndTheSpare_AndChickenThreeHasNoSpare()
    {
        var recipes = new List<RecipeDef> { Tree("MapleTree", "枫树", "MapleLog"), Tree("OakTree", "橡树", "OakLog") };
        var six = EnclosureWood.Plan(recipes, Tier("ChickenCoopVI", "鸡舍 VI", 45, null, ("MapleLog", "枫木", 625), ("AdamantiteBar", "精金锭", 40)));
        Assert.Equal("枫树 625 次，自备 精金锭 40", EnclosurePicker.Explain(six, recipes));
        var three = EnclosureWood.Plan(recipes, Tier("ChickenCoopIII", "鸡舍 III", 15, null, ("OakLog", "橡木", 500)));
        Assert.Equal("橡树 500 次", EnclosurePicker.Explain(three, recipes));
        Assert.DoesNotContain("自备", EnclosurePicker.Explain(three, recipes));
    }
}

public class EnclosureBookTests
{
    const string Fixture = """
        {
          "RanchingEnclosure": [
            {
              "Id": "ChickenCoopII",
              "DisplayName": "Chicken Coop II",
              "Requirements": [{ "Type": "MelvorBase:Level", "Data": { "Level": 8 } }],
              "Costs": { "Items": [{ "Item": "MelvorBase:NormalLog", "Quantity": 350 }], "Currencies": [] },
              "UpgradesTo": "MelvorBase:ChickenCoopIII"
            },
            {
              "Id": "ChickenCoopIII",
              "DisplayName": "Chicken Coop III",
              "Requirements": [{ "Type": "MelvorBase:Level", "Data": { "Level": 15 } }],
              "Costs": { "Items": [{ "Item": "MelvorBase:OakLog", "Quantity": 500 }], "Currencies": [] },
              "UpgradesTo": null
            },
            {
              "Id": "ChickenCoopI",
              "DisplayName": "Chicken Coop I",
              "Requirements": [
                { "Type": "MelvorBase:Level", "Data": { "Level": 5 } },
                { "Type": "MelvorBase:ShopPurchase", "Data": { "ShopPurchase": "MelvorBase:GrainMill" } }
              ],
              "Costs": { "Items": [{ "Item": "NormalLog", "Quantity": 250 }], "Currencies": [] },
              "UpgradesTo": "ChickenCoopII"
            }
          ],
          "RanchingEnclosureUpgrade": [
            { "Id": "AshenEnclosureSupport", "DisplayName": "Ashen Enclosure Support" }
          ]
        }
        """;

    [Fact]
    public void ChickenThree_CostsOak_AndFollowsTheNormalLogTier()
    {
        using var document = JsonDocument.Parse(Fixture);
        var book = EnclosureBook.FromObjects(
            document.RootElement,
            english => english == "Chicken Coop III" ? "鸡舍 III" : english,
            id => id == "MelvorBase:OakLog" ? "橡木" : id);

        Assert.DoesNotContain(book.Tiers, tier => tier.SourceName == "Ashen Enclosure Support" || tier.Id.Contains("Ashen"));
        var chain = Assert.Single(EnclosureBook.Chains(book.Tiers)).ToList();
        var normal = chain.Single(tier => tier.Costs.Any(cost => cost.ItemId == "MelvorBase:NormalLog" && cost.Quantity == 350));
        var oak = chain.Single(tier => tier.Id == "MelvorBase:ChickenCoopIII");
        Assert.Equal("橡木", Assert.Single(oak.Costs).Name);
        Assert.Equal(500, oak.Costs[0].Quantity);
        Assert.Equal("鸡舍 III", oak.Name);
        Assert.True(chain.IndexOf(oak) > chain.IndexOf(normal));
    }

    [Fact]
    public void GeneratedBook_HasTheSameChickenChain()
    {
        var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "MelvorQueueLauncher", "Enclosures.json"));
        Assert.True(File.Exists(path), path);
        var book = EnclosureBook.Read(path);
        var chain = EnclosureBook.Chains(book.Tiers).SelectMany(one => one).ToList();
        var oak = chain.Single(tier => tier.Id == "MelvorBase:ChickenCoopIII");
        var before = chain[chain.IndexOf(oak) - 1];
        Assert.Contains(oak.Costs, cost => cost.ItemId == "MelvorBase:OakLog" && cost.Quantity == 500);
        Assert.Contains(before.Costs, cost => cost.ItemId == "MelvorBase:NormalLog" && cost.Quantity == 350);
        Assert.DoesNotContain(book.Tiers, tier => tier.Id.Contains("Ashen", StringComparison.Ordinal));
    }
}
