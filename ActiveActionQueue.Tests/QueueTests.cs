using System.Reflection;
using System.Reflection.Emit;
using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public sealed class StartMemberTests
{
    [Fact]
    public void ZeroCandidates_StopWithoutCalling()
    {
        var decision = StartMemberGate.Decide(Array.Empty<StartMember>());
        Assert.Equal("零个", decision.Log);
        Assert.False(decision.MayCall);
        Assert.Null(decision.Signature);
        Assert.False(StartMemberGate.AllowsCall(decision, "System.Boolean TryStart()"));
    }

    [Fact]
    public void OneCandidate_WritesSignature_AndAllowsOnlyThatCall()
    {
        var member = new StartMember("TryStart", "System.Boolean", Array.Empty<StartParameter>());
        var decision = StartMemberGate.Decide(new[] { member });
        Assert.True(decision.MayCall);
        Assert.Equal("System.Boolean TryStart()", decision.Signature);
        Assert.Equal(decision.Signature, decision.Log);
        Assert.True(StartMemberGate.AllowsCall(decision, decision.Signature!));
        Assert.False(StartMemberGate.AllowsCall(decision, "System.Void Other()"));
    }

    [Fact]
    public void TwoCandidates_LogBoth_AndCallNothing()
    {
        var first = new StartMember("TryStart", "System.Boolean", Array.Empty<StartParameter>());
        var second = new StartMember("TryStart", "System.Boolean", Array.Empty<StartParameter>());
        var decision = StartMemberGate.Decide(new[] { first, second });
        Assert.False(decision.MayCall);
        Assert.Contains("System.Boolean TryStart()", decision.Log, StringComparison.Ordinal);
        Assert.False(StartMemberGate.AllowsCall(decision, first.Signature));
        Assert.False(StartMemberGate.AllowsCall(decision, second.Signature));
    }

    [Fact]
    public void Scanner_ReadsEmittedMetadata()
    {
        var one = Emit("OneTryStart", ("One", "TryStart"));
        var none = Emit("ZeroTryStart", ("Zero", "TryStopActive"));
        var two = Emit("TwoTryStart", ("TwoA", "TryStart"), ("TwoB", "TryStart"));

        var oneDecision = StartMemberGate.Decide(StartMemberScanner.ReadFile(one));
        Assert.True(oneDecision.MayCall);
        Assert.Equal("System.Boolean TryStart()", oneDecision.Signature);

        var noneDecision = StartMemberGate.Decide(StartMemberScanner.ReadFile(none));
        Assert.Equal("零个", noneDecision.Log);
        Assert.False(StartMemberGate.AllowsCall(noneDecision, oneDecision.Signature!));

        var twoDecision = StartMemberGate.Decide(StartMemberScanner.ReadFile(two));
        Assert.False(twoDecision.MayCall);
        Assert.Contains("System.Boolean TryStart()", twoDecision.Log, StringComparison.Ordinal);
        Assert.False(StartMemberGate.AllowsCall(twoDecision, "System.Boolean TryStart()"));
    }

    [Fact]
    public void LiveDll_ExactlyOneTryStart_AndRecordMatches()
    {
        var dll = LiveGameDll();
        Assert.True(File.Exists(dll));
        var before = File.ReadAllBytes(dll);
        var decision = StartMemberGate.Decide(StartMemberScanner.ReadFile(dll));
        var after = File.ReadAllBytes(dll);
        Assert.Equal(before, after);
        Assert.True(decision.MayCall);
        Assert.Equal("System.Boolean TryStart()", decision.Signature);
        var record = Path.Combine(RepoRoot(), "ActiveActionQueue", "try-start-members.txt");
        var text = File.ReadAllText(record);
        Assert.Contains("候选 GamesByMalcs.Melvor2.Components.Actions.ActionComponent::System.Boolean TryStart()", text, StringComparison.Ordinal);
        Assert.Contains("哈希一致 True", text, StringComparison.Ordinal);
    }

    static string Emit(string assemblyName, params (string TypeName, string MethodName)[] methods)
    {
        var path = Path.Combine(Path.GetTempPath(), assemblyName + "-" + Guid.NewGuid().ToString("N") + ".dll");
        var builder = new PersistedAssemblyBuilder(new AssemblyName(assemblyName), typeof(object).Assembly);
        var module = builder.DefineDynamicModule(assemblyName);
        var baseType = module.DefineType("Demo.Actions.ActionComponent", TypeAttributes.Public | TypeAttributes.Class);
        baseType.CreateType();
        foreach (var (typeName, methodName) in methods)
        {
            var type = module.DefineType("Demo.Actions." + typeName, TypeAttributes.Public | TypeAttributes.Class, baseType);
            var method = type.DefineMethod(methodName, MethodAttributes.Public, CallingConventions.HasThis, typeof(bool), Type.EmptyTypes);
            var il = method.GetILGenerator();
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Ret);
            type.CreateType();
        }

        builder.Save(path);
        return path;
    }

    internal static string LiveGameDll()
        => @"C:\SteamLibrary\steamapps\common\Melvor Idle 2\data_GamesByMalcs.Melvor2_windows_x86_64\GamesByMalcs.Melvor2.dll";

    internal static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, ".git")))
                return dir.FullName;
            dir = dir.Parent;
        }

        throw new InvalidOperationException("找不到仓库根");
    }
}

