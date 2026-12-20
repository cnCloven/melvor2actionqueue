using ActiveActionQueue;
using GamesByMalcs.Melvor2.Data.Items;
using Xunit;

namespace ActiveActionQueue.Tests;

public sealed class ThievingCatalogTests
{
    [Fact]
    public void Thieving_GroupsByLocation_IgnoresCategories_OthersStay()
    {
        var thief = Entity("MelvorBase:Thieving", "扒窃");
        thief.Components["thieving"] = new LocationComponent
        {
            ActiveCategories = new[] { Pair("skip", Place("skip", "不该出现", 1, Target("x", "多余", 1))) },
            ActiveLocations = new[]
            {
                Pair("low", Place("low", "下城区", 1, Target("MelvorBase:Man", "路人", 1))),
                Pair("harbor", Place("harbor", "海滨港", 5, Target("MelvorBase:Sailor", "水手", 8))),
                Pair("market", Place("market", "农贸集市", 10, Target("MelvorBase:Farmer", "农夫", 12))),
            },
        };
        var crafting = Entity("MelvorBase:Crafting", "制作");
        crafting.Components["craft"] = new LocationComponent
        {
            ActiveCategories = new[] { Pair("wood", Place("wood", "木工", 1, Target("MelvorBase:Arrow", "箭", 1))) },
        };
        var fishing = Entity("MelvorBase:Fishing", "钓鱼");
        fishing.Components["fish"] = new LocationComponent
        {
            Locations = new[] { Pair("shallow", Place("shallow", "浅滩", 1, Target("MelvorBase:Shrimp", "虾", 1))) },
        };

        var skills = LiveWorld.ListSkills(new FakeGame(new object[] { thief, crafting, fishing }));
        var thieving = skills.Single(skill => skill.Id == "MelvorBase:Thieving");
        Assert.Equal(new[] { "下城区", "海滨港", "农贸集市" }, thieving.Children.Select(node => node.Name).ToArray());
        Assert.Equal(new[] { "路人" }, thieving.Children[0].Children.Select(node => node.Name).ToArray());
        Assert.DoesNotContain(thieving.Children, node => node.Name == "不该出现");

        Assert.Equal(new[] { "木工" }, skills.Single(skill => skill.Id == "MelvorBase:Crafting").Children.Select(node => node.Name).ToArray());
        Assert.Equal(new[] { "浅滩" }, skills.Single(skill => skill.Id == "MelvorBase:Fishing").Children.Select(node => node.Name).ToArray());
    }

    [Fact]
    public void Thieving_LocationWithoutOwnLevel_UsesLowestTarget_AndKeepsUnleveledOrder()
    {
        var byChild = Entity("MelvorBase:Thieving", "扒窃");
        byChild.Components["thieving"] = new LocationComponent
        {
            ActiveLocations = new[]
            {
                Pair("high", Place("high", "高等", 0, Target("a", "甲", 30))),
                Pair("low", Place("low", "低等", 0, Target("b", "乙", 1))),
            },
        };
        var ordered = LiveWorld.ListSkills(new FakeGame(new[] { byChild })).Single();
        Assert.Equal(new[] { "低等", "高等" }, ordered.Children.Select(node => node.Name).ToArray());
        Assert.Equal(1, ordered.Children[0].Level);
        Assert.Equal(30, ordered.Children[1].Level);

        var stable = Entity("MelvorBase:Thieving", "扒窃");
        stable.Components["thieving"] = new LocationComponent
        {
            ActiveLocations = new[]
            {
                Pair("second-name", Place("second-name", "乙地", 0, Target("c", "丙", 0))),
                Pair("first-name", Place("first-name", "甲地", 0, Target("d", "丁", 0))),
            },
        };
        var kept = LiveWorld.ListSkills(new FakeGame(new[] { stable })).Single();
        Assert.Equal(new[] { "乙地", "甲地" }, kept.Children.Select(node => node.Name).ToArray());
    }

