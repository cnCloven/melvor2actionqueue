using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public sealed class CombatPlanTests
{
    [Fact]
    public void RoundTrip_KeepsLoadoutAreaAndEnemy()
    {
        var root = Directory.CreateTempSubdirectory("melvor-combat-plan");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            var plan = new QueuePlan
            {
                Items =
                {
                    new PlanItem
                    {
                        ActionId = "MelvorBase:GreenSlime",
                        LoadoutId = "MelvorBase:Loadout1",
                        AreaId = "MelvorBase:Farmlands",
                        Stop = new StopSpec { Kind = StopKind.Exhaust },
                    },
                },
            };
            PlanStore.Write(path, plan);
            var read = PlanStore.Read(path)!;
            var copy = read.Copy().Items[0];
            Assert.Equal("MelvorBase:GreenSlime", copy.ActionId);
            Assert.Equal("MelvorBase:Loadout1", copy.LoadoutId);
            Assert.Equal("MelvorBase:Farmlands", copy.AreaId);
            Assert.Equal(StopKind.Exhaust, copy.Stop.Kind);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void OldPlan_WithoutLoadout_StillRunsTheOriginalAction()
    {
        var root = Directory.CreateTempSubdirectory("melvor-old-plan");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            File.WriteAllText(path, """
                {
                  "items": [
                    { "actionId": "oak", "stop": { "kind": "forever" } }
                  ]
                }
                """);
            var item = PlanStore.Read(path)!.Items[0];
            Assert.Equal("oak", item.ActionId);
            Assert.Null(item.LoadoutId);
            Assert.Null(item.AreaId);
            Assert.Equal(StopKind.Forever, item.Stop.Kind);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void Blueprint_RoundTrip_KeepsTheSameLoadoutAreaAndMonster()
    {
        var catalog = new[]
        {
            new CatalogNode
            {
                Id = "MelvorBase:Combat",
                Name = "战斗",
                Children =
                {
                    new CatalogNode
                    {
                        Id = "MelvorBase:Loadout1",
                        Name = "远程2",
                        Children =
                        {
                            new CatalogNode
                            {
                                Id = "MelvorBase:Farmlands",
                                Name = "农场",
                                Children = { CatalogNode.Leaf("MelvorBase:GreenSlime", "绿史莱姆") },
                            },
                        },
                    },
                },
            },
        };
        var plan = new QueuePlan
        {
            Items =
            {
                new PlanItem
                {
                    ActionId = "MelvorBase:GreenSlime",
                    LoadoutId = "MelvorBase:Loadout1",
                    AreaId = "MelvorBase:Farmlands",
                    Stop = new StopSpec { Kind = StopKind.Exhaust },
                },
            },
        };
        var taken = BlueprintEditor.TryTake(plan, new[] { 0 });
        Assert.True(taken.Ok);
        var root = Directory.CreateTempSubdirectory("melvor-combat-blueprint");
        try
        {
            var path = Path.Combine(root.FullName, "蓝图.json");
            BlueprintStore.Write(path, taken.Blueprint!);
            var read = BlueprintStore.Read(path)!;
            var appended = BlueprintEditor.TryAppend(new QueuePlan(), catalog, read);
            Assert.True(appended.Ok);
            var item = appended.Plan!.Items[0];
            Assert.Equal("MelvorBase:GreenSlime", item.ActionId);
            Assert.Equal("MelvorBase:Loadout1", item.LoadoutId);
            Assert.Equal("MelvorBase:Farmlands", item.AreaId);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void Catalog_OrdersLoadoutsAreasAndMonsterLevels_AndSkipsLocked()
    {
        var skill = CombatCatalog.Build(
            new CombatCatalog.Loadout[]
            {
                new("MelvorBase:Loadout2", "近战1", true),
                new("MelvorBase:Loadout1", "远程2", true),
                new("MelvorBase:Loadout9", "未解锁", false),
                new("MelvorBase:Loadout3", "魔法3", true),
            },
            new CombatCatalog.Area[]
            {
                new("MelvorBase:Farmlands", "农场", "战斗区域", false, new CombatCatalog.Monster[]
                {
                    new("MelvorBase:BlackSlime", "黑史莱姆", 10),
                    new("MelvorBase:GreenSlime", "绿史莱姆", 2),
                }),
                new("MelvorBase:SlayerCave", "屠杀洞", "屠杀区域", false, new CombatCatalog.Monster[]
                {
                    new("MelvorBase:Goblin", "哥布林", 5),
                }),
                new("MelvorBase:SpiderDungeon", "蜘蛛地牢", "标准地牢", true, Array.Empty<CombatCatalog.Monster>()),
            });

        Assert.Equal(new[] { "近战1", "远程2", "魔法3" }, skill.Children.Select(node => node.Name).ToArray());
        Assert.DoesNotContain(skill.Children, node => node.Name == "未解锁");
        Assert.Equal(new[] { "战斗区域", "屠杀区域", "标准地牢" }, skill.Children[0].Children.Select(node => node.Name).ToArray());
        Assert.Equal(new[] { "农场" }, skill.Children[0].Children[0].Children.Select(node => node.Name).ToArray());
        Assert.Equal(new[] { "绿史莱姆", "黑史莱姆" }, skill.Children[0].Children[0].Children[0].Children.Select(node => node.Name).ToArray());
        Assert.Equal(new[] { "绿史莱姆", "黑史莱姆" }, skill.Children[1].Children[0].Children[0].Children.Select(node => node.Name).ToArray());
        Assert.True(skill.Children[0].Children[2].Children[0].IsLeaf);
        Assert.Equal(2, skill.Children[2].Children[0].Children[0].Children[0].Level);
    }

    [Fact]
    public void Editor_CombatUsesLoadoutAreaMonsterAndExhaustOnly()
    {
        Assert.Equal(new[] { "技能", "装备栏", "战斗区域", "区域", "怪物" }, CombatEditor.LevelLabels(CombatCatalog.SkillId));
        Assert.True(CombatEditor.ExhaustOnly(CombatCatalog.SkillId));
        Assert.Equal(new[] { "技能", "子级1", "子级2", "子级3", "子级4" }, CombatEditor.LevelLabels("MelvorBase:Woodcutting"));
        Assert.False(CombatEditor.ExhaustOnly("MelvorBase:Woodcutting"));
        Assert.False(CombatEditor.ExhaustOnly(null));
    }

    static CombatStock Stock(CombatGear gear, string? foodId, params FoodStack[] foods) => new(
        gear,
        AmmoReady: true,
        AmmoLeft: 10,
        StackLeft: 10,
        SpellReady: true,
        Runes: new[] { new RuneStack(4, 10) },
        foodId,
        foods);

    [Fact]
    public void Opening_SwapsThenFeedsTheSmallestThenFights()
    {
        var stock = Stock(
            CombatGear.Ammo,
            "MelvorBase:Trout",
            new FoodStack("MelvorBase:Pike", 0),
            new FoodStack("MelvorBase:Chicken", 184),
            new FoodStack("MelvorBase:SalmonSushi", 3),
            new FoodStack("MelvorBase:Trout", 195));
        var order = CombatOpening.Order(stock, "MelvorBase:Loadout1", "MelvorBase:Farmlands", "MelvorBase:GreenSlime");
        Assert.Equal(
            new[]
            {
                "loadout:MelvorBase:Loadout1",
                "food:MelvorBase:SalmonSushi",
                "enemy:MelvorBase:Farmlands/MelvorBase:GreenSlime",
                "start:MelvorBase:GreenSlime",
            },
            order);
    }

    [Fact]
    public void Opening_AlreadySpent_DoesNotFight()
    {
        var stock = Stock(CombatGear.Ammo, "MelvorBase:Trout", new FoodStack("MelvorBase:Trout", 195)) with { AmmoReady = false };
        Assert.Equal(new[] { "done" }, CombatOpening.Order(stock, "remote", "area", "slime"));
    }

    [Fact]
    public void WhileFighting_SwitchesWhenFoodHitsZero_AndStopsOnGearOrLastFood()
    {
        var foods = new[]
        {
            new FoodStack("MelvorBase:SalmonSushi", 0),
            new FoodStack("MelvorBase:Chicken", 184),
            new FoodStack("MelvorBase:Trout", 195),
        };
        var eaten = CombatRules.WhileFighting(Stock(CombatGear.Ammo, "MelvorBase:SalmonSushi", foods));
        Assert.Equal(CombatAct.Feed, eaten.Act);
        Assert.Equal("MelvorBase:Chicken", eaten.FoodId);

        var noArrows = Stock(CombatGear.Ammo, "MelvorBase:Chicken", foods) with { AmmoLeft = 0 };
        Assert.Equal(CombatAct.Stop, CombatRules.WhileFighting(noArrows).Act);

        var javelin = Stock(CombatGear.Stack, "MelvorBase:Chicken", foods) with { StackLeft = 0 };
        Assert.Equal(CombatAct.Stop, CombatRules.WhileFighting(javelin).Act);

        var shortRune = Stock(CombatGear.Spell, "MelvorBase:Chicken", foods) with { Runes = new[] { new RuneStack(4, 3) } };
        Assert.Equal(CombatAct.Stop, CombatRules.WhileFighting(shortRune).Act);

        var noSpell = Stock(CombatGear.Spell, "MelvorBase:Chicken", foods) with { SpellReady = false };
        Assert.Equal(CombatAct.Stop, CombatRules.WhileFighting(noSpell).Act);

        var melee = Stock(CombatGear.Plain, "MelvorBase:Chicken", foods) with { AmmoLeft = 0 };
        Assert.Equal(CombatAct.Keep, CombatRules.WhileFighting(melee).Act);

        var none = Stock(CombatGear.Plain, "MelvorBase:Chicken", new FoodStack("MelvorBase:Chicken", 0));
        Assert.Equal(CombatAct.Stop, CombatRules.WhileFighting(none).Act);
    }

    [Fact]
    public void Frame_SpentAdvancesQueue_ManualStopPauses()
    {
        var first = new PlanItem { ActionId = "slime", LoadoutId = "remote", AreaId = "farm", Stop = new StopSpec { Kind = StopKind.Exhaust } };
        var second = new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Forever } };
        var spent = new QueueLoop(true);
        var plan = new QueuePlan { Started = true, Items = { first, second } };
        spent.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
        var met = CombatRules.WhileFighting(Stock(CombatGear.Ammo, "food", new FoodStack("food", 5)) with { AmmoLeft = 0 }).Act == CombatAct.Stop;
        var advanced = spent.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ConditionMet = met, ActionStopped = true }, plan);
        Assert.True(met);
        Assert.True(advanced.IndexChanged);
        Assert.Equal("oak", plan.Items[plan.Index].ActionId);
        Assert.False(plan.Paused);

        var manual = new QueueLoop(true);
        var still = new QueuePlan { Started = true, Items = { first, second } };
        manual.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, still);
        var keep = CombatRules.WhileFighting(Stock(CombatGear.Ammo, "food", new FoodStack("food", 5))).Act == CombatAct.Keep;
        var paused = manual.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ConditionMet = !keep, ActionStopped = true }, still);
        Assert.True(keep);
        Assert.True(paused.Paused);
        Assert.True(still.Paused);
        Assert.Equal(0, still.Index);
    }
}