public sealed class StopMemberTests
{
    [Fact]
    public void MissingMember_FailsAndDoesNotStartNext()
    {
        var match = StopMemberGate.Match(new[]
        {
            new StopMember("SetStopCondition", "T", "System.Void SetStopCondition(Condition condition)"),
            new StopMember("ActiveActions", "T", "List ActiveActions"),
        });
        Assert.False(match.Ok);
        Assert.Contains("失败", match.Log, StringComparison.Ordinal);
        Assert.Contains("StopConditionMetHandler", match.Log, StringComparison.Ordinal);

        var loop = new QueueLoop(match.Ok);
        var plan = TwoCraft();
        var outcome = loop.Tick(new LoopView
        {
            SaveLoaded = true,
            ProcessAlive = true,
            ConditionMet = true,
            ActionStopped = true,
        }, plan);
        Assert.False(outcome.Start);
        Assert.Equal(0, plan.Index);
    }

    [Fact]
    public void FiveKinds_AreHandedToExistingStops()
    {
        var calls = new List<string>();
        var hand = new GameStopHand
        {
            SetStopCondition = spec => { calls.Add("SetStopCondition:" + spec.Kind); return true; },
            SetStopGoal = spec => { calls.Add("SetStopGoal:" + spec.Kind); return true; },
            SetBankFull = spec => { calls.Add("StopActionOnBankFull:" + spec.Kind); return true; },
        };
        Assert.True(hand.TryHand(new StopSpec { Kind = StopKind.Quantity, ItemOrCurrencyId = "a", Amount = 1 }));
        Assert.True(hand.TryHand(new StopSpec { Kind = StopKind.Level, SkillId = "s", Level = 2 }));
        Assert.True(hand.TryHand(new StopSpec { Kind = StopKind.CraftCount, Count = 3 }));
        Assert.True(hand.TryHand(new StopSpec { Kind = StopKind.BankFull }));
        Assert.True(hand.TryHand(new StopSpec { Kind = StopKind.Exhaust }));
        Assert.Equal(new[]
        {
            "SetStopCondition:Quantity",
            "SetStopCondition:Level",
            "SetStopGoal:CraftCount",
            "StopActionOnBankFull:BankFull",
            "SetStopCondition:Exhaust",
        }, calls);
    }

    [Fact]
    public void Exhaust_SummaryIs耗尽()
    {
        Assert.Equal("耗尽", new StopSpec { Kind = StopKind.Exhaust }.Summary());
    }

    [Fact]
    public void LiveDll_StopMembersMatch()
    {
        var match = StopMemberGate.Match(StopMemberScanner.ReadFile(StartMemberTests.LiveGameDll()));
        Assert.True(match.Ok, match.Log);
        Assert.Contains("SetStopCondition", match.Log, StringComparison.Ordinal);
        Assert.Contains("StopConditionMetHandler", match.Log, StringComparison.Ordinal);
        Assert.Contains("ActiveActions", match.Log, StringComparison.Ordinal);
        Assert.Contains("ActionUntilXComponent", match.Log, StringComparison.Ordinal);
    }

    internal static QueuePlan TwoCraft() => new()
    {
        Items =
        {
            new PlanItem { ActionId = "first", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 } },
            new PlanItem { ActionId = "second", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 } },
        },
    };
}