    [Fact]
    public void Path_IncludesLocation_OldPlanKeepsActionId()
    {
        var thief = Entity("MelvorBase:Thieving", "扒窃");
        thief.Components["thieving"] = new LocationComponent
        {
            ActiveLocations = new[] { Pair("low", Place("low", "下城区", 1, Target("MelvorBase:Bandit", "强盗", 1))) },
        };
        var skills = LiveWorld.ListSkills(new FakeGame(new[] { thief }));
        Assert.Equal("扒窃 > 下城区 > 强盗", CatalogPath.Find(skills, "MelvorBase:Thieving>MelvorBase:Bandit"));

        var root = Directory.CreateTempSubdirectory("melvor-thief-plan");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            File.WriteAllText(path, """
                {
                  "items": [
                    { "actionId": "MelvorBase:Thieving>MelvorBase:Bandit", "stop": { "kind": "forever" } }
                  ]
                }
                """);
            var item = PlanStore.Read(path)!.Items[0];
            Assert.Equal("MelvorBase:Thieving>MelvorBase:Bandit", item.ActionId);
            Assert.Null(item.AreaId);
            Assert.Equal(StopKind.Forever, item.Stop.Kind);
        }
        finally
        {
            root.Delete(true);
        }
    }

    static NamedEntity Entity(string id, string name) => new() { Id = id, DisplayName = name };

    static LocationPair Pair(string id, LocationPlace place) => new() { Key = new IdBox { Id = id }, Value = place };

    static LocationPlace Place(string id, string name, int level, params LocationTarget[] targets)
        => new() { Id = id, DisplayName = name, LevelRequirement = level, Recipes = targets };

    static LocationTarget Target(string id, string name, int level)
        => new() { Id = id, DisplayName = name, LevelRequirement = level };

    sealed class NamedEntity
    {
        public string? Id { get; set; }
        public string? DisplayName { get; set; }
        public Dictionary<string, object> Components { get; } = new();
    }

    sealed class IdBox
    {
        public string? Id { get; set; }
    }

    sealed class LocationPair
    {
        public object? Key { get; set; }
        public object? Value { get; set; }
    }

    sealed class LocationPlace
    {
        public string? Id { get; set; }
        public string? DisplayName { get; set; }
        public int LevelRequirement { get; set; }
        public LocationTarget[] Recipes { get; set; } = [];
    }

    sealed class LocationTarget
    {
        public string? Id { get; set; }
        public string? DisplayName { get; set; }
        public int LevelRequirement { get; set; }
    }

    sealed class LocationComponent : ActionComponent
    {
        public LocationPair[] ActiveCategories { get; set; } = [];
        public LocationPair[] ActiveLocations { get; set; } = [];
        public LocationPair[]? Locations { get; set; }
    }
}

public sealed class ThievingStopTests
{
    [Fact]
    public void Editor_ThievingIsLevelCountExhaust_OthersUnchanged()
    {
        Assert.Equal(new[] { "等级", "次数", "耗尽" }, SkillStops.Labels("MelvorBase:Thieving"));
        Assert.DoesNotContain("无限", SkillStops.Labels("MelvorBase:Thieving"));
        Assert.Equal(new[] { "等级", "次数", "无限" }, SkillStops.Labels("MelvorBase:Woodcutting"));
        Assert.Equal(new[] { "消耗次数", "到达等级", "耗尽" }, SkillStops.Labels("MelvorBase:Cooking"));

        var catalog = new List<CatalogNode>
        {
            new()
            {
                Id = "MelvorBase:Thieving",
                Name = "扒窃",
                Children =
                {
                    new CatalogNode
                    {
                        Id = "low",
                        Name = "下城区",
                        Children = { CatalogNode.Leaf("MelvorBase:Thieving>MelvorBase:Bandit", "强盗") },
                    },
                },
            },
            new()
            {
                Id = "MelvorBase:Woodcutting",
                Name = "伐木",
                Children = { CatalogNode.Leaf("MelvorBase:Woodcutting>MelvorBase:Oak", "橡树") },
            },
        };

        var exhaust = SkillStops.TryBuild("MelvorBase:Thieving", "耗尽", "");
        Assert.NotNull(exhaust);
        var added = PlanEditor.TryAdd(new QueuePlan(), catalog, "MelvorBase:Thieving>MelvorBase:Bandit", exhaust);
        Assert.True(added.Ok);
        Assert.Equal(StopKind.Exhaust, added.Plan!.Items[0].Stop.Kind);

        Assert.Null(SkillStops.TryBuild("MelvorBase:Thieving", "等级", "不是数"));
        Assert.Null(SkillStops.TryBuild("MelvorBase:Thieving", "无限", ""));

        var forever = SkillStops.TryBuild("MelvorBase:Woodcutting", "无限", "");
        Assert.NotNull(forever);
        var wood = PlanEditor.TryAdd(new QueuePlan(), catalog, "MelvorBase:Woodcutting>MelvorBase:Oak", forever);
        Assert.True(wood.Ok);
        Assert.Equal(StopKind.Forever, wood.Plan!.Items[0].Stop.Kind);
    }

