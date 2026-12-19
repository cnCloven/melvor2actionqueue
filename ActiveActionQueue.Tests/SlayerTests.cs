using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public sealed class SlayerTests
{
    [Fact]
    public void Masters_OrderByUnlock_AndLockedCannotBeAdded()
    {
        var ordered = SlayerMasters.Ordered(
        [
            Master("Hans", "汉斯", 50),
            Master("Kuren", "库伦", 0),
            Master("Allevia", "阿莱维娅", 10),
        ]);
        Assert.Equal(["库伦", "阿莱维娅", "汉斯"], ordered.Select(master => master.Name).ToArray());
        var byLength = SlayerMasters.Ordered(
        [
            new SlayerMasterFile { Id = "MelvorBase:Hans", Name = "汉斯", TaskLength = 65 },
            new SlayerMasterFile { Id = "MelvorBase:Kuren", Name = "库伦", TaskLength = 15 },
            new SlayerMasterFile { Id = "MelvorBase:Allevia", Name = "阿莱维娅", TaskLength = 25 },
            new SlayerMasterFile { Id = "MelvorBase:Satsgar", Name = "萨茨加", TaskLength = 35 },
        ]);
        Assert.Equal(["库伦", "阿莱维娅", "萨茨加", "汉斯"], byLength.Select(master => master.Name).ToArray());
        var zaos = Master("Zaos", "泽奥斯", 95);
        Assert.False(SlayerMasters.Unlocked(94, zaos));
        var blocked = QueueSlayer.TryAdd(new QueuePlan(), MastersFile(94, zaos), Catalog(), Board(), "Zaos");
        Assert.False(blocked.Ok);
        Assert.Empty(new QueuePlan().Items);
    }

    [Fact]
    public void Encounter_IsTheUnion_MissingAreaIgnored_EmptyUnionAndMissingSlotRefuse()
    {
        var catalog = Catalog();
        var meleeOnly = SlayerEncounter.Styles(catalog, ["melee-map", "missing"]);
        Assert.Equal([CombatStyle.Melee], meleeOnly);
        var board = new StyleBoard(new("melee1", true), new(null, true), new("magic3", true));
        Assert.Null(SlayerEncounter.Block(catalog, ["melee-map"], board));
        var mixed = SlayerEncounter.Block(catalog, ["mixed"], board);
        Assert.Contains("远程", mixed);
        Assert.Equal("还没有这场的风格", SlayerEncounter.Block(catalog, ["missing"], board));
    }

    [Fact]
    public void SpentCheck_UsesTheMasterUnion_NotOnlyTheCurrentMonster()
    {
        var stocks = new Dictionary<CombatSlot, CombatStock>
        {
            [CombatSlot.Melee] = Gear(CombatGear.Plain),
            [CombatSlot.Ranged] = Gear(CombatGear.Ammo) with { AmmoLeft = 0 },
            [CombatSlot.Magic] = Gear(CombatGear.Spell),
        };
        var foods = new[] { new FoodStack("food", 3) };
        Assert.True(StyleFight.NeededSpent([CombatStyle.Melee, CombatStyle.Magic], stocks));
        Assert.False(StyleFight.NeededSpent([CombatStyle.Melee], stocks));
        var spent = SlayerPlanner.Begin("green", CombatStyle.Melee, "pass", [CombatStyle.Melee, CombatStyle.Magic], FullBoard(), stocks, foods);
        Assert.True(spent.Done);
        Assert.False(spent.Start);
        var kept = SlayerPlanner.Begin("green", CombatStyle.Melee, "pass", [CombatStyle.Melee], FullBoard(), stocks, foods);
        Assert.False(kept.Done);
        Assert.True(kept.Start);
    }

    [Fact]
    public void Plan_RoundTripsMasterAndPauseReason_OldPlanStaysEmpty()
    {
        var root = Directory.CreateTempSubdirectory("melvor-slayer-plan");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            var plan = new QueuePlan
            {
                Paused = true,
                PauseReason = SlayerWait.Reason,
                Items = { new PlanItem { MasterId = "Hans", Stop = new StopSpec { Kind = StopKind.Exhaust } } },
            };
            PlanStore.Write(path, plan);
            var read = PlanStore.Read(path)!;
            var copy = read.Copy();
            Assert.Equal("Hans", copy.Items[0].MasterId);
            Assert.Equal(SlayerWait.Reason, copy.PauseReason);

            var oldPath = Path.Combine(root.FullName, "old.json");
            File.WriteAllText(oldPath, """
                { "items": [ { "actionId": "slime", "areaId": "farm", "stop": { "kind": "exhaust" } } ] }
                """);
            var old = PlanStore.Read(oldPath)!.Items[0];
            Assert.True(string.IsNullOrEmpty(old.MasterId));
            Assert.Equal("", PlanStore.Read(oldPath)!.PauseReason);
            Assert.Equal("farm", old.AreaId);
            Assert.Equal("slime", old.ActionId);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void Wait_ReleasesOnlyTheSameMaster()
    {
        var waiting = Waiting("Hans");
        var hans = Now(("Hans", "dragon"));
        Assert.True(SlayerWait.CanRelease(waiting, hans));
        var released = SlayerWait.Release(waiting);
        Assert.False(released.Paused);
        Assert.Equal("", released.PauseReason);
        Assert.Equal("Hans", released.Items[0].MasterId);

        var user = waiting.Copy();
        user.PauseReason = "";
        Assert.False(SlayerWait.CanRelease(user, hans));
        Assert.True(user.Paused);

        Assert.False(SlayerWait.CanRelease(waiting, Now(("Kuren", "goblin"))));
        Assert.Equal("Hans", waiting.Items[0].MasterId);
    }

    [Fact]
    public void Blueprint_KeepsTheMaster_NotTheMonster()
    {
        var plan = new QueuePlan
        {
            Items = { new PlanItem { MasterId = "Hans", ActionId = "", AreaId = null, Stop = new StopSpec { Kind = StopKind.Exhaust } } },
        };
        var taken = BlueprintEditor.TryTake(plan, [0]);
        Assert.True(taken.Ok);
        var catalog = new[]
        {
            new CatalogNode { Id = "wood", Name = "伐木", Children = { CatalogNode.Leaf("oak", "橡树") } },
        };
        var loaded = BlueprintEditor.TryAppend(new QueuePlan(), catalog, taken.Blueprint);
        Assert.True(loaded.Ok);
        var item = loaded.Plan!.Items.Single();
        Assert.Equal("Hans", item.MasterId);
        Assert.Equal("", item.ActionId);
        Assert.Null(item.AreaId);
    }

    [Fact]
    public void MastersFile_KurenIsLevelZero_WithThoseTwoAreas_AndCatalogOmitsTheLauncherSkills()
    {
        var root = Directory.CreateTempSubdirectory("melvor-slayer-masters");
        try
        {
            var file = SlayerFiles.Build(40,
            [
                Master("Kuren", "库伦", 0, "MelvorBase:GolbinForest", "MelvorBase:CorruptedFarmlands"),
            ]);
            var path = Path.Combine(root.FullName, "slayer-masters.json");
            SlayerFiles.Write(path, file);
            var read = SlayerFiles.Read(path)!;
            var kuren = read.Masters.Single();
            Assert.Equal(0, kuren.UnlockLevel);
            Assert.Equal(["MelvorBase:GolbinForest", "MelvorBase:CorruptedFarmlands"], kuren.Areas);
            var names = new Dictionary<string, string>
            {
                ["MelvorBase:GolbinForest"] = "哥布林森林",
                ["MelvorBase:CorruptedFarmlands"] = "腐化农田",
            };
            Assert.Equal(["哥布林森林", "腐化农田"], kuren.Areas.Select(id => names[id]));
            var skills = ActionCatalog.WithoutCombat(
            [
                new CatalogNode { Id = CombatCatalog.SkillId, Name = "战斗" },
                new CatalogNode { Id = "MelvorBase:Woodcutting", Name = "伐木" },
            ]);
            Assert.DoesNotContain(skills, skill => skill.Name is "战斗" or "屠杀者" || skill.Id == QueueSkills.Combat || skill.Id == QueueSkills.Slayer);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void NowFile_HansHasTheDragon_KurenHasNoEnemy()
    {
        var root = Directory.CreateTempSubdirectory("melvor-slayer-now");
        try
        {
            var file = SlayerFiles.BuildNow(
            [
                new SlayerNowEntry { Id = "Hans", EnemyId = "green", EnemyName = "绿龙", Done = 3, Left = 62 },
                new SlayerNowEntry { Id = "Kuren", EnemyId = "" },
            ]);
            var path = Path.Combine(root.FullName, "slayer-now.json");
            SlayerFiles.WriteNow(path, file);
            var read = SlayerFiles.ReadNow(path)!;
            var hans = read.Masters.Single(item => item.Id == "Hans");
            Assert.Equal("绿龙", hans.EnemyName);
            Assert.Equal(3, hans.Done);
            Assert.Equal(62, hans.Left);
            Assert.True(string.IsNullOrEmpty(read.Masters.Single(item => item.Id == "Kuren").EnemyId));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void ConfigPage_ShowsOnlyTheThreeSlots()
    {
        Assert.Equal("战斗配置", CombatConfig.Title);
        Assert.Equal(["近战", "远程", "魔法"], CombatConfig.Slots);
        Assert.DoesNotContain(CombatConfig.Slots, label => CombatConfig.Absent.Contains(label));
        Assert.Equal(["区域", "地图", "怪物", "加入队列"], CombatConfig.Absent);
        Assert.True(ShellPages.Visible(ShellPage.Combat, ShellPage.Combat));
        Assert.False(ShellPages.Visible(ShellPage.Queue, ShellPage.Combat));
        Assert.True(ShellPages.Visible(ShellPage.Farm, ShellPage.Farm));
    }

    [Fact]
    public void SkillList_AddsCombatAndSlayer_WoodcuttingHasNoConfigButton()
    {
        var wood = new CatalogNode
        {
            Id = "MelvorBase:Woodcutting",
            Name = "伐木",
            Children = { CatalogNode.Leaf("oak", "橡树") },
        };
        var listed = QueueSkills.Append([wood], QueueCombat.Skill(null), QueueSlayer.Skill(null, null));
        Assert.Equal(["伐木", "战斗", "屠杀者"], listed.Select(skill => skill.Name).ToArray());
        Assert.Equal(["橡树"], listed[0].Children.Select(node => node.Name).ToArray());
        Assert.True(QueueSkills.IsFight(QueueSkills.Slayer));
        Assert.False(QueueSkills.IsFight(wood.Id));
    }

    [Fact]
    public void CombatSkill_OrdersPlaces_AndAddsWithoutAMaster()
    {
        var catalog = PlaceCatalog();
        var skill = QueueCombat.Skill(catalog);
        Assert.Equal(["任务", "战斗区域", "屠杀区域"], skill.Children.Select(node => node.Name).ToArray());
        var maps = skill.Children.Single(node => node.Name == "战斗区域").Children;
        Assert.Equal(["农场", "海岸"], maps.Select(node => node.Name).ToArray());
        Assert.Equal(["low", "high", "mage"], maps[0].Children.Select(node => node.Id).ToArray());
        var dungeon = skill.Children.Single(node => node.Name == "任务").Children.Single();
        Assert.True(dungeon.IsLeaf);
        var board = new StyleBoard(new("a", true), new("b", true), new("c", true));
        var addedDungeon = CombatPageEditor.TryAdd(new QueuePlan(), catalog, board, dungeon.Id, null);
        Assert.True(addedDungeon.Ok);
        Assert.Equal(StopKind.Exhaust, addedDungeon.Plan!.Items.Single().Stop.Kind);
        Assert.True(string.IsNullOrEmpty(addedDungeon.Plan.Items.Single().MasterId));

        var emptyRanged = new StyleBoard(new("a", true), new(null, true), new("c", true));
        var blocked = CombatPageEditor.TryAdd(new QueuePlan(), catalog, emptyRanged, "farm", "mage");
        Assert.False(blocked.Ok);
        Assert.Contains("远程", blocked.Error);
        var added = CombatPageEditor.TryAdd(new QueuePlan(), catalog, board, "farm", "low");
        Assert.True(added.Ok);
        var item = added.Plan!.Items.Single();
        Assert.Equal("farm", item.AreaId);
        Assert.Equal("low", item.ActionId);
        Assert.Equal(StopKind.Exhaust, item.Stop.Kind);
        Assert.True(string.IsNullOrEmpty(item.MasterId));
        Assert.Equal("当前目标战斗风格近战，已切换战斗风格c", CombatPageEditor.Note(catalog, board, "farm", "low"));
    }

    [Fact]
    public void SlayerSkill_OrdersMasters_RefusesLockedAndAMissingSlot()
    {
        var masters = SlayerFiles.Build(40,
        [
            Master("Hans", "汉斯", 50, "mixed"),
            Master("Kuren", "库伦", 0, "melee-map"),
            Master("Allevia", "阿莱维娅", 10, "melee-map"),
            Master("Zaos", "泽奥斯", 95, "mixed"),
        ]);
        masters.SlayerLevel = 50;
        var skill = QueueSlayer.Skill(masters, null);
        Assert.Equal(["库伦", "阿莱维娅", "汉斯", "泽奥斯（95）"], skill.Children.Select(node => node.Name).ToArray());
        var board = new StyleBoard(new("melee1", true), new(null, true), new("magic3", true));
        var locked = QueueSlayer.TryAdd(new QueuePlan(), masters, Catalog(), board, "Zaos");
        Assert.False(locked.Ok);
        var missing = QueueSlayer.TryAdd(new QueuePlan(), masters, Catalog(), board, "Hans");
        Assert.False(missing.Ok);
        Assert.Contains("远程", missing.Error);
        var ready = new StyleBoard(new("melee1", true), new("bow", true), new("magic3", true));
        var added = QueueSlayer.TryAdd(new QueuePlan(), masters, Catalog(), ready, "Hans");
        Assert.True(added.Ok);
        var item = added.Plan!.Items.Single();
        Assert.Equal("Hans", item.MasterId);
        Assert.Equal(StopKind.Exhaust, item.Stop.Kind);
        Assert.Equal("", item.ActionId);
        Assert.Null(item.AreaId);
        var hans = masters.Masters.Single(master => master.Id == "Hans");
        var onlyMagic = SlayerFiles.BuildNow([new SlayerNowEntry { Id = "Hans", EnemyId = "mage", EnemyName = "法师" }]);
        var shown = QueueSlayer.Note(Catalog(), ready, hans, onlyMagic);
        Assert.Equal("当前目标战斗风格魔法，已切换战斗风格弓页", shown);
        Assert.DoesNotContain("近战", shown);
        Assert.Equal("还没有这场的目标", QueueSlayer.Note(Catalog(), ready, hans, null));

        var running = new QueuePlan
        {
            Started = true,
            Paused = true,
            Index = 1,
            Items =
            {
                new PlanItem { ActionId = "done", Stop = new StopSpec { Kind = StopKind.Forever } },
                new PlanItem { ActionId = "now", Stop = new StopSpec { Kind = StopKind.Forever } },
            },
        };
        var front = QueueSlayer.TryAdd(running, masters, Catalog(), ready, "Hans", atFront: true);
        Assert.True(front.Ok, front.Error);
        Assert.Equal(0, front.Plan!.Index);
        Assert.True(front.Plan.Started);
        Assert.False(front.Plan.Paused);
        Assert.True(front.Plan.Items[1].Finished);
        Assert.Equal("Hans", front.Plan.Items[0].MasterId);
        Assert.Equal(new[] { "done", "now" }, front.Plan.Items.Skip(1).Select(item => item.ActionId).ToArray());
        Assert.False(QueueSlayer.TryAdd(running, masters, Catalog(), ready, "missing", atFront: true).Ok);
        Assert.Equal(2, running.Items.Count);
        Assert.Equal(1, running.Index);
    }

    [Fact]
    public void LiveLabel_ShowsTheDragonCounts_OrThatThereIsNone()
    {
        var masters = SlayerFiles.Build(50, [Master("Hans", "汉斯", 50), Master("Kuren", "库伦", 0)]);
        var now = SlayerFiles.BuildNow(
        [
            new SlayerNowEntry { Id = "Hans", EnemyId = "green", EnemyName = "绿龙", Done = 3, Left = 62 },
            new SlayerNowEntry { Id = "Kuren" },
        ]);
        var skill = QueueSlayer.Skill(masters, now);
        Assert.Contains("绿龙", skill.Children.Single(node => node.Id == "Hans").Name);
        Assert.Contains("3", skill.Children.Single(node => node.Id == "Hans").Name);
        Assert.Contains("62", skill.Children.Single(node => node.Id == "Hans").Name);
        Assert.Equal("汉斯 绿龙 3 62", QueueSlayer.Describe(masters, now, "Hans"));
        Assert.Contains("还没有", skill.Children.Single(node => node.Id == "Kuren").Name);
        var closed = QueueSlayer.Skill(masters, now, false);
        Assert.Equal([QueueSlayer.WaitingLabel], closed.Children.Select(node => node.Name).ToArray());
        var empty = QueueSlayer.TryAdd(new QueuePlan(), masters, Catalog(), FullBoard(), QueueSlayer.WaitingId);
        Assert.False(empty.Ok);
        Assert.Empty(new QueuePlan().Items);
        var quiet = QueueSlayer.Skill(masters, null);
        Assert.DoesNotContain(quiet.Children, node => node.Name.Contains("绿龙"));
    }

    [Fact]
    public void Begin_SwapsForTheDragon_WaitsWhenThereIsNoTarget_PausesWithoutWaitingWhenASlotIsMissing_AndFinishesWhenSpent()
    {
        var foods = new[] { new FoodStack("sushi", 3), new FoodStack("trout", 195) };
        var started = SlayerPlanner.Begin("green", CombatStyle.Melee, "pass", [CombatStyle.Melee], FullBoard(), Ready(), foods);
        Assert.Equal("magic3", started.LoadoutId);
        Assert.True(started.Start);
        Assert.Equal("sushi", started.FoodId);

        var waiting = SlayerPlanner.Begin(null, null, null, [CombatStyle.Melee], FullBoard(), Ready(), foods);
        Assert.True(waiting.Pause);
        Assert.Equal(SlayerWait.Reason, waiting.Reason);
        Assert.False(waiting.Done);

        var missing = SlayerPlanner.Begin("green", CombatStyle.Melee, "pass", [CombatStyle.Melee, CombatStyle.Magic], new StyleBoard(new("melee1", true), new(null, true), new("magic3", true)), Ready(), foods);
        Assert.True(missing.Pause);
        Assert.NotEqual(SlayerWait.Reason, missing.Reason);
        Assert.False(missing.Done);

        var stocks = Ready();
        stocks[CombatSlot.Ranged] = Gear(CombatGear.Ammo) with { AmmoLeft = 0 };
        var spent = SlayerPlanner.Begin("green", CombatStyle.Melee, "pass", [CombatStyle.Melee, CombatStyle.Magic], FullBoard(), stocks, foods);
        Assert.True(spent.Done);
        Assert.False(spent.Start);
    }

    [Fact]
    public void Follow_SwapsOnANewStyle_WaitsWhenTheTaskDisappears_AndOnlyTheSameMasterContinues()
    {
        var foods = new[] { new FoodStack("sushi", 3) };
        var swapped = SlayerPlanner.Follow("green", "blue", CombatStyle.Melee, CombatStyle.Magic, [CombatStyle.Melee, CombatStyle.Magic], FullBoard(), Ready(), foods, "sushi");
        Assert.Equal("bow", swapped.LoadoutId);
        Assert.Null(swapped.FoodId);
        Assert.True(swapped.Start);

        var same = SlayerPlanner.Follow("green", "blue", CombatStyle.Melee, CombatStyle.Melee, [CombatStyle.Melee], FullBoard(), Ready(), foods, "sushi");
        Assert.Null(same.LoadoutId);
        Assert.False(same.Start);
        Assert.True(SlayerPlanner.SwitchTarget("green", "blue"));
        Assert.False(SlayerPlanner.SwitchTarget("blue", "blue"));
        Assert.False(SlayerPlanner.SwitchTarget("green", null));

        var held = CombatOrderPlanner.InterruptedSwap(false);
        Assert.False(held.Pause);
        Assert.Null(held.Reason);

        var gone = SlayerPlanner.Follow("green", null, CombatStyle.Melee, null, [CombatStyle.Melee], FullBoard(), Ready(), foods, "sushi");
        Assert.Equal(SlayerWait.Reason, gone.Reason);

        var waiting = Waiting("Hans");
        Assert.True(SlayerWait.CanRelease(waiting, Now(("Hans", "blue"))));
        Assert.False(SlayerWait.Release(waiting).Paused);
        var user = PlanEditor.Pause(waiting);
        Assert.False(SlayerWait.CanRelease(user, Now(("Hans", "blue"))));
        Assert.False(SlayerWait.CanRelease(waiting, Now(("Kuren", "goblin"))));
    }

    [Fact]
    public void LiveRead_UsesConfigMasters_AndActiveEnemy()
    {
        var kuren = new FakeMaster
        {
            Id = "MelvorBase:Kuren",
            DisplayName = new FakeText("库伦"),
            Areas = new[] { new FakeArea("MelvorBase:GolbinForest") },
            UnlockRequirements = Array.Empty<object>(),
        };
        var hans = new FakeMaster
        {
            Id = "MelvorBase:Hans",
            DisplayName = new FakeText("汉斯"),
            Areas = new[] { new FakeArea("MelvorBase:DragonsPass") },
            UnlockRequirements = new[] { new FakeNeed(50) },
        };
        var tasks = new FakeTasks
        {
            Config = new FakeConfig { SlayerMasters = new[] { hans, kuren } },
            Experience = new FakeLevel(40),
            ActiveMasters = new[]
            {
                new FakeActive
                {
                    Data = hans,
                    Enemy = new FakeEnemy { Id = "MelvorBase:GreenDragon", DisplayName = new FakeText("绿龙") },
                    TaskProgress = 3,
                    TaskLength = 65,
                },
            },
        };
        var read = SlayerLive.FromComponent(tasks, 40);
        Assert.NotNull(read);
        Assert.Equal(["库伦", "汉斯"], read!.Value.Masters.Masters.Select(master => master.Name).ToArray());
        Assert.Equal(0, read.Value.Masters.Masters[0].UnlockLevel);
        Assert.Equal(50, read.Value.Masters.Masters[1].UnlockLevel);
        var row = read.Value.Now.Masters.Single(item => item.Id == "MelvorBase:Hans");
        Assert.Equal("绿龙", row.EnemyName);
        Assert.Equal(3, row.Done);
        Assert.Equal(62, row.Left);
        Assert.True(string.IsNullOrEmpty(read.Value.Now.Masters.Single(item => item.Id == "MelvorBase:Kuren").EnemyId));
    }

    static SlayerMasterFile Master(string id, string name, int level, params string[] areas)
        => new() { Id = id, Name = name, UnlockLevel = level, Areas = areas.ToList() };

    static SlayerMastersFile MastersFile(int level, params SlayerMasterFile[] masters)
        => new() { SlayerLevel = level, Masters = masters.ToList() };

    static QueuePlan Waiting(string masterId) => new()
    {
        Paused = true,
        PauseReason = SlayerWait.Reason,
        Items = { new PlanItem { MasterId = masterId, Stop = new StopSpec { Kind = StopKind.Exhaust } } },
    };

    static SlayerNowFile Now(params (string Id, string Enemy)[] rows)
        => SlayerFiles.BuildNow(rows.Select(row => new SlayerNowEntry { Id = row.Id, EnemyId = row.Enemy }));

    static StyleBoard Board() => new(new("melee1", true), new("bow", true), new("magic3", true));

    static StyleBoard FullBoard() => new(new("melee1", true), new("bow", true), new("magic3", true));

    static CombatCatalogFile Catalog() => new()
    {
        Loadouts =
        {
            new CombatLoadoutFile { Id = "melee1", Name = "近战1", Style = CombatStyle.Melee },
            new CombatLoadoutFile { Id = "bow", Name = "弓页", Style = CombatStyle.Ranged },
            new CombatLoadoutFile { Id = "magic3", Name = "魔法3", Style = CombatStyle.Magic },
        },
        Areas =
        {
            new CombatAreaFile
            {
                Id = "melee-map",
                Name = "近战图",
                Monsters = { new CombatMonsterFile { Id = "wolf", Name = "狼", Style = CombatStyle.Melee } },
            },
            new CombatAreaFile
            {
                Id = "mixed",
                Name = "混",
                Monsters =
                {
                    new CombatMonsterFile { Id = "wolf", Name = "狼", Style = CombatStyle.Melee },
                    new CombatMonsterFile { Id = "mage", Name = "法师", Style = CombatStyle.Magic },
                },
            },
        },
    };

    static CombatCatalogFile PlaceCatalog() => CombatFiles.Build(
        [new CombatLoadoutFile { Id = "a", Name = "甲", Style = CombatStyle.Melee }],
        [
            new CombatAreaFile
            {
                Id = "camp",
                Name = "营地",
                Category = "任务",
                Dungeon = true,
                Monsters = { new CombatMonsterFile { Id = "g", Name = "哥布林", CombatLevel = 1, Style = CombatStyle.Melee } },
            },
            new CombatAreaFile
            {
                Id = "farm",
                Name = "农场",
                Category = "战斗区域",
                Monsters =
                {
                    new CombatMonsterFile { Id = "high", Name = "高", CombatLevel = 8, Style = CombatStyle.Magic },
                    new CombatMonsterFile { Id = "mage", Name = "法师", CombatLevel = 8, Style = CombatStyle.Magic },
                    new CombatMonsterFile { Id = "low", Name = "低", CombatLevel = 2, Style = CombatStyle.Melee },
                },
            },
            new CombatAreaFile { Id = "coast", Name = "海岸", Category = "战斗区域", Monsters = { new CombatMonsterFile { Id = "c", Name = "蟹", CombatLevel = 3, Style = CombatStyle.Melee } } },
            new CombatAreaFile { Id = "slay", Name = "某屠杀", Category = "屠杀区域", Monsters = { new CombatMonsterFile { Id = "s", Name = "史莱姆", CombatLevel = 1, Style = CombatStyle.Melee } } },
        ]);

    static Dictionary<CombatSlot, CombatStock> Ready() => new()
    {
        [CombatSlot.Melee] = Gear(CombatGear.Plain),
        [CombatSlot.Ranged] = Gear(CombatGear.Ammo),
        [CombatSlot.Magic] = Gear(CombatGear.Spell),
    };

    static CombatStock Gear(CombatGear gear) => new(
        gear,
        AmmoReady: true,
        AmmoLeft: 10,
        StackLeft: 10,
        SpellReady: true,
        Runes: [new RuneStack(4, 10)],
        "food",
        [new FoodStack("food", 3)]);
}

file sealed class FakeText
{
    public FakeText(string text) => Text = text;
    public string Text { get; }
}

file sealed class FakeArea
{
    public FakeArea(string id) => Id = id;
    public string Id { get; }
}

file sealed class FakeNeed
{
    public FakeNeed(int level) => Level = level;
    public int Level { get; }
}

file sealed class FakeMaster
{
    public string Id { get; set; } = "";
    public FakeText? DisplayName { get; set; }
    public FakeArea[] Areas { get; set; } = [];
    public object[] UnlockRequirements { get; set; } = [];
}

file sealed class FakeEnemy
{
    public string Id { get; set; } = "";
    public FakeText? DisplayName { get; set; }
}

file sealed class FakeActive
{
    public FakeMaster? Data { get; set; }
    public FakeEnemy? Enemy { get; set; }
    public int TaskProgress { get; set; }
    public int TaskLength { get; set; }
}

file sealed class FakeConfig
{
    public FakeMaster[] SlayerMasters { get; set; } = [];
}

file sealed class FakeLevel
{
    public FakeLevel(int level) => Level = level;
    public int Level { get; }
}

file sealed class FakeTasks
{
    public FakeConfig? Config { get; set; }
    public FakeLevel? Experience { get; set; }
    public FakeActive[] ActiveMasters { get; set; } = [];
}