public sealed class QueueLoopTests
{
    [Fact]
    public void MainMenu_DoesNotStartOrStop()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        var outcome = loop.Tick(new LoopView { SaveLoaded = false, ProcessAlive = true, ActionStopped = true, ConditionMet = true }, plan);
        Assert.False(outcome.Start);
        Assert.False(outcome.WriteCatalog);
        Assert.False(outcome.Paused);
        Assert.Equal(0, plan.Index);
        Assert.False(plan.Paused);
    }

    [Fact]
    public void SaveLoaded_AsksForCatalog()
    {
        var loop = new QueueLoop(false);
        var outcome = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, new QueuePlan());
        Assert.True(outcome.WriteCatalog);
        Assert.False(outcome.Start);
        var again = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, new QueuePlan());
        Assert.False(again.WriteCatalog);
    }

    [Fact]
    public void CraftCount_StartsSecond_AndLastDoesNotStartAnother()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        var first = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
        Assert.True(first.Start);
        Assert.Equal("first", first.ActionId);
        Assert.Equal(StopKind.CraftCount, first.Stop!.Kind);

        var second = loop.Tick(new LoopView
        {
            SaveLoaded = true,
            ProcessAlive = true,
            CurrentRunning = true,
            ConditionMet = true,
            ActionStopped = true,
        }, plan);
        Assert.Equal(1, plan.Index);
        Assert.True(second.Start);
        Assert.Equal("second", second.ActionId);

        var done = loop.Tick(new LoopView
        {
            SaveLoaded = true,
            ProcessAlive = true,
            ConditionMet = true,
            ActionStopped = true,
        }, plan);
        Assert.Equal(2, plan.Index);
        Assert.False(done.Start);
    }

    [Fact]
    public void SingleItem_DoesNotStartAnother()
    {
        var loop = new QueueLoop(true);
        var plan = new QueuePlan
        {
            Items = { new PlanItem { ActionId = "only", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 } } },
        };
        Assert.True(loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan).Start);
        var done = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ConditionMet = true, ActionStopped = true }, plan);
        Assert.False(done.Start);
        Assert.Equal(1, plan.Index);
    }

    [Fact]
    public void ManualOrUnclearStop_PausesWithoutAdvancing()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
        var stopped = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ActionStopped = true, ConditionMet = false }, plan);
        Assert.True(plan.Paused);
        Assert.Equal(0, plan.Index);
        Assert.False(stopped.Start);
        Assert.True(stopped.Paused);
    }

    [Fact]
    public void PauseThenContinue_KeepsIndex_AndRestartsCurrent()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true }, plan);
        plan.Paused = true;
        var paused = loop.Tick(new LoopView
        {
            SaveLoaded = true,
            ProcessAlive = true,
            CurrentRunning = true,
            ConditionMet = true,
            ActionStopped = true,
        }, plan);
        Assert.False(paused.Start);
        Assert.Equal(0, plan.Index);
        Assert.True(plan.Paused);

        plan.Paused = false;
        var again = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = false }, plan);
        Assert.Equal(0, plan.Index);
        Assert.True(again.Start);
        Assert.Equal("first", again.ActionId);
    }

    [Fact]
    public void ProcessGone_DoesNotChangeIndex()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        var outcome = loop.Tick(new LoopView
        {
            SaveLoaded = true,
            ProcessAlive = false,
            ConditionMet = true,
            ActionStopped = true,
        }, plan);
        Assert.Equal(0, plan.Index);
        Assert.False(plan.Paused);
        Assert.False(outcome.Start);
        Assert.False(outcome.IndexChanged);
    }

    [Fact]
    public void LevelQuantityAndBankFull_AlsoAdvance()
    {
        foreach (var kind in new[] { StopKind.Quantity, StopKind.Level, StopKind.BankFull, StopKind.Exhaust })
        {
            var loop = new QueueLoop(true);
            var plan = new QueuePlan
            {
                Items =
                {
                    new PlanItem { ActionId = "a", Stop = new StopSpec { Kind = kind } },
                    new PlanItem { ActionId = "b", Stop = new StopSpec { Kind = kind } },
                },
            };
            loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
            var next = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ConditionMet = true, ActionStopped = true }, plan);
            Assert.Equal("b", next.ActionId);
            Assert.Equal(1, plan.Index);
        }
    }
}