    [Fact]
    public void SavedForever_StaysForever()
    {
        var root = Directory.CreateTempSubdirectory("melvor-thief-forever");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            File.WriteAllText(path, """
                {
                  "items": [
                    { "actionId": "MelvorBase:Thieving>MelvorBase:Bandit", "stop": { "kind": "forever" } }
                  ]
                }
                """);
            var item = PlanStore.Read(path)!.Items[0];
            Assert.Equal(StopKind.Forever, item.Stop.Kind);
            Assert.Equal("无限", BuiltinPicker.StopText(Array.Empty<RecipeDef>(), item.Stop));
        }
        finally
        {
            root.Delete(true);
        }
    }
}

public sealed class ThievingStartTests
{
    static readonly StartMemberDecision Decision = StartMemberGate.Decide(new[]
    {
        new StartMember("TryStart", "System.Boolean", Array.Empty<StartParameter>()),
    });

    [Fact]
    public void Start_SelectsLocationThenTarget()
    {
        var recipe = new ThiefRecipe { Id = "MelvorBase:Bandit" };
        var spot = new ThiefSpot { Id = "low", Recipes = new[] { recipe } };
        var component = new ThiefComponent
        {
            Id = "MelvorBase:Bandit",
            ActiveLocations = new[] { new LocationPair { Key = new IdBox { Id = "low" }, Value = spot } },
        };
        var entity = new FakeEntity { Id = "MelvorBase:Thieving" };
        entity.Components["thieving"] = component;
        var log = NewLog();
        Assert.True(LiveStop.TryStart(new FakeGame(new[] { entity }), Decision, "MelvorBase:Thieving>MelvorBase:Bandit", log));
        Assert.Equal(new[] { "location", "recipe", "start" }, component.Trace);
        Assert.Same(spot, component.CurrentLocation);
        Assert.Same(recipe, component.Selected);
    }

    [Fact]
    public void Start_MissingLocation_DoesNotStart()
    {
        var component = new ThiefComponent
        {
            Id = "MelvorBase:Nobody",
            ActiveLocations = new[]
            {
                new LocationPair
                {
                    Key = new IdBox { Id = "low" },
                    Value = new ThiefSpot { Id = "low", Recipes = new[] { new ThiefRecipe { Id = "MelvorBase:Bandit" } } },
                },
            },
        };
        var entity = new FakeEntity { Id = "MelvorBase:Thieving" };
        entity.Components["thieving"] = component;
        Assert.False(LiveStop.TryStart(new FakeGame(new[] { entity }), Decision, "MelvorBase:Thieving>MelvorBase:Nobody", NewLog()));
        Assert.Empty(component.Trace);
        Assert.Null(component.CurrentLocation);
    }

    [Fact]
    public void Start_SelectsCategoryThenActiveRecipe_WhenTryStartReturnsFalse()
    {
        var recipe = new ThiefRecipe { Id = "MelvorBase:MarketSeedStall" };
        var spot = new ThiefSpot { Id = "market", Recipes = new[] { recipe } };
        var component = new GameShapedThief
        {
            Id = "MelvorBase:MarketSeedStall",
            ActiveLocations = new[] { new LocationPair { Key = new IdBox { Id = "market" }, Value = spot } },
        };
        var entity = new FakeEntity { Id = "MelvorBase:Thieving" };
        entity.Components["thieving"] = component;
        Assert.True(LiveStop.TryStart(new FakeGame(new[] { entity }), Decision, "MelvorBase:Thieving>MelvorBase:MarketSeedStall", NewLog()));
        Assert.Equal(new[] { "category", "recipe", "active" }, component.Trace);
        Assert.Same(spot, component.Category);
        Assert.Same(recipe, component.CurrentRecipe);
        Assert.True(component.IsStarted);
    }

    static ModLog NewLog()
    {
        var path = Path.Combine(Path.GetTempPath(), "aacq-" + Guid.NewGuid().ToString("N") + ".log");
        return new ModLog(path);
    }

    sealed class IdBox
    {
        public string? Id { get; set; }
    }

    sealed class LocationPair
    {
        public object? Key { get; set; }
        public object? Value { get; set; }
    }

    sealed class ThiefRecipe
    {
        public string? Id { get; set; }
    }

    sealed class ThiefSpot
    {
        public string? Id { get; set; }
        public ThiefRecipe[] Recipes { get; set; } = [];
    }

    sealed class ThiefComponent : ActionComponent
    {
        public string? Id { get; set; }
        public LocationPair[] ActiveLocations { get; set; } = [];
        public object? CurrentLocation { get; private set; }
        public object? Selected { get; private set; }
        public List<string> Trace { get; } = new();

        public void SetCurrentLocation(ThiefSpot spot)
        {
            CurrentLocation = spot;
            Trace.Add("location");
        }

        public void SelectRecipe(ThiefRecipe recipe)
        {
            Selected = recipe;
            Trace.Add("recipe");
        }

        public bool TryStart()
        {
            Trace.Add("start");
            return true;
        }
    }

    sealed class GameShapedThief : ActionComponent
    {
        public string? Id { get; set; }
        public LocationPair[] ActiveLocations { get; set; } = [];
        public object? Category { get; private set; }
        public object? CurrentRecipe { get; private set; }
        public bool IsStarted { get; private set; }
        public List<string> Trace { get; } = new();

        public void SelectCategory(ThiefSpot spot)
        {
            Category = spot;
            Trace.Add("category");
        }

        public void SelectRecipe(ThiefRecipe recipe)
        {
            Trace.Add("recipe");
        }

        public void TryStartActiveRecipe(ThiefRecipe recipe)
        {
            CurrentRecipe = recipe;
            IsStarted = true;
            Trace.Add("active");
        }

        public bool TryStart() => false;
    }
}

public sealed class ThievingFoodTests
{
    [Fact]
    public void Food_PicksLeast_Switches_AndStopsWhenNone()
    {
        var item = Exhaust();
        var least = ThievingFood.Next(item, new[]
        {
            new FoodStack("MelvorBase:Trout", 195),
            new FoodStack("MelvorBase:Chicken", 184),
            new FoodStack("MelvorBase:Pike", 0),
        }, "MelvorBase:Trout", false);
        Assert.Equal("MelvorBase:Chicken", least.FoodId);
        Assert.True(least.Start);
        Assert.False(least.Done);

        var tie = ThievingFood.Next(item, new[]
        {
            new FoodStack("MelvorBase:Bread", 10),
            new FoodStack("MelvorBase:Apple", 10),
        }, null, false);
        Assert.Equal("MelvorBase:Apple", tie.FoodId);

        var keep = ThievingFood.Next(item, new[]
        {
            new FoodStack("MelvorBase:SalmonSushi", 4),
            new FoodStack("MelvorBase:Chicken", 184),
        }, "MelvorBase:SalmonSushi", true);
        Assert.Null(keep.FoodId);
        Assert.False(keep.Done);

        var swap = ThievingFood.Next(item, new[]
        {
            new FoodStack("MelvorBase:SalmonSushi", 0),
            new FoodStack("MelvorBase:Chicken", 184),
            new FoodStack("MelvorBase:Trout", 195),
        }, "MelvorBase:SalmonSushi", true);
        Assert.Equal("MelvorBase:Chicken", swap.FoodId);
        Assert.False(swap.Done);

        var none = ThievingFood.Next(item, new[] { new FoodStack("MelvorBase:Chicken", 0) }, "MelvorBase:Chicken", true);
        Assert.True(none.Done);
        Assert.Null(none.FoodId);
    }