public sealed class PlanTests
{
    [Fact]
    public void WindowWrite_IsBesideExe_NotInSaves()
    {
        var root = Directory.CreateTempSubdirectory("melvor-plan");
        try
        {
            var exe = Path.Combine(root.FullName, "Melvor2.exe");
            File.WriteAllBytes(exe, Array.Empty<byte>());
            Directory.CreateDirectory(Path.Combine(root.FullName, "saves"));
            var location = GameInstalls.Locate(root.FullName, Array.Empty<string>());
            Assert.True(location.IsUnique);
            var mod = location.ModDirectory!;
            var catalog = new[]
            {
                new CatalogNode { Id = "woodcutting", Name = "伐木", Children = { CatalogNode.Leaf("oak", "橡木") } },
                new CatalogNode { Id = "mining", Name = "采矿", Children = { CatalogNode.Leaf("tin", "锡") } },
            };
            CatalogStore.Write(Path.Combine(mod, "catalog.json"), catalog);
            var plan = PlanStore.Read(Path.Combine(mod, "plans.json"))!;
            var first = PlanEditor.TryAdd(plan, catalog, "oak", new StopSpec { Kind = StopKind.CraftCount, Count = 2 });
            Assert.True(first.Ok);
            var second = PlanEditor.TryAdd(first.Plan!, catalog, "tin", new StopSpec { Kind = StopKind.BankFull });
            Assert.True(second.Ok);
            var path = Path.Combine(mod, "plans.json");
            PlanStore.Write(path, second.Plan!);
            Assert.False(File.Exists(path + ".tmp"));
            var json = File.ReadAllText(path);
            Assert.Contains("oak", json, StringComparison.Ordinal);
            Assert.Contains("tin", json, StringComparison.Ordinal);
            Assert.DoesNotContain("saves", path, StringComparison.OrdinalIgnoreCase);
            Assert.Empty(Directory.EnumerateFiles(Path.Combine(root.FullName, "saves"), "*", SearchOption.AllDirectories));
            Assert.Equal(Path.Combine(root.FullName, "mods", "ActiveActionQueue", "plans.json"), path);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void MissingCatalog_RejectsAdd_ExistingCatalog_RejectsUnknown()
    {
        var plan = new QueuePlan();
        var missing = PlanEditor.TryAdd(plan, null, "oak", new StopSpec { Kind = StopKind.BankFull });
        Assert.False(missing.Ok);
        Assert.Equal("游戏还没报出动作", missing.Error);
        var catalog = new[] { new CatalogNode { Id = "woodcutting", Name = "伐木", Children = { CatalogNode.Leaf("oak", "橡木") } } };
        Assert.False(PlanEditor.TryAdd(plan, catalog, "tin", new StopSpec { Kind = StopKind.BankFull }).Ok);
        Assert.True(PlanEditor.TryAdd(plan, catalog, "oak", new StopSpec { Kind = StopKind.Exhaust }).Ok);
        Assert.False(PlanEditor.TryAdd(plan, catalog, "woodcutting", new StopSpec { Kind = StopKind.BankFull }).Ok);
        Assert.True(PlanEditor.TryAdd(plan, catalog, "oak", new StopSpec { Kind = StopKind.BankFull }).Ok);
    }

    [Fact]
    public void Reorder_RereadsIndexAndPaused_AndOnlyMovesFutureItems()
    {
        var disk = new QueuePlan
        {
            Index = 1,
            Paused = true,
            Items =
            {
                new PlanItem { ActionId = "a", Stop = new StopSpec() },
                new PlanItem { ActionId = "b", Stop = new StopSpec() },
                new PlanItem { ActionId = "c", Stop = new StopSpec() },
                new PlanItem { ActionId = "d", Stop = new StopSpec() },
            },
        };
        var moved = PlanEditor.TryMove(disk, 3, -1);
        Assert.True(moved.Ok);
        Assert.Equal(1, moved.Plan!.Index);
        Assert.True(moved.Plan.Paused);
        Assert.Equal(new[] { "a", "b", "d", "c" }, moved.Plan.Items.Select(item => item.ActionId).ToArray());
        Assert.False(PlanEditor.TryMove(disk, 0, 1).Ok);
        Assert.False(PlanEditor.TryMove(disk, 1, 1).Ok);
        Assert.False(PlanEditor.TryMove(disk, 2, -1).Ok);
    }

    [Fact]
    public void PauseAndContinue_DoNotChangeIndex()
    {
        var disk = new QueuePlan
        {
            Index = 1,
            Items = { new PlanItem { ActionId = "a", Stop = new StopSpec() }, new PlanItem { ActionId = "b", Stop = new StopSpec() } },
        };
        var paused = PlanEditor.Pause(disk);
        Assert.True(paused.Paused);
        Assert.Equal(1, paused.Index);
        Assert.Equal("a", paused.Items[0].ActionId);
        var resumed = PlanEditor.Continue(paused);
        Assert.False(resumed.Paused);
        Assert.Equal(1, resumed.Index);
    }

    [Fact]
    public void ExeCount_DisablesAllFour_MissingCatalog_DisablesAdd()
    {
        var none = QueueUiState.Create(new GameLocation(null, "找不到 Melvor2.exe"), true, true, true);
        Assert.False(none.AddEnabled);
        Assert.False(none.MoveEnabled);
        Assert.False(none.PauseEnabled);
        Assert.False(none.ContinueEnabled);
        Assert.Equal("找不到 Melvor2.exe", none.Reason);

        var many = QueueUiState.Create(new GameLocation(null, "找到多份 Melvor2.exe"), true, true, true);
        Assert.False(many.AddEnabled);
        Assert.Equal("找到多份 Melvor2.exe", many.Reason);

        var noCatalog = QueueUiState.Create(new GameLocation("C:\\game\\Melvor2.exe", null), false, false, true);
        Assert.False(noCatalog.AddEnabled);
        Assert.True(noCatalog.PauseEnabled);
        Assert.True(noCatalog.ContinueEnabled);
        Assert.Equal("游戏还没报出动作", noCatalog.Reason);

        var ready = QueueUiState.Create(new GameLocation("C:\\game\\Melvor2.exe", null), true, true, true);
        Assert.True(ready.AddEnabled);
        Assert.Equal("", ready.Reason);
    }

    [Fact]
    public void Locate_ZeroOneAndTwo()
    {
        var root = Directory.CreateTempSubdirectory("melvor-locate");
        try
        {
            var empty = GameInstalls.Locate(root.FullName, Array.Empty<string>());
            Assert.False(empty.IsUnique);
            Assert.Equal("找不到 Melvor2.exe", empty.Reason);

            var one = Path.Combine(root.FullName, "install", "Melvor2.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(one)!);
            File.WriteAllBytes(one, Array.Empty<byte>());
            var found = GameInstalls.Locate(root.FullName, new[] { one });
            Assert.Equal(Path.GetFullPath(one), found.ExePath);

            var other = Path.Combine(root.FullName, "other", "Melvor2.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(other)!);
            File.WriteAllBytes(other, Array.Empty<byte>());
            var two = GameInstalls.Locate(root.FullName, new[] { other });
            Assert.False(two.IsUnique);
            Assert.Equal("找到多份 Melvor2.exe", two.Reason);
        }
        finally
        {
            root.Delete(true);
        }
    }
}

public sealed class CatalogPathTests
{
    static IReadOnlyList<CatalogNode> Tree() => new[]
    {
        new CatalogNode
        {
            Id = "fishing", Name = "钓鱼",
            Children =
            {
                new CatalogNode
                {
                    Id = "shallows", Name = "浅滩",
                    Children =
                    {
                        CatalogNode.Leaf("shallow-pools", "浅水潭"),
                        CatalogNode.Leaf("calm-shallows", "平静浅滩"),
                    },
                },
            },
        },
        new CatalogNode { Id = "woodcutting", Name = "伐木", Children = { CatalogNode.Leaf("normal-tree", "普通树") } },
    };

    [Fact]
    public void MultiLevelPath_ReturnsSkillSubAndLeaf()
    {
        Assert.Equal("钓鱼 > 浅滩 > 浅水潭", CatalogPath.Find(Tree(), "shallow-pools"));
    }

    [Fact]
    public void TwoLevelPath_ReturnsSkillAndLeaf()
    {
        Assert.Equal("伐木 > 普通树", CatalogPath.Find(Tree(), "normal-tree"));
    }

    [Fact]
    public void NotFound_ReturnsNull()
    {
        Assert.Null(CatalogPath.Find(Tree(), "missing"));
        Assert.Null(CatalogPath.Find(Tree(), "shallows"));
    }

    [Fact]
    public void EmptyOrNullCatalog_ReturnsNull()
    {
        Assert.Null(CatalogPath.Find(Array.Empty<CatalogNode>(), "shallow-pools"));
        Assert.Null(CatalogPath.Find(null, "shallow-pools"));
    }
}

public sealed class PlanEditTests
{
    static QueuePlan Plan(int index, params string[] ids) => new()
    {
        Index = index,
        Items = ids.Select(id => new PlanItem { ActionId = id, Stop = new StopSpec() }).ToList(),
    };

    [Fact]
    public void Remove_SingleFutureItem()
    {
        var edited = PlanEditor.TryRemove(Plan(1, "a", "b", "c", "d"), new[] { 3 });
        Assert.True(edited.Ok);
        Assert.Equal(new[] { "a", "b", "c" }, edited.Plan!.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(1, edited.Plan.Index);
    }

    [Fact]
    public void Remove_BatchAndDuplicates()
    {
        var edited = PlanEditor.TryRemove(Plan(1, "a", "b", "c", "d", "e"), new[] { 4, 2, 2 });
        Assert.True(edited.Ok);
        Assert.Equal(new[] { "a", "b", "d" }, edited.Plan!.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(1, edited.Plan.Index);
    }

    [Fact]
    public void Remove_CurrentItem_NextBecomesCurrent()
    {
        var edited = PlanEditor.TryRemove(Plan(1, "a", "b", "c", "d"), new[] { 1 });
        Assert.True(edited.Ok);
        Assert.Equal(new[] { "a", "c", "d" }, edited.Plan!.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(1, edited.Plan.Index);
    }

    [Fact]
    public void Remove_CurrentAndPast_AdjustsIndex()
    {
        var edited = PlanEditor.TryRemove(Plan(2, "a", "b", "c", "d", "e"), new[] { 0, 2 });
        Assert.True(edited.Ok);
        Assert.Equal(new[] { "b", "d", "e" }, edited.Plan!.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(1, edited.Plan.Index);
    }

    [Fact]
    public void Remove_LastCurrentItem_QueueDone()
    {
        var edited = PlanEditor.TryRemove(Plan(3, "a", "b", "c", "d"), new[] { 3 });
        Assert.True(edited.Ok);
        Assert.Equal(new[] { "a", "b", "c" }, edited.Plan!.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(3, edited.Plan.Index);
    }

    [Fact]
    public void Remove_OnlyItem_QueueEmpty()
    {
        var edited = PlanEditor.TryRemove(Plan(0, "a"), new[] { 0 });
        Assert.True(edited.Ok);
        Assert.Empty(edited.Plan!.Items);
        Assert.Equal(0, edited.Plan.Index);
    }

    [Fact]
    public void Remove_RejectsOutOfRangeAndEmpty()
    {
        var disk = Plan(1, "a", "b", "c", "d");
        Assert.False(PlanEditor.TryRemove(disk, new[] { 4 }).Ok);
        Assert.False(PlanEditor.TryRemove(disk, new[] { -1 }).Ok);
        Assert.False(PlanEditor.TryRemove(disk, Array.Empty<int>()).Ok);
        Assert.Equal(new[] { "a", "b", "c", "d" }, disk.Items.Select(item => item.ActionId).ToArray());
    }

    [Fact]
    public void MoveRange_ContiguousUpAndDown_KeepsRelativeOrder()
    {
        var up = PlanEditor.TryMoveRange(Plan(0, "a", "b", "c", "d"), new[] { 2, 3 }, -1);
        Assert.True(up.Ok);
        Assert.Equal(new[] { "a", "c", "d", "b" }, up.Plan!.Items.Select(item => item.ActionId).ToArray());

        var down = PlanEditor.TryMoveRange(Plan(0, "a", "b", "c", "d"), new[] { 1, 2 }, 1);
        Assert.True(down.Ok);
        Assert.Equal(new[] { "a", "d", "b", "c" }, down.Plan!.Items.Select(item => item.ActionId).ToArray());
    }

    [Fact]
    public void MoveRange_SingleIndex_MovesOne()
    {
        var up = PlanEditor.TryMoveRange(Plan(0, "a", "b", "c"), new[] { 2 }, -1);
        Assert.True(up.Ok);
        Assert.Equal(new[] { "a", "c", "b" }, up.Plan!.Items.Select(item => item.ActionId).ToArray());
    }

    [Fact]
    public void MoveRange_RejectsDisjointCurrentAndOutOfBounds()
    {
        var disk = Plan(1, "a", "b", "c", "d");
        Assert.False(PlanEditor.TryMoveRange(disk, new[] { 2, 3 }, -1).Ok);
        Assert.False(PlanEditor.TryMoveRange(disk, new[] { 1, 3 }, 1).Ok);
        Assert.False(PlanEditor.TryMoveRange(disk, new[] { 3 }, 1).Ok);
        Assert.False(PlanEditor.TryMoveRange(disk, Array.Empty<int>(), -1).Ok);
        Assert.Equal(new[] { "a", "b", "c", "d" }, disk.Items.Select(item => item.ActionId).ToArray());
    }
}

public sealed class BoundaryTests
{
    [Fact]
    public void SchedulerSource_DoesNotCallFarmingRanchingOrSell()
    {
        var root = Path.Combine(StartMemberTests.RepoRoot(), "ActiveActionQueue");
        var text = string.Join("\n", Directory.EnumerateFiles(root, "*.cs").Select(File.ReadAllText));
        Assert.DoesNotContain("SellItem", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Farming", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Ranching", text, StringComparison.Ordinal);
        Assert.DoesNotContain("winmm", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OpenGameAndWatchGame_BodiesStay()
    {
        var source = File.ReadAllText(Path.Combine(StartMemberTests.RepoRoot(), "MelvorQueueLauncher", "MainForm.cs"));
        Assert.Contains("private void OpenGame(string game, string? appId)", source, StringComparison.Ordinal);
        Assert.Contains("private void WatchGame(object? sender, EventArgs e)", source, StringComparison.Ordinal);
        var open = Slice(source, "private void OpenGame(string game, string? appId)", "private void WatchGame");
        Assert.Contains("Process.Start", open, StringComparison.Ordinal);
        Assert.DoesNotContain("plans.json", open, StringComparison.Ordinal);
        var watch = Slice(source, "private void WatchGame(object? sender, EventArgs e)", "private Process? FindRunningGame()");
        Assert.Contains("SteamHandoffGrace", watch, StringComparison.Ordinal);
        Assert.DoesNotContain("plans.json", watch, StringComparison.Ordinal);
    }

    static string Slice(string source, string start, string end)
    {
        var from = source.IndexOf(start, StringComparison.Ordinal);
        var to = source.IndexOf(end, from, StringComparison.Ordinal);
        return source[from..to];
    }
}

public sealed class FindThrottleTests
{
    [Fact]
    public void Startup_ThrottlesToEvery600Frames()
    {
        for (var frame = 1; frame < 600; frame++)
            Assert.False(QueueSession.ShouldFindGame(frame, false));
        Assert.True(QueueSession.ShouldFindGame(600, false));
        Assert.False(QueueSession.ShouldFindGame(601, false));
        Assert.True(QueueSession.ShouldFindGame(1200, false));
    }

    [Fact]
    public void AfterSaveLoaded_RestoresEvery30Frames()
    {
        Assert.False(QueueSession.ShouldFindGame(29, true));
        Assert.True(QueueSession.ShouldFindGame(30, true));
        Assert.False(QueueSession.ShouldFindGame(31, true));
        Assert.True(QueueSession.ShouldFindGame(60, true));
    }
}

public sealed class LiveStopTests
{
    static readonly StartMemberDecision Decision = StartMemberGate.Decide(new[]
    {
        new StartMember("TryStart", "System.Boolean", Array.Empty<StartParameter>()),
    });

    [Fact]
    public void MatchesByComponentId_AndCallsTryStart()
    {
        var component = new FakeActionComponent { Id = "act-1" };
        var game = GameWith(component);
        var log = NewLog(out var path);
        Assert.True(LiveStop.TryStart(game, Decision, "act-1", log));
        Assert.True(component.Started);
        Assert.Contains("开始主动作 act-1", File.ReadAllText(path), StringComparison.Ordinal);
    }

    [Fact]
    public void MatchesByEntityId()
    {
        var component = new FakeActionComponent { Entity = new FakeEntity { Id = "ent-9" } };
        var game = GameWith(component);
        var log = NewLog(out _);
        Assert.True(LiveStop.TryStart(game, Decision, "ent-9", log));
        Assert.True(component.Started);
    }

    [Fact]
    public void MatchesByCurrentDescriptionId()
    {
        var component = new FakeActionComponent { CurrentDescription = new FakeDescription { Id = "desc-7" } };
        var game = GameWith(component);
        var log = NewLog(out _);
        Assert.True(LiveStop.TryStart(game, Decision, "desc-7", log));
        Assert.True(component.Started);
    }

    [Fact]
    public void NoMatchingComponent_FailsAndLogs()
    {
        var component = new FakeActionComponent { Id = "act-1" };
        var game = GameWith(component);
        var log = NewLog(out var path);
        Assert.False(LiveStop.TryStart(game, Decision, "missing", log));
        Assert.False(component.Started);
        Assert.Contains("匹配不到组件，失败", File.ReadAllText(path), StringComparison.Ordinal);
    }

    [Fact]
    public void TryStartReturnsFalse_FailsAndLogs()
    {
        var component = new FakeActionComponent { Id = "act-1", Result = false };
        var game = GameWith(component);
        var log = NewLog(out var path);
        Assert.False(LiveStop.TryStart(game, Decision, "act-1", log));
        Assert.Contains("TryStart 返回 false，失败", File.ReadAllText(path), StringComparison.Ordinal);
    }

    static object GameWith(FakeActionComponent component)
    {
        var entity = component.Entity ?? new FakeEntity();
        entity.Components["action"] = component;
        return new FakeGame(new[] { entity });
    }

    static ModLog NewLog(out string path)
    {
        path = Path.Combine(Path.GetTempPath(), "aacq-" + Guid.NewGuid().ToString("N") + ".log");
        return new ModLog(path);
    }
}

sealed class FakeGame
{
    readonly object[] _entities;

    public FakeGame(object[] entities) => _entities = entities;

    public FakeEntities Entities => new(_entities);
}

sealed class FakeEntities
{
    readonly object[] _entities;

    public FakeEntities(object[] entities) => _entities = entities;

    public IEnumerable<object> GetAllObjects() => _entities;
}

sealed class FakeEntity
{
    public string? Id { get; set; }

    public Dictionary<string, object> Components { get; } = new();
}

sealed class FakeDescription
{
    public string? Id { get; set; }
}

sealed class FakeActionComponent : ActionComponent
{
    public string? Id { get; set; }
    public FakeEntity? Entity { get; set; }
    public FakeDescription? CurrentDescription { get; set; }
    public bool Result { get; set; } = true;
    public bool Started { get; private set; }

    public bool TryStart()
    {
        Started = true;
        return Result;
    }
}

class ActionComponent
{
}

public sealed class FindGameTests
{
    sealed class FakeLoop
    {
        public object? Root { get; set; }
        public object? CurrentScene { get; set; }
    }

    sealed class PlainNode
    {
        public IEnumerable<object?> GetChildren() => Array.Empty<object?>();
    }

    sealed class GameNode
    {
        public bool IsSaveLoaded { get; set; } = true;
        public object? ActionManager { get; set; } = new();
        public IEnumerable<object?> GetChildren() => Array.Empty<object?>();
    }

    sealed class DriverNode
    {
        public object? Game { get; set; }
        public IEnumerable<object?> GetChildren() => Array.Empty<object?>();
    }

    [Fact]
    public void RootMiss_CurrentSceneHit_ReturnsGame()
    {
        var scene = new GameNode();
        var loop = new FakeLoop { Root = new PlainNode(), CurrentScene = scene };
        Assert.Same(scene, LiveWorld.FindGameFrom(loop));
    }

    sealed class MainNode
    {
        public object? GameDriver { get; set; }
        public IEnumerable<object?> GetChildren() => Array.Empty<object?>();
    }

    [Fact]
    public void CurrentSceneThroughGameDriver_ReturnsGame()
    {
        var game = new GameNode();
        var loop = new FakeLoop { Root = new PlainNode(), CurrentScene = new DriverNode { Game = game } };
        Assert.Same(game, LiveWorld.FindGameFrom(loop));
    }

    [Fact]
    public void CurrentSceneThroughMainGameDriver_ReturnsGame()
    {
        var game = new GameNode();
        var loop = new FakeLoop { Root = new PlainNode(), CurrentScene = new MainNode { GameDriver = new DriverNode { Game = game } } };
        Assert.Same(game, LiveWorld.FindGameFrom(loop));
    }

    [Fact]
    public void RootHit_ReturnsRootWithoutFallback()
    {
        var root = new GameNode();
        var loop = new FakeLoop { Root = root, CurrentScene = new PlainNode() };
        Assert.Same(root, LiveWorld.FindGameFrom(loop));
    }

    [Fact]
    public void BothMiss_ReturnsNull()
    {
        var loop = new FakeLoop { Root = new PlainNode(), CurrentScene = new PlainNode() };
        Assert.Null(LiveWorld.FindGameFrom(loop));
    }

    [Fact]
    public void NullLoop_ReturnsNull()
    {
        Assert.Null(LiveWorld.FindGameFrom(null));
    }
}

public sealed class CatalogTreeTests
{
    static IReadOnlyList<CatalogNode> Tree() => new[]
    {
        new CatalogNode
        {
            Id = "fishing", Name = "钓鱼",
            Children =
            {
                new CatalogNode
                {
                    Id = "shallows", Name = "浅滩",
                    Children =
                    {
                        CatalogNode.Leaf("shallow-pools", "浅水潭"),
                        CatalogNode.Leaf("calm-shallows", "平静浅滩"),
                    },
                },
            },
        },
        new CatalogNode { Id = "woodcutting", Name = "伐木", Children = { CatalogNode.Leaf("normal-tree", "普通树") } },
    };

    [Fact]
    public void WriteRead_RoundTripsTreeShape()
    {
        var root = Directory.CreateTempSubdirectory("melvor-catalog");
        try
        {
            var path = Path.Combine(root.FullName, "catalog.json");
            CatalogStore.Write(path, Tree());
            var read = CatalogStore.Read(path);
            Assert.NotNull(read);
            Assert.Equal(2, read!.Count);
            Assert.Equal("fishing", read[0].Id);
            Assert.Equal("钓鱼", read[0].Name);
            Assert.Single(read[0].Children);
            Assert.Equal("shallows", read[0].Children[0].Id);
            Assert.Equal(2, read[0].Children[0].Children.Count);
            Assert.True(read[0].Children[0].Children[0].IsLeaf);
            Assert.Equal("shallow-pools", read[0].Children[0].Children[0].Id);
            Assert.Equal("浅水潭", read[0].Children[0].Children[0].Name);
            Assert.Single(read[1].Children);
            Assert.True(read[1].Children[0].IsLeaf);
            Assert.Equal("normal-tree", read[1].Children[0].Id);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void TryAdd_AcceptsNestedLeaf_RejectsGroupAndUnknown()
    {
        var plan = new QueuePlan();
        var catalog = Tree();
        var nested = PlanEditor.TryAdd(plan, catalog, "shallow-pools", new StopSpec { Kind = StopKind.BankFull });
        Assert.True(nested.Ok);
        Assert.Equal("shallow-pools", nested.Plan!.Items[0].ActionId);

        var group = PlanEditor.TryAdd(plan, catalog, "shallows", new StopSpec { Kind = StopKind.BankFull });
        Assert.False(group.Ok);
        Assert.Equal("只能从名单里添加", group.Error);

        var unknown = PlanEditor.TryAdd(plan, catalog, "missing", new StopSpec { Kind = StopKind.BankFull });
        Assert.False(unknown.Ok);
    }
}

public sealed class CascadeStateTests
{
    static IReadOnlyList<CatalogNode> Tree() => new[]
    {
        new CatalogNode
        {
            Id = "fishing", Name = "钓鱼",
            Children =
            {
                new CatalogNode
                {
                    Id = "shallows", Name = "浅滩",
                    Children =
                    {
                        CatalogNode.Leaf("shallow-pools", "浅水潭"),
                        CatalogNode.Leaf("calm-shallows", "平静浅滩"),
                    },
                },
            },
        },
        new CatalogNode { Id = "woodcutting", Name = "伐木", Children = { CatalogNode.Leaf("normal-tree", "普通树") } },
    };

    [Fact]
    public void NoSkillSelected_NextLevelHasNoOptions()
    {
        var state = CascadeState.Compute(Tree(), new[] { -1, -1, -1, -1 });
        Assert.True(state.LevelVisible[0]);
        Assert.False(state.LevelVisible[1]);
        Assert.False(state.AddEnabled);
        Assert.Null(state.SelectedLeaf);
    }

    [Fact]
    public void SkillSelected_NextLevelVisible_ButNoLeafYet()
    {
        var state = CascadeState.Compute(Tree(), new[] { 0, -1, -1, -1 });
        Assert.True(state.LevelVisible[0]);
        Assert.True(state.LevelVisible[1]);
        Assert.False(state.AddEnabled);
        Assert.Null(state.SelectedLeaf);
    }

    [Fact]
    public void LeafSelected_AddEnabled()
    {
        var state = CascadeState.Compute(Tree(), new[] { 0, 0, 0, -1 });
        Assert.True(state.AddEnabled);
        Assert.Equal("shallow-pools", state.SelectedLeaf!.Id);
    }

    [Fact]
    public void ShallowSkill_LeafAtSecondLevel_AddEnabled()
    {
        var state = CascadeState.Compute(Tree(), new[] { 1, 0, -1, -1 });
        Assert.True(state.AddEnabled);
        Assert.Equal("normal-tree", state.SelectedLeaf!.Id);
        Assert.False(state.LevelVisible[2]);
    }

    [Fact]
    public void GroupSelectedAtDeepLevel_AddDisabled()
    {
        var state = CascadeState.Compute(Tree(), new[] { 0, 0, -1, -1 });
        Assert.False(state.AddEnabled);
        Assert.Null(state.SelectedLeaf);
    }
}