    [Fact]
    public void Queue_ExhaustFollowsFood_CountDoesNot()
    {
        var first = Exhaust();
        var second = new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Forever } };
        var empty = new QueuePlan { Started = true, Items = { first, second } };
        var skipped = ThievingFood.Next(empty.Items[0], Array.Empty<FoodStack>(), null, false);
        Assert.True(skipped.Done);
        empty.Items[0].Shortage = false;
        var loop = new QueueLoop(true);
        var advanced = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ConditionMet = true, ActionStopped = true }, empty);
        Assert.True(advanced.IndexChanged);
        Assert.Equal(1, empty.Index);
        Assert.False(empty.Paused);
        Assert.False(empty.Items[0].Shortage);

        var foods = new[]
        {
            new FoodStack("MelvorBase:SalmonSushi", 400),
            new FoodStack("MelvorBase:Chicken", 184),
            new FoodStack("MelvorBase:Trout", 195),
        };
        var opening = ThievingFood.Next(Exhaust(), foods, "MelvorBase:Trout", false);
        Assert.Equal("MelvorBase:Chicken", opening.FoodId);
        Assert.True(opening.Start);

        var running = new QueuePlan { Started = true, Index = 0, Items = { Exhaust(), second } };
        var eaten = ThievingFood.Next(running.Items[0], new[]
        {
            new FoodStack("MelvorBase:SalmonSushi", 0),
            new FoodStack("MelvorBase:Chicken", 184),
        }, "MelvorBase:SalmonSushi", true);
        Assert.Equal("MelvorBase:Chicken", eaten.FoodId);
        Assert.False(eaten.Done);
        Assert.Equal(0, running.Index);

        var last = new QueuePlan { Started = true, Items = { Exhaust(), second } };
        var gone = ThievingFood.Next(last.Items[0], new[] { new FoodStack("MelvorBase:Chicken", 0) }, "MelvorBase:Chicken", true);
        Assert.True(gone.Done);
        var next = new QueueLoop(true);
        next.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ConditionMet = true, ActionStopped = true }, last);
        Assert.Equal(1, last.Index);
        Assert.False(last.Paused);

        var counted = new PlanItem
        {
            ActionId = "MelvorBase:Thieving>MelvorBase:Bandit",
            Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 5 },
        };
        var counts = new QueuePlan { Started = true, Items = { counted, second } };
        var ignored = ThievingFood.Next(counted, Array.Empty<FoodStack>(), null, true);
        Assert.Null(ignored.FoodId);
        Assert.False(ignored.Done);
        new QueueLoop(true).Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, counts);
        Assert.Equal(0, counts.Index);
    }

    [Fact]
    public void EatenUp_SwitchesToLeast_AndEatsUntilFull()
    {
        var hungry = FoodRefill.Run(new[]
        {
            new FoodStack("MelvorBase:SalmonSushi", 0),
            new FoodStack("MelvorBase:Chicken", 184),
            new FoodStack("MelvorBase:Trout", 195),
        }, "MelvorBase:SalmonSushi", hp: 10, maxHp: 40, healEach: 15);
        Assert.Equal(new[] { "MelvorBase:Chicken" }, hungry.Chosen);
        Assert.Equal(2, hungry.Eats);
        Assert.True(hungry.FoodLeft);

        var still = FoodRefill.Run(new[]
        {
            new FoodStack("MelvorBase:SalmonSushi", 2),
            new FoodStack("MelvorBase:Chicken", 184),
        }, "MelvorBase:SalmonSushi", hp: 10, maxHp: 40, healEach: 15);
        Assert.Empty(still.Chosen);
        Assert.Equal(0, still.Eats);

        var full = FoodRefill.Run(new[]
        {
            new FoodStack("MelvorBase:SalmonSushi", 0),
            new FoodStack("MelvorBase:Chicken", 184),
        }, "MelvorBase:SalmonSushi", hp: 40, maxHp: 40, healEach: 15);
        Assert.Equal(new[] { "MelvorBase:Chicken" }, full.Chosen);
        Assert.Equal(0, full.Eats);

        var chain = FoodRefill.Run(new[]
        {
            new FoodStack("MelvorBase:SalmonSushi", 0),
            new FoodStack("MelvorBase:Chicken", 1),
            new FoodStack("MelvorBase:Trout", 50),
        }, "MelvorBase:SalmonSushi", hp: 10, maxHp: 100, healEach: 10);
        Assert.Equal(new[] { "MelvorBase:Chicken", "MelvorBase:Trout" }, chain.Chosen);
        Assert.Equal(9, chain.Eats);
        Assert.True(chain.FoodLeft);
    }

    static PlanItem Exhaust() => new()
    {
        ActionId = "MelvorBase:Thieving>MelvorBase:Bandit",
        Stop = new StopSpec { Kind = StopKind.Exhaust },
    };
}

public sealed class ThievingFoodBarTests
{
    [Fact]
    public void FoodBar_IsThievingFood_NotCombatOrAgility()
    {
        var combatFood = new CombatFoodComponent { SelectedFood = Pick("MelvorBase:Beef") };
        var combat = new FakeEntity();
        combat.Components["food"] = combatFood;

        var agilityFood = new FoodComponent { SelectedFood = Pick("MelvorBase:Bread") };
        var agility = new AgilityEntity();
        agilityFood.Entity = agility;
        agility.Components["food"] = agilityFood;

        var thiefFood = new FoodComponent { SelectedFood = Pick("MelvorBase:Chicken") };
        var thief = new ThievingEntity();
        thiefFood.Entity = thief;
        thief.Components["food"] = thiefFood;

        var game = new BarGame(new object[] { combat, agility, thief }, new FoodBook());
        var bar = CombatLive.FoodBar(game, "ThievingEntity");
        Assert.Same(thiefFood, bar);
        Assert.Equal("MelvorBase:Beef", CombatLive.Read(game).FoodId);
        Assert.Equal("MelvorBase:Chicken", CombatLive.Read(game, bar).FoodId);

        Assert.True(CombatLive.SelectFood(game, "MelvorBase:Trout", bar));
        Assert.Equal(new[] { "MelvorBase:Trout" }, thiefFood.Chosen);
        Assert.Empty(combatFood.Chosen);
        Assert.Empty(agilityFood.Chosen);
        Assert.Equal("MelvorBase:Trout", CombatLive.Read(game, bar).FoodId);
        Assert.Equal("MelvorBase:Beef", CombatLive.Read(game).FoodId);
    }

    static Picked Pick(string id) => new() { Item = new Item { Id = id } };

    sealed class BarGame
    {
        public BarGame(object[] entities, object data)
        {
            Entities = new FakeEntities(entities);
            Data = data;
        }

        public FakeEntities Entities { get; }
        public object Data { get; }
    }

    sealed class FoodBook
    {
        public bool TryGetObject<T>(string id, out T? value) where T : class
        {
            if (typeof(T) == typeof(Item))
            {
                value = (T)(object)new Item { Id = id };
                return true;
            }

            value = null;
            return false;
        }
    }

    sealed class Picked
    {
        public Item? Item { get; set; }
    }

    sealed class ThievingEntity
    {
        public Dictionary<string, object> Components { get; } = new();
    }

    sealed class AgilityEntity
    {
        public Dictionary<string, object> Components { get; } = new();
    }

    class FoodComponent
    {
        public object? Entity { get; set; }
        public Picked? SelectedFood { get; set; }
        public List<string> Chosen { get; } = new();

        public void SelectFood(Item item)
        {
            Chosen.Add(item.Id ?? "");
            SelectedFood = new Picked { Item = item };
        }
    }

    sealed class CombatFoodComponent : FoodComponent
    {
    }
}
