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
        Assert.True(LiveStop.StopWasSet(null, new object()));
        Assert.False(LiveStop.StopWasSet(null, null));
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
    public void Forever_DoesNotCallStopSetters_AndDoesNotAdvanceWhileRunning()
    {
        var calls = new List<string>();
        var hand = new GameStopHand
        {
            SetStopCondition = spec => { calls.Add("SetStopCondition"); return true; },
            SetStopGoal = spec => { calls.Add("SetStopGoal"); return true; },
            SetBankFull = spec => { calls.Add("StopActionOnBankFull"); return true; },
        };
        Assert.True(hand.TryHand(new StopSpec { Kind = StopKind.Forever }));
        Assert.Empty(calls);

        var loop = new QueueLoop(true);
        var plan = new QueuePlan
        {
            Started = true,
            Items =
            {
                new PlanItem { ActionId = "fish", Stop = new StopSpec { Kind = StopKind.Forever } },
                new PlanItem { ActionId = "next", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 } },
            },
        };
        var started = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
        Assert.True(started.Start);
        Assert.Equal("fish", started.ActionId);

        var running = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true }, plan);
        Assert.False(running.Start);
        Assert.Equal(0, plan.Index);
    }

    [Fact]
    public void Forever_AddsSummarizesAndRoundTripsAsForever()
    {
        Assert.Equal("无限", new StopSpec { Kind = StopKind.Forever }.Summary());
        var catalog = new[] { new CatalogNode { Id = "woodcutting", Name = "伐木", Children = { CatalogNode.Leaf("oak", "橡木") } } };
        var added = PlanEditor.TryAdd(new QueuePlan(), catalog, "oak", new StopSpec { Kind = StopKind.Forever });
        Assert.True(added.Ok);
        Assert.Equal(StopKind.Forever, added.Plan!.Items[0].Stop.Kind);

        var root = Directory.CreateTempSubdirectory("melvor-forever");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            PlanStore.Write(path, added.Plan);
            Assert.Contains("\"forever\"", File.ReadAllText(path), StringComparison.Ordinal);
            var read = PlanStore.Read(path)!;
            Assert.Equal(StopKind.Forever, read.Items[0].Stop.Kind);
            Assert.Equal("无限", read.Items[0].Stop.Summary());
        }
        finally
        {
            root.Delete(true);
        }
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
        Started = true,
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
            Started = true,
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
    public void DeletedCurrentItem_StartsTheNewCurrent_WithoutPausing()
    {
        var loop = new QueueLoop(true);
        var plan = new QueuePlan
        {
            Started = true,
            Items =
            {
                new PlanItem { ActionId = "MelvorBase:TeakTree", Stop = new StopSpec { Kind = StopKind.Level, Level = 100 } },
                new PlanItem { ActionId = "MelvorBase:MoonlightMinnow", Stop = new StopSpec { Kind = StopKind.Exhaust } },
            },
        };
        var started = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
        Assert.Equal("MelvorBase:TeakTree", started.ActionId);

        plan.Items.RemoveAt(0);
        var next = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true }, plan);
        Assert.True(next.Replace);
        Assert.True(next.Start);
        Assert.Equal("MelvorBase:MoonlightMinnow", next.ActionId);
        Assert.False(plan.Paused);
        Assert.Equal(0, plan.Index);
        Assert.True(next.StopCurrent);
    }

    [Fact]
    public void SwitchedAction_StopsAndStartsTheNewOne_WithoutPausing()
    {
        var loop = new QueueLoop(true);
        var plan = new QueuePlan
        {
            Started = true,
            Items = { new PlanItem { ActionId = "MelvorBase:TeakTree", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 2 } } },
        };
        var view = new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true };
        Assert.Equal("MelvorBase:TeakTree", loop.Tick(view, plan).ActionId);

        plan.Items[0] = new PlanItem { ActionId = "MelvorBase:MoonlightMinnow", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 3 } };
        var next = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true, ActionStopped = true }, plan);
        Assert.True(next.StopCurrent);
        Assert.True(next.Start);
        Assert.Equal("MelvorBase:MoonlightMinnow", next.ActionId);
        Assert.Equal(3, next.Stop!.Count);
        Assert.False(plan.Paused);
        Assert.False(next.Paused);
    }

    [Fact]
    public void SameAction_NewStop_RearmsThatStop_WithoutPausing()
    {
        var loop = new QueueLoop(true);
        var plan = new QueuePlan
        {
            Started = true,
            Items = { new PlanItem { ActionId = "MelvorBase:MoonlightMinnow", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 10 } } },
        };
        var view = new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true };
        var started = loop.Tick(view, plan);
        Assert.Equal(10, started.Stop!.Count);

        plan.Items[0].Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 3 };
        var next = loop.Tick(view, plan);
        Assert.True(next.StopCurrent);
        Assert.True(next.Start);
        Assert.Equal("MelvorBase:MoonlightMinnow", next.ActionId);
        Assert.Equal(3, next.Stop!.Count);
        Assert.False(plan.Paused);

        plan.Paused = true;
        plan.Items[0].Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 };
        var held = loop.Tick(view, plan);
        Assert.True(held.Start);
        Assert.True(held.StopCurrent);
        Assert.Equal(1, held.Stop!.Count);
        Assert.False(plan.Paused);

        var idle = new QueueLoop(true);
        var unstarted = new QueuePlan
        {
            Items = { new PlanItem { ActionId = "MelvorBase:MoonlightMinnow", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 3 } } },
        };
        var quiet = idle.Tick(view, unstarted);
        Assert.False(quiet.Start);
        Assert.False(quiet.StopCurrent);
    }

    [Fact]
    public void ClearAfterArm_StopsCurrent_WithoutStarting()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        var started = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
        Assert.True(started.Start);
        Assert.False(started.StopCurrent);

        plan.Started = false;
        var cleared = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true }, plan);
        Assert.True(cleared.StopCurrent);
        Assert.False(cleared.Start);
        Assert.False(plan.Paused);

        var again = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true }, plan);
        Assert.False(again.StopCurrent);
        Assert.False(again.Start);
    }

    [Fact]
    public void UnreadablePlan_DoesNotBecomeAnEmptyQueue_ThatRestartsTheCurrentTask()
    {
        var loop = new QueueLoop(true);
        var plan = new QueuePlan
        {
            Started = true,
            Items = { new PlanItem { ActionId = "chaos", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1000 } } },
        };
        var view = new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true };
        Assert.True(loop.Tick(view, plan).Start);

        var readable = QueueSession.PlanToTick(null);
        Assert.Null(readable);
        Assert.Equal(0, plan.Index);
        Assert.Equal("chaos", plan.Items[0].ActionId);
    }

    [Fact]
    public void AppendingATask_DoesNotRestartTheCurrentOne()
    {
        var loop = new QueueLoop(true);
        var plan = new QueuePlan
        {
            Started = true,
            Items = { new PlanItem { ActionId = "chaos", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1000 } } },
        };
        var view = new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true };
        Assert.True(loop.Tick(view, plan).Start);

        plan.Items.Add(new PlanItem { ActionId = "air", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 2000 } });
        var next = loop.Tick(view, plan);
        Assert.False(next.Start);
        Assert.False(next.Replace);
        Assert.False(next.StopCurrent);
        Assert.Equal(0, plan.Index);
    }

    [Fact]
    public void StopCurrent_IgnoresThenDisarmsThenStops_AndDoesNotPause()
    {
        var order = new List<string>();
        var plan = new QueuePlan { Started = true, Paused = false, Index = 1 };
        CurrentStop.Apply(
            new LoopOutcome { StopCurrent = true },
            () => order.Add("ignore"),
            () => order.Add("disarm"),
            () => order.Add("stop"));
        Assert.Equal(new[] { "ignore", "disarm", "stop" }, order);
        Assert.False(plan.Paused);
        Assert.Equal(1, plan.Index);

        order.Clear();
        CurrentStop.Apply(new LoopOutcome(), () => order.Add("ignore"), () => order.Add("disarm"), () => order.Add("stop"));
        Assert.Empty(order);
    }

    [Fact]
    public void Clear_WritesUnstartedEmptyPlan_AndAddDoesNotStart()
    {
        var plan = new QueuePlan
        {
            Started = true,
            Paused = true,
            Index = 2,
            Items = { new PlanItem { ActionId = "fish", Stop = new StopSpec { Kind = StopKind.Forever } } },
        };
        var cleared = PlanEditor.Clear(plan);
        Assert.False(cleared.Started);
        Assert.False(cleared.Paused);
        Assert.Equal(0, cleared.Index);
        Assert.Empty(cleared.Items);
        Assert.True(plan.Started);
        Assert.NotEmpty(plan.Items);

        var catalog = new[] { CatalogNode.Leaf("oak", "橡木") };
        var added = PlanEditor.TryAdd(cleared, catalog, "oak", new StopSpec { Kind = StopKind.CraftCount, Count = 1 });
        Assert.True(added.Ok);
        Assert.False(added.Plan!.Started);

        var running = plan.Copy();
        running.Index = 0;
        running.Paused = false;
        var loop = new QueueLoop(true);
        loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, running);
        var outcome = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, added.Plan);
        Assert.True(outcome.StopCurrent);
        Assert.False(outcome.Start);
        Assert.False(added.Plan.Paused);
    }

    [Fact]
    public void NotStarted_NeverArmed_DoesNotStopCurrent()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        plan.Started = false;
        var outcome = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true }, plan);
        Assert.False(outcome.StopCurrent);
        Assert.False(outcome.Start);
    }

    [Fact]
    public void DeletedAllWhileStarted_DoesNotStopCurrent()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        var started = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
        Assert.True(started.Start);

        plan.Items.Clear();
        var emptied = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true }, plan);
        Assert.False(emptied.StopCurrent);
        Assert.False(emptied.Start);
        Assert.True(plan.Started);
    }

    [Fact]
    public void NotStarted_DoesNotArm_ButStillWritesCatalog()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        plan.Started = false;
        var outcome = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
        Assert.False(outcome.Start);
        Assert.False(outcome.IndexChanged);
        Assert.False(outcome.Paused);
        Assert.True(outcome.WriteCatalog);

        var stopped = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ActionStopped = true, ConditionMet = true }, plan);
        Assert.False(stopped.Start);
        Assert.Equal(0, plan.Index);
        Assert.False(plan.Paused);
    }

    [Fact]
    public void LevelQuantityAndBankFull_AlsoAdvance()
    {
        foreach (var kind in new[] { StopKind.Quantity, StopKind.Level, StopKind.BankFull, StopKind.Exhaust })
        {
            var loop = new QueueLoop(true);
            var plan = new QueuePlan
            {
                Started = true,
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
    public void Nudge_SwapsOneRow_AndKeepsTheCurrentTask()
    {
        var disk = new QueuePlan
        {
            Index = 1,
            Items =
            {
                new PlanItem { ActionId = "a", Stop = new StopSpec() },
                new PlanItem { ActionId = "b", Stop = new StopSpec() },
                new PlanItem { ActionId = "c", Stop = new StopSpec() },
            },
        };
        var up = PlanEditor.TryNudge(disk, 1, -1);
        Assert.True(up.Ok);
        Assert.Equal(new[] { "b", "a", "c" }, up.Plan!.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(0, up.Plan.Index);
        var down = PlanEditor.TryNudge(disk, 1, 1);
        Assert.Equal(new[] { "a", "c", "b" }, down.Plan!.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(1, down.Plan.Index);
        var willow = PlanEditor.TryNudge(new QueuePlan
        {
            Index = 0,
            Items =
            {
                new PlanItem { ActionId = "current", Stop = new StopSpec() },
                new PlanItem { ActionId = "willow", Stop = new StopSpec() },
            },
        }, 1, -1);
        Assert.Equal(new[] { "willow", "current" }, willow.Plan!.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(0, willow.Plan.Index);
        Assert.False(PlanEditor.TryNudge(disk, 0, -1).Ok);
        Assert.False(PlanEditor.TryNudge(disk, 2, 1).Ok);
        Assert.Equal(new[] { "a", "b", "c" }, disk.Items.Select(item => item.ActionId).ToArray());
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
    public void Started_RoundTripsThroughCopyAndJson()
    {
        var root = Directory.CreateTempSubdirectory("melvor-plan-started");
        try
        {
            var exe = Path.Combine(root.FullName, "Melvor2.exe");
            File.WriteAllBytes(exe, Array.Empty<byte>());
            var location = GameInstalls.Locate(root.FullName, Array.Empty<string>());
            var path = Path.Combine(location.ModDirectory!, "plans.json");
            var plan = new QueuePlan
            {
                Started = true,
                Items = { new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 } } },
            };
            PlanStore.Write(path, plan);
            var read = PlanStore.Read(path)!;
            Assert.True(read.Started);
            Assert.True(read.Copy().Started);

            read.Index++;
            PlanStore.Write(path, read);
            var rewritten = PlanStore.Read(path)!;
            Assert.True(rewritten.Started);
            Assert.Equal(1, rewritten.Index);

            Assert.False(new QueuePlan().Copy().Started);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void Read_WhenFileLocked_ReturnsNull()
    {
        var root = Directory.CreateTempSubdirectory("melvor-plan-lock");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            PlanStore.Write(path, new QueuePlan { Started = true, Index = 2 });
            using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            Assert.Null(PlanStore.Read(path));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void TransientIo_DoesNotStopTheDriver()
    {
        Assert.True(QueueSession.IsTransientIo(new IOException()));
        Assert.True(QueueSession.IsTransientIo(new FileNotFoundException()));
        Assert.False(QueueSession.IsTransientIo(new InvalidOperationException()));
    }

    [Fact]
    public void OldPlan_WithoutStarted_ReadsAsFalse()
    {
        var root = Directory.CreateTempSubdirectory("melvor-plan-started");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            File.WriteAllText(path, """{"paused":false,"index":0,"items":[]}""");
            var read = PlanStore.Read(path)!;
            Assert.False(read.Started);
            Assert.False(read.Paused);
        }
        finally
        {
            root.Delete(true);
        }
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
    public void CanClear_ItemsOrRunningQueueAction()
    {
        Assert.False(QueueUiState.CanClear(null, true));
        Assert.False(QueueUiState.CanClear(new QueuePlan(), false));
        Assert.False(QueueUiState.CanClear(new QueuePlan { Started = true }, false));
        Assert.True(QueueUiState.CanClear(new QueuePlan { Started = true }, true));
        Assert.True(QueueUiState.CanClear(
            new QueuePlan { Items = { new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Forever } } } },
            false));
    }

    static PlanItem Craft(string id, bool finished = false, bool shortage = false)
        => new()
        {
            ActionId = id,
            Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 },
            Finished = finished,
            Shortage = shortage,
        };

    [Fact]
    public void ClearFinished_DropsOnlyEndedRows_AndKeepsTheCurrentOne()
    {
        var mixed = new QueuePlan
        {
            Started = true,
            PauseReason = "留下",
            Index = 1,
            Items = { Craft("done"), Craft("now"), Craft("later") },
        };
        var kept = PlanEditor.ClearFinished(mixed);
        Assert.Equal(new[] { "now", "later" }, kept.Items.Select(item => item.ActionId));
        Assert.Equal(0, kept.Index);
        Assert.True(kept.Started);
        Assert.False(kept.Paused);
        Assert.Equal("留下", kept.PauseReason);
        Assert.Equal(3, mixed.Items.Count);

        var held = new QueuePlan
        {
            Started = true,
            Paused = true,
            PauseReason = "等人",
            Index = 2,
            Items = { Craft("done"), Craft("short", finished: true, shortage: true), Craft("now") },
        };
        var paused = PlanEditor.ClearFinished(held);
        Assert.Equal(new[] { "short", "now" }, paused.Items.Select(item => item.ActionId));
        Assert.Equal(1, paused.Index);
        Assert.True(paused.Paused);
        Assert.Equal("等人", paused.PauseReason);
        Assert.Equal("材料不够", QueueMarks.For(paused, 0).Status);
        Assert.Equal("暂停", QueueMarks.For(paused, 1).Status);

        var tail = new QueuePlan
        {
            Started = true,
            Index = 0,
            Items = { Craft("now"), Craft("done", finished: true), Craft("later") },
        };
        var trimmed = PlanEditor.ClearFinished(tail);
        Assert.Equal(new[] { "now", "later" }, trimmed.Items.Select(item => item.ActionId));
        Assert.Equal(0, trimmed.Index);
        Assert.Equal("当前", QueueMarks.For(trimmed, 0).Status);
    }

    [Fact]
    public void CanClearFinished_NeedsAnEndedRow_AndDoesNotChangeCanClear()
    {
        Assert.False(QueueUiState.CanClearFinished(null));
        Assert.False(QueueUiState.CanClearFinished(new QueuePlan()));
        var pending = new QueuePlan
        {
            Started = true,
            Items = { Craft("oak") },
        };
        Assert.False(QueueUiState.CanClearFinished(pending));
        Assert.True(QueueUiState.CanClear(pending, false));

        var paused = new QueuePlan { Started = true, Paused = true, Items = { Craft("oak") } };
        Assert.False(QueueUiState.CanClearFinished(paused));
        Assert.Equal("暂停", QueueMarks.For(paused, 0).Status);

        var shortRow = new QueuePlan
        {
            Index = 1,
            Items = { Craft("short", finished: true, shortage: true), Craft("later") },
        };
        Assert.False(QueueUiState.CanClearFinished(shortRow));
        Assert.Equal("材料不够", QueueMarks.For(shortRow, 0).Status);

        var ended = new QueuePlan { Index = 1, Items = { Craft("done"), Craft("now") } };
        Assert.True(QueueUiState.CanClearFinished(ended));
    }

    [Fact]
    public void ClearFinished_DoesNotReplaceTheArmedCurrent()
    {
        var loop = new QueueLoop(true);
        var plan = new QueuePlan
        {
            Started = true,
            Index = 1,
            Items =
            {
                new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 3 } },
                new PlanItem { ActionId = "fish", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 5 } },
            },
        };
        var armed = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
        Assert.True(armed.Start);
        Assert.Equal("fish", armed.ActionId);

        var dropped = PlanEditor.ClearFinished(plan);
        var outcome = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, CurrentRunning = true }, dropped);
        Assert.False(outcome.StopCurrent);
        Assert.False(outcome.Start);
        Assert.False(outcome.Replace);
        Assert.Equal(0, dropped.Index);
        Assert.Equal("fish", dropped.Items[0].ActionId);
        Assert.True(dropped.Started);
        Assert.False(dropped.Paused);
    }

    [Fact]
    public void Clear_WritesEmptyUnstartedFile()
    {
        var root = Directory.CreateTempSubdirectory("melvor-clear-file");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            PlanStore.Write(path, new QueuePlan
            {
                Started = true,
                Paused = true,
                Index = 1,
                Items = { new PlanItem { ActionId = "fish", Stop = new StopSpec { Kind = StopKind.Forever } } },
            });
            PlanStore.Write(path, PlanEditor.Clear(PlanStore.Read(path)!));
            var after = PlanStore.Read(path)!;
            Assert.False(after.Started);
            Assert.False(after.Paused);
            Assert.Equal(0, after.Index);
            Assert.Empty(after.Items);
            Assert.DoesNotContain("fish", File.ReadAllText(path), StringComparison.Ordinal);
        }
        finally
        {
            root.Delete(true);
        }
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

    static IReadOnlyList<CatalogNode> Gems() => new[]
    {
        new CatalogNode
        {
            Id = "MelvorBase:Mining", Name = "采矿",
            Children = { CatalogNode.Leaf("MelvorBase:Mining>MelvorBase:Sapphire", "蓝宝石矿脉"), CatalogNode.Leaf("MelvorBase:Mining>MelvorBase:IronOre", "铁矿") },
        },
        new CatalogNode
        {
            Id = "MelvorBase:Crafting", Name = "制造",
            Children =
            {
                new CatalogNode
                {
                    Id = "jewelry", Name = "珠宝和宝石",
                    Children = { CatalogNode.Leaf("MelvorBase:Crafting>MelvorBase:Sapphire", "蓝宝石") },
                },
            },
        },
    };

    [Fact]
    public void QualifiedSapphire_ShowsItsOwnSkill()
    {
        Assert.Equal("制造 > 珠宝和宝石 > 蓝宝石", CatalogPath.Find(Gems(), "MelvorBase:Crafting>MelvorBase:Sapphire"));
        Assert.Equal("采矿 > 蓝宝石矿脉", CatalogPath.Find(Gems(), "MelvorBase:Mining>MelvorBase:Sapphire"));
    }

    [Fact]
    public void BareIronOre_ShowsTheOnlyMiningLeaf()
    {
        Assert.Equal("采矿 > 铁矿", CatalogPath.Find(Gems(), "MelvorBase:IronOre"));
    }

    [Fact]
    public void BareSapphire_ShowsTheFirstSkill_AndStillCountsAsListed()
    {
        Assert.Equal("采矿 > 蓝宝石矿脉", CatalogPath.Find(Gems(), "MelvorBase:Sapphire"));
        Assert.True(PlanEditor.ContainsLeaf(Gems(), "MelvorBase:Sapphire"));
        Assert.True(PlanEditor.ContainsLeaf(Gems(), "MelvorBase:Crafting>MelvorBase:Sapphire"));
    }

    [Fact]
    public void OldBlueprint_AppendsBareAddressWithoutRewritingIt()
    {
        var blueprint = new BlueprintFile
        {
            Version = 1,
            Items = { new BlueprintItem { ActionId = "MelvorBase:Sapphire", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 } } },
        };
        var edited = BlueprintEditor.TryAppend(new QueuePlan(), Gems(), blueprint);
        Assert.True(edited.Ok, edited.Error);
        Assert.Equal("MelvorBase:Sapphire", edited.Plan!.Items[0].ActionId);
    }

    [Fact]
    public void CombatLeaf_KeepsTheRawMonsterId()
    {
        var skill = CombatCatalog.Build(
            new CombatCatalog.Loadout[] { new("MelvorBase:Loadout1", "近战1", true) },
            new CombatCatalog.Area[]
            {
                new("MelvorBase:Cave", "洞穴", "宝石群岛", false, new CombatCatalog.Monster[]
                {
                    new("MelvorBase:SapphireDragon", "蓝宝石龙", 40),
                }),
            });
        var dragon = skill.Children[0].Children[0].Children[0].Children[0];
        Assert.Equal("MelvorBase:SapphireDragon", dragon.Id);
        Assert.Equal("战斗 > 近战1 > 宝石群岛 > 洞穴 > 蓝宝石龙", CatalogPath.Find(new[] { skill }, dragon.Id));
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
        var scheduler = new[] { "QueueLoop.cs", "StopMembers.cs", "StartMembers.cs" };
        var text = string.Join("\n", scheduler.Select(name => File.ReadAllText(Path.Combine(root, name))));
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
        Assert.Contains("steam://rungameid/", open, StringComparison.Ordinal);
        Assert.DoesNotContain("Melvor2.exe", open, StringComparison.Ordinal);
        Assert.DoesNotContain("plans.json", open, StringComparison.Ordinal);
        var watch = Slice(source, "private void WatchGame(object? sender, EventArgs e)", "private Process? FindRunningGame()");
        Assert.Contains("SteamHandoffGrace", watch, StringComparison.Ordinal);
        Assert.DoesNotContain("_watch.Stop()", watch, StringComparison.Ordinal);
        Assert.DoesNotContain("StatusText = \"游戏已退出", watch, StringComparison.Ordinal);
        Assert.DoesNotContain("plans.json", watch, StringComparison.Ordinal);
        var never = Slice(watch, "if (_game == null)", "else");
        Assert.Contains("Steam 还没把游戏拉起来", never, StringComparison.Ordinal);
        Assert.DoesNotContain("已退出", never, StringComparison.Ordinal);
        Assert.DoesNotContain("未在运行", never, StringComparison.Ordinal);
        Assert.Contains("游戏已退出 退出码", watch, StringComparison.Ordinal);
        Assert.Contains("StatusText = \"游戏未在运行\"", watch, StringComparison.Ordinal);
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

    [Fact]
    public void RecipeRequirementsUnmet_IsRecipeUnavailable()
    {
        var pair = new RecipePair { Key = new IdBox { Id = "MelvorBase:Ruby" }, Value = new RecipeValue() };
        var component = new RecipeStartComponent
        {
            ActiveRecipes = new object[] { pair },
            RequirementsMet = false,
        };
        var entity = new FakeEntity { Id = "MelvorBase:Crafting" };
        entity.Components["crafting"] = component;
        var log = NewLog(out var path);
        Assert.False(LiveStop.TryStart(new FakeGame(new[] { entity }), Decision, "MelvorBase:Crafting>MelvorBase:Ruby", log));
        Assert.True(LiveStop.LastStartRecipeUnavailable);
        Assert.False(LiveStop.LastStartMissingMaterials);
        Assert.Contains("配方条件不满足，不能做", File.ReadAllText(path), StringComparison.Ordinal);
    }

    [Fact]
    public void RecipeMissingMaterials_IsRecipeUnavailableAndMissingMaterials()
    {
        var pair = new RecipePair { Key = new IdBox { Id = "MelvorBase:Ruby" }, Value = new RecipeValue() };
        var component = new RecipeStartComponent
        {
            ActiveRecipes = new object[] { pair },
            CanMake = false,
        };
        var entity = new FakeEntity { Id = "MelvorBase:Crafting" };
        entity.Components["crafting"] = component;
        var log = NewLog(out var path);
        Assert.False(LiveStop.TryStart(new FakeGame(new[] { entity }), Decision, "MelvorBase:Crafting>MelvorBase:Ruby", log));
        Assert.True(LiveStop.LastStartRecipeUnavailable);
        Assert.True(LiveStop.LastStartMissingMaterials);
        Assert.Contains("材料不够，不能做", File.ReadAllText(path), StringComparison.Ordinal);
    }

    [Fact]
    public void FishingSpot_SetsLocation_SelectsRecipe_AndStarts()
    {
        var fish = new ActiveFish { Recipe = new IdBox { Id = "MelvorBase:Glowfin" } };
        var spot = new ActiveSpot
        {
            Location = new IdBox { Id = "MelvorBase:GlowingRift" },
            Recipes = new object[] { fish },
        };
        var component = new FishingStartComponent
        {
            Id = "MelvorBase:GlowingRift",
            Locations = new[] { new FishPair { Key = spot.Location, Value = spot } },
        };
        var entity = new FakeEntity();
        entity.Components["fishing"] = component;
        var log = NewLog(out _);
        Assert.True(LiveStop.TryStart(new FakeGame(new[] { entity }), Decision, "MelvorBase:GlowingRift", log));
        Assert.Same(spot, component.CurrentLocation);
        Assert.Same(fish, component.Selected);
        Assert.True(component.Started);
    }

    [Fact]
    public void FishingSpot_TryStartFalse_StillCountsWhenSelectionStartsIt()
    {
        var fish = new ActiveFish { Recipe = new IdBox { Id = "MelvorBase:GlowingRift" } };
        var spot = new ActiveSpot
        {
            Location = new IdBox { Id = "MelvorBase:GlowingRift" },
            Recipes = new object[] { fish },
        };
        var component = new FishingStartComponent
        {
            Id = "MelvorBase:GlowingRift",
            Locations = new[] { new FishPair { Key = spot.Location, Value = spot } },
            TryStartReturns = false,
        };
        var entity = new FakeEntity();
        entity.Components["fishing"] = component;
        var log = NewLog(out _);
        Assert.True(LiveStop.TryStart(new FakeGame(new[] { entity }), Decision, "MelvorBase:GlowingRift", log));
        Assert.True(component.Started);
    }

    [Fact]
    public void Woodcutting_TryStartFalse_UsesStartCuttingTree()
    {
        var tree = new GatherNode { Id = "MelvorBase:TeakTree" };
        var component = new GatherComponent { Id = "MelvorBase:TeakTree", Trees = new[] { tree } };
        var entity = new FakeEntity();
        entity.Components["wood"] = component;
        var log = NewLog(out var path);
        Assert.True(LiveStop.TryStart(new FakeGame(new[] { entity }), Decision, "MelvorBase:TeakTree", log));
        Assert.True(component.IsStarted);
        Assert.Contains("StartCuttingTree", File.ReadAllText(path), StringComparison.Ordinal);
    }

    sealed class IdBox
    {
        public string? Id { get; set; }
    }

    sealed class FishPair
    {
        public object? Key { get; set; }
        public object? Value { get; set; }
    }

    sealed class ActiveSpot
    {
        public IdBox? Location { get; set; }
        public object[] Recipes { get; set; } = Array.Empty<object>();
    }

    sealed class ActiveFish
    {
        public IdBox? Recipe { get; set; }
    }

    sealed class RecipePair
    {
        public IdBox? Key { get; set; }
        public object? Value { get; set; }
    }

    sealed class RecipeValue
    {
    }

    sealed class RecipeStartComponent : ActionComponent
    {
        public string? Id { get; set; } = "MelvorBase:Ruby";
        public object[] ActiveRecipes { get; set; } = Array.Empty<object>();
        public bool CanMake { get; set; } = true;
        public bool RequirementsMet { get; set; } = true;

        public bool CanCreateRecipe(RecipeValue recipe) => CanMake;
        public bool AreRecipeRequirementsMet(RecipeValue recipe) => RequirementsMet;
        public bool TryStart() => false;
    }

    sealed class GatherNode
    {
        public string? Id { get; set; }
    }

    sealed class GatherComponent : ActionComponent
    {
        public string? Id { get; set; }
        public GatherNode[] Trees { get; set; } = Array.Empty<GatherNode>();
        public bool IsStarted { get; private set; }
        public GatherNode? CurrentDescription { get; private set; }

        public void SelectTree(GatherNode tree) { }

        public void StartCuttingTree(GatherNode tree)
        {
            IsStarted = true;
            CurrentDescription = tree;
        }

        public bool TryStart() => false;
    }

    sealed class FishingStartComponent : ActionComponent
    {
        public string? Id { get; set; }
        public object? Locations { get; set; }
        public object? CurrentLocation { get; private set; }
        public object? Selected { get; private set; }
        public bool Started { get; private set; }
        public bool IsStarted => Started;
        public IdBox? CurrentDescription { get; private set; }
        public bool TryStartReturns { get; set; } = true;

        public void SetCurrentLocation(ActiveSpot spot) => CurrentLocation = spot;

        public void SelectRecipe(ActiveFish fish)
        {
            Selected = fish;
            Started = true;
            CurrentDescription = fish.Recipe;
        }

        public bool TryStart() => TryStartReturns;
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
        var state = CascadeState.Compute(Tree(), new CatalogNode?[] { null, null, null, null });
        Assert.True(state.LevelVisible[0]);
        Assert.False(state.LevelVisible[1]);
        Assert.False(state.AddEnabled);
        Assert.Null(state.SelectedLeaf);
    }

    [Fact]
    public void SkillSelected_NextLevelVisible_ButNoLeafYet()
    {
        var tree = Tree();
        var state = CascadeState.Compute(tree, new CatalogNode?[] { tree[0], null, null, null });
        Assert.True(state.LevelVisible[0]);
        Assert.True(state.LevelVisible[1]);
        Assert.False(state.AddEnabled);
        Assert.Null(state.SelectedLeaf);
    }

    [Fact]
    public void LeafSelected_AddEnabled()
    {
        var tree = Tree();
        var state = CascadeState.Compute(tree, new CatalogNode?[] { tree[0], tree[0].Children[0], tree[0].Children[0].Children[0], null });
        Assert.True(state.AddEnabled);
        Assert.Equal("shallow-pools", state.SelectedLeaf!.Id);
    }

    [Fact]
    public void ShallowSkill_LeafAtSecondLevel_AddEnabled()
    {
        var tree = Tree();
        var state = CascadeState.Compute(tree, new CatalogNode?[] { tree[1], tree[1].Children[0], null, null });
        Assert.True(state.AddEnabled);
        Assert.Equal("normal-tree", state.SelectedLeaf!.Id);
        Assert.False(state.LevelVisible[2]);
    }

    [Fact]
    public void GroupSelectedAtDeepLevel_AddDisabled()
    {
        var tree = Tree();
        var state = CascadeState.Compute(tree, new CatalogNode?[] { tree[0], tree[0].Children[0], null, null });
        Assert.False(state.AddEnabled);
        Assert.Null(state.SelectedLeaf);
    }
}

public sealed class CatalogLevelTests
{
    [Fact]
    public void WriteRead_RoundTripsLevel()
    {
        var root = Directory.CreateTempSubdirectory("melvor-catalog-level");
        try
        {
            var path = Path.Combine(root.FullName, "catalog.json");
            var catalog = new[]
            {
                new CatalogNode
                {
                    Id = "fishing", Name = "钓鱼", Level = 15,
                    Children =
                    {
                        new CatalogNode
                        {
                            Id = "shallows", Name = "浅滩", Level = 20,
                            Children = { CatalogNode.Leaf("shallow-pools", "浅水潭") },
                        },
                    },
                },
                new CatalogNode { Id = "woodcutting", Name = "伐木" },
            };
            CatalogStore.Write(path, catalog);
            var read = CatalogStore.Read(path);
            Assert.NotNull(read);
            Assert.Equal(15, read![0].Level);
            Assert.Equal(20, read[0].Children[0].Level);
            Assert.Null(read[0].Children[0].Children[0].Level);
            Assert.Null(read[1].Level);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void NullLevel_NotSerialized()
    {
        var root = Directory.CreateTempSubdirectory("melvor-catalog-level");
        try
        {
            var path = Path.Combine(root.FullName, "catalog.json");
            CatalogStore.Write(path, new[] { new CatalogNode { Id = "woodcutting", Name = "伐木", Children = { CatalogNode.Leaf("normal-tree", "普通树") } } });
            var json = File.ReadAllText(path);
            Assert.DoesNotContain("level", json, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void Level_Serialized()
    {
        var root = Directory.CreateTempSubdirectory("melvor-catalog-level");
        try
        {
            var path = Path.Combine(root.FullName, "catalog.json");
            CatalogStore.Write(path, new[] { new CatalogNode { Id = "fishing", Name = "钓鱼", Level = 15 } });
            var json = File.ReadAllText(path);
            Assert.Contains("\"level\": 15", json, StringComparison.Ordinal);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void OldFile_WithoutLevel_ReadsAsNull()
    {
        var root = Directory.CreateTempSubdirectory("melvor-catalog-level");
        try
        {
            var path = Path.Combine(root.FullName, "catalog.json");
            File.WriteAllText(path, """{"skills":[{"id":"fishing","name":"钓鱼","children":[]}]}""");
            var read = CatalogStore.Read(path);
            Assert.NotNull(read);
            Assert.Single(read!);
            Assert.Null(read[0].Level);
        }
        finally
        {
            root.Delete(true);
        }
    }
}

public sealed class ExperienceExtractionTests
{
    sealed class FakeRecipe
    {
        public FakeRequirements? Requirements { get; set; }
    }

    sealed class FakeRequirements
    {
        public List<object> Conditions { get; set; } = new();
    }

    sealed class FakeExperienceCondition
    {
        public int Experience { get; set; }
    }

    sealed class FakeOtherCondition
    {
    }

    [Fact]
    public void ExperienceCondition_ReturnsExperience()
    {
        var recipe = new FakeRecipe
        {
            Requirements = new FakeRequirements
            {
                Conditions =
                {
                    new FakeOtherCondition(),
                    new FakeExperienceCondition { Experience = 500 },
                },
            },
        };
        Assert.Equal(500, LiveWorld.ExperienceOf(recipe));
    }

    [Fact]
    public void NoExperienceCondition_ReturnsNull()
    {
        var recipe = new FakeRecipe
        {
            Requirements = new FakeRequirements { Conditions = { new FakeOtherCondition() } },
        };
        Assert.Null(LiveWorld.ExperienceOf(recipe));
    }

    [Fact]
    public void MissingRequirements_ReturnsNull()
    {
        Assert.Null(LiveWorld.ExperienceOf(new FakeRecipe()));
    }

    [Fact]
    public void ZeroExperience_ReturnsNull()
    {
        var recipe = new FakeRecipe
        {
            Requirements = new FakeRequirements { Conditions = { new FakeExperienceCondition() } },
        };
        Assert.Null(LiveWorld.ExperienceOf(recipe));
    }
}

public sealed class CatalogSortTests
{
    [Fact]
    public void ByLevel_OrdersAscending_NullLast_Stable()
    {
        var nodes = new[]
        {
            new CatalogNode { Id = "b", Name = "b", Level = 20 },
            new CatalogNode { Id = "n1", Name = "n1" },
            new CatalogNode { Id = "a", Name = "a", Level = 10 },
            new CatalogNode { Id = "c", Name = "c", Level = 20 },
            new CatalogNode { Id = "n2", Name = "n2" },
        };
        var sorted = CatalogSort.ByLevel(nodes).Select(node => node.Id).ToArray();
        Assert.Equal(new[] { "a", "b", "c", "n1", "n2" }, sorted);
    }

    [Fact]
    public void ByLevel_Empty_ReturnsEmpty()
    {
        Assert.Empty(CatalogSort.ByLevel(Array.Empty<CatalogNode>()));
    }
}

public sealed class ProgressTests
{
    [Fact]
    public void BankGain_CountsHowManyWereGathered()
    {
        var progress = ProgressMath.Gain(252, 267, 1000);
        Assert.NotNull(progress);
        Assert.Equal(15, progress.Done);
        Assert.Equal(1000, progress.Target);
        Assert.Equal("1%", ProgressMath.PercentLabel(progress));
        Assert.False(ProgressMath.ShouldForceStop(false, progress));
        Assert.True(ProgressMath.ShouldForceStop(false, ProgressMath.Gain(252, 1252, 1000)));
        Assert.Null(ProgressMath.Gain(252, 267, 0));
        Assert.Equal(0, ProgressMath.Gain(252, 200, 1000)!.Done);
    }

    [Fact]
    public void CraftCount_WritesFiveOfTwenty()
    {
        var stat = new RocksHitStatistic { Value = 100 };
        var sample = CaptureCount(stat, 20);
        stat.Value = 105;
        var progress = LiveProgress.Measure(StopKind.CraftCount, sample);
        Assert.NotNull(progress);
        Assert.Equal(5, progress.Done);
        Assert.Equal(20, progress.Target);
        var path = WriteProgress(progress);
        try
        {
            var json = File.ReadAllText(path);
            Assert.Contains("\"done\": 5", json, StringComparison.Ordinal);
            Assert.Contains("\"target\": 20", json, StringComparison.Ordinal);
            Assert.Equal(5, ProgressStore.Read(path)!.Done);
            Assert.Equal(20, ProgressStore.Read(path)!.Target);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    [Fact]
    public void MiningCraftCount_Reached_EndsItem_AndQueueStartsNext()
    {
        var stat = new RocksHitStatistic { Value = 0 };
        var sample = CaptureCount(stat, 20);
        stat.Value = 20;
        var progress = LiveProgress.Measure(StopKind.CraftCount, sample);
        Assert.True(ProgressMath.ShouldForceStop(false, progress));

        var loop = new QueueLoop(true);
        var plan = new QueuePlan
        {
            Started = true,
            Items =
            {
                new PlanItem { ActionId = "tin", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 20 } },
                new PlanItem { ActionId = "copper", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 5 } },
            },
        };
        Assert.Equal("tin", loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan).ActionId);
        var next = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ConditionMet = true, ActionStopped = true }, plan);
        Assert.Equal(1, plan.Index);
        Assert.Equal("copper", next.ActionId);
    }

    [Fact]
    public void CraftCount_Reached_StopsEvenWhenGameAlsoHasACondition()
    {
        var progress = new TaskProgress { Done = 20, Target = 20 };
        Assert.True(ProgressMath.ShouldForceStop(true, progress));
        Assert.True(ProgressMath.ShouldForceStop(false, progress));
        Assert.False(ProgressMath.ShouldForceStop(false, null));
    }

    [Fact]
    public void CompletionEvent_WritesPercentAndReachesTarget()
    {
        var component = new CountingAction { Id = "MelvorBase:Glowfin" };
        var entity = new FakeEntity();
        entity.Components["action"] = component;
        var sample = LiveProgress.Capture(new FakeGame(new[] { entity }), "MelvorBase:Glowfin", new StopSpec { Kind = StopKind.CraftCount, Count = 10 });
        var started = LiveProgress.Measure(StopKind.CraftCount, sample);
        Assert.Equal(0, started!.Done);
        Assert.Equal(10, started.Target);
        Assert.Equal("0%", ProgressMath.PercentLabel(started));
        component.Fire();
        component.Fire();
        var progress = LiveProgress.Measure(StopKind.CraftCount, sample);
        Assert.Equal(2, progress!.Done);
        Assert.Equal("20%", ProgressMath.PercentLabel(progress));
        for (var i = 0; i < 8; i++)
            component.Fire();
        var done = LiveProgress.Measure(StopKind.CraftCount, sample);
        Assert.True(ProgressMath.ShouldForceStop(true, done));
    }

    [Fact]
    public void NoReadableCount_DoesNotPretendDone()
    {
        var bag = new StatList { SimpleStatistics = new object[] { new TimeSpentStatistic { Value = 50 } } };
        var action = new FakeActionComponent { Id = "tin" };
        var entity = new FakeEntity();
        entity.Components["action"] = action;
        entity.Components["stats"] = bag;
        var sample = LiveProgress.Capture(new FakeGame(new[] { entity }), "tin", new StopSpec { Kind = StopKind.CraftCount, Count = 20 });
        Assert.Null(sample.CountBaseline);
        Assert.Null(LiveProgress.Measure(StopKind.CraftCount, sample));
    }

    [Fact]
    public void Level_WritesCurrentOverTarget()
    {
        var xp = new ExperienceProbe { Level = 40 };
        var entity = new FakeEntity { Id = "MelvorBase:Mining" };
        entity.Components["xp"] = xp;
        var sample = LiveProgress.Capture(new FakeGame(new[] { entity }), "rock", new StopSpec { Kind = StopKind.Level, SkillId = "MelvorBase:Mining", Level = 50 });
        var progress = LiveProgress.Measure(StopKind.Level, sample);
        Assert.NotNull(progress);
        Assert.Equal(40, progress.Done);
        Assert.Equal(50, progress.Target);
        var path = WriteProgress(progress);
        try
        {
            var read = ProgressStore.Read(path);
            Assert.Equal(40, read!.Done);
            Assert.Equal(50, read.Target);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    [Fact]
    public void Exhaust_WritesConsumedOverStartingStock()
    {
        var item = new StockItem();
        var bag = new StockBag { Amount = 100 };
        var action = new StockAction
        {
            Id = "oak",
            Inventory = bag,
            Config = new StockConfig
            {
                Recipes = new[]
                {
                    new StockRecipe
                    {
                        Id = "oak",
                        Ingredients = new StockIngredients { Items = new[] { new StockItemQty { Item = item } } },
                    },
                },
            },
        };
        var entity = new FakeEntity();
        entity.Components["action"] = action;
        var sample = LiveProgress.Capture(new FakeGame(new[] { entity }), "oak", new StopSpec { Kind = StopKind.Exhaust });
        Assert.Equal(100, sample.StockBaseline);
        bag.Amount = 60;
        var progress = LiveProgress.Measure(StopKind.Exhaust, sample);
        Assert.NotNull(progress);
        Assert.Equal(40, progress.Done);
        Assert.Equal(100, progress.Target);
        var path = WriteProgress(progress);
        try
        {
            var read = ProgressStore.Read(path);
            Assert.Equal(40, read!.Done);
            Assert.Equal(100, read.Target);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    [Fact]
    public void Forever_DoesNotShowPercent()
    {
        var sample = LiveProgress.Capture(new FakeGame(Array.Empty<object>()), "x", new StopSpec { Kind = StopKind.Forever });
        Assert.Null(LiveProgress.Measure(StopKind.Forever, sample));
    }

    [Fact]
    public void BankFull_DoesNotWriteProgressFile()
    {
        var sample = LiveProgress.Capture(new FakeGame(Array.Empty<object>()), "x", new StopSpec { Kind = StopKind.BankFull });
        Assert.Null(LiveProgress.Measure(StopKind.BankFull, sample));
        var dir = Directory.CreateTempSubdirectory("melvor-progress");
        var path = Path.Combine(dir.FullName, "progress.json");
        try
        {
            ProgressStore.Write(path, new TaskProgress { Done = 1, Target = 2 });
            ProgressStore.Publish(path, null);
            Assert.False(File.Exists(path));
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public void FiveOfTwenty_Is25Percent_AndFollowsFileUpdates()
    {
        var dir = Directory.CreateTempSubdirectory("melvor-progress");
        var path = Path.Combine(dir.FullName, "progress.json");
        try
        {
            ProgressStore.Write(path, new TaskProgress { Done = 5, Target = 20 });
            Assert.Equal(25, ProgressMath.Percent(ProgressStore.Read(path)));
            Assert.Equal("25%", ProgressMath.PercentLabel(ProgressStore.Read(path)));
            ProgressStore.Write(path, new TaskProgress { Done = 10, Target = 20 });
            Assert.Equal("50%", ProgressMath.PercentLabel(ProgressStore.Read(path)));
            File.Delete(path);
            Assert.Null(ProgressMath.PercentLabel(ProgressStore.Read(path)));
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public void QueueForm_ReadsProgressEachRefresh()
    {
        var source = File.ReadAllText(Path.Combine(StartMemberTests.RepoRoot(), "MelvorQueueLauncher", "QueueForm.cs"));
        Assert.Contains("progress.json", source, StringComparison.Ordinal);
        Assert.Contains("PercentLabel", source, StringComparison.Ordinal);
        Assert.Contains("RefreshProgress(false)", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CookedStatistic_OnBaseList_CountsAndStopPercentFillsGap()
    {
        var cooked = new RecipesCookedStatistic { Value = 3 };
        var stats = new CookingStatistics { SimpleStatistics = new List<SimpleStat> { cooked } };
        var until = new UntilHost { StopCondition = new StopProbe { ProgressPercent = 0.5 } };
        var action = new FakeActionComponent { Id = "MelvorBase:Glowfin" };
        var entity = new FakeEntity();
        entity.Components["action"] = action;
        entity.Components["stats"] = stats;
        entity.Components["until"] = until;
        var sample = LiveProgress.Capture(new FakeGame(new[] { entity }), "MelvorBase:Glowfin", new StopSpec { Kind = StopKind.CraftCount, Count = 10 });
        Assert.Equal(3, sample.CountBaseline);
        cooked.Value = 8;
        var progress = LiveProgress.Measure(StopKind.CraftCount, sample);
        Assert.Equal(5, progress!.Done);
        Assert.Equal(10, progress.Target);

        var percentOnly = new ProgressSample { CountTarget = 10, StopHost = until };
        var fromPercent = LiveProgress.Measure(StopKind.CraftCount, percentOnly);
        Assert.Equal(5, fromPercent!.Done);
        Assert.Equal(10, fromPercent.Target);
    }

    class SimpleStat
    {
        public double Value { get; set; }
    }

    sealed class RecipesCookedStatistic : SimpleStat
    {
    }

    class StatHost
    {
        public List<SimpleStat> SimpleStatistics { get; set; } = new();
    }

    sealed class CookingStatistics : StatHost
    {
    }

    sealed class StopProbe
    {
        public double ProgressPercent { get; set; }
    }

    sealed class UntilHost
    {
        public StopProbe? StopCondition { get; set; }
    }

    sealed class CountingAction : ActionComponent
    {
        public string? Id { get; set; }
        public event EventHandler? RecipeCreated;

        public void Fire() => RecipeCreated?.Invoke(this, EventArgs.Empty);
    }

    static ProgressSample CaptureCount(RocksHitStatistic stat, int target)
    {
        var bag = new StatList { SimpleStatistics = new object[] { stat } };
        var action = new FakeActionComponent { Id = "tin" };
        var entity = new FakeEntity();
        entity.Components["action"] = action;
        entity.Components["stats"] = bag;
        return LiveProgress.Capture(new FakeGame(new[] { entity }), "tin", new StopSpec { Kind = StopKind.CraftCount, Count = target });
    }

    static string WriteProgress(TaskProgress progress)
    {
        var dir = Directory.CreateTempSubdirectory("melvor-progress");
        var path = Path.Combine(dir.FullName, "progress.json");
        ProgressStore.Write(path, progress);
        return path;
    }

    sealed class StatList
    {
        public object[] SimpleStatistics { get; set; } = Array.Empty<object>();
    }

    sealed class RocksHitStatistic
    {
        public long Value { get; set; }
    }

    sealed class TimeSpentStatistic
    {
        public long Value { get; set; }
    }

    sealed class ExperienceProbe
    {
        public int Level { get; set; }
    }

    sealed class StockAction : ActionComponent
    {
        public string? Id { get; set; }
        public object? Config { get; set; }
        public object? Inventory { get; set; }
    }

    sealed class StockConfig
    {
        public StockRecipe[] Recipes { get; set; } = Array.Empty<StockRecipe>();
    }

    sealed class StockRecipe
    {
        public string? Id { get; set; }
        public StockIngredients? Ingredients { get; set; }
    }

    sealed class StockIngredients
    {
        public StockItemQty[] Items { get; set; } = Array.Empty<StockItemQty>();
    }

    sealed class StockItemQty
    {
        public object? Item { get; set; }
    }

    sealed class StockItem
    {
    }

    sealed class StockBag
    {
        public long Amount;
        public long GetQuantity(object item) => Amount;
    }
}

public sealed class BlueprintTests
{
    static CatalogNode[] Catalog() => new[]
    {
        new CatalogNode
        {
            Id = "woodcutting",
            Name = "伐木",
            Children = { CatalogNode.Leaf("oak", "橡木"), CatalogNode.Leaf("tin", "锡") },
        },
    };

    static QueuePlan Sample() => new()
    {
        Paused = true,
        Started = true,
        Index = 0,
        Items =
        {
            new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Level, SkillId = "woodcutting", Level = 40 } },
            new PlanItem { ActionId = "tin", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 3 } },
            new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Forever } },
        },
    };

    static BlueprintFile Three() => new()
    {
        Version = 1,
        Items =
        {
            new BlueprintItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Level, SkillId = "woodcutting", Level = 40 } },
            new BlueprintItem { ActionId = "tin", Stop = new StopSpec { Kind = StopKind.Forever } },
            new BlueprintItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Exhaust } },
        },
    };

    [Fact]
    public void RoundTrip_WritesVersionAndOmitsEmptyStopFields()
    {
        var root = Directory.CreateTempSubdirectory("melvor-blueprint");
        try
        {
            var path = Path.Combine(root.FullName, "蓝图.json");
            var blueprint = new BlueprintFile
            {
                Version = 1,
                Items =
                {
                    new BlueprintItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Level, SkillId = "woodcutting", Level = 40 } },
                    new BlueprintItem { ActionId = "tin", Stop = new StopSpec { Kind = StopKind.Forever } },
                },
            };
            BlueprintStore.Write(path, blueprint);
            var json = File.ReadAllText(path);
            Assert.Contains("\"version\": 1", json, StringComparison.Ordinal);
            Assert.Contains("\"kind\": \"level\"", json, StringComparison.Ordinal);
            Assert.Contains("\"kind\": \"forever\"", json, StringComparison.Ordinal);
            Assert.DoesNotContain("amount", json, StringComparison.Ordinal);
            Assert.DoesNotContain("paused", json, StringComparison.Ordinal);
            Assert.DoesNotContain("started", json, StringComparison.Ordinal);
            Assert.DoesNotContain("\"index\"", json, StringComparison.Ordinal);

            var read = BlueprintStore.Read(path)!;
            var levelStop = read.Items[0].Stop!;
            var foreverStop = read.Items[1].Stop!;
            Assert.Equal(1, read.Version);
            Assert.Equal(StopKind.Level, levelStop.Kind);
            Assert.Equal(40, levelStop.Level);
            Assert.Equal("woodcutting", levelStop.SkillId);
            Assert.Equal(StopKind.Forever, foreverStop.Kind);
            Assert.Null(foreverStop.Level);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void TryTake_KeepsTableOrder_AndRejectsOutOfRange()
    {
        var plan = Sample();
        var taken = BlueprintEditor.TryTake(plan, new[] { 2, 0 });
        Assert.True(taken.Ok);
        var blueprint = taken.Blueprint!;
        var firstStop = blueprint.Items[0].Stop!;
        var thirdStop = blueprint.Items[1].Stop!;
        Assert.Equal(new[] { "oak", "oak" }, blueprint.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(StopKind.Level, firstStop.Kind);
        Assert.Equal(40, firstStop.Level);
        Assert.Equal(StopKind.Forever, thirdStop.Kind);
        Assert.Equal(1, blueprint.Version);

        var missed = BlueprintEditor.TryTake(plan, new[] { 0, 3 });
        Assert.False(missed.Ok);
        Assert.Null(missed.Blueprint);
        Assert.Equal("选中的任务已经不在队列里", missed.Error);
        Assert.Equal(3, plan.Items.Count);
        Assert.Equal(0, plan.Index);
    }

    [Fact]
    public void TryAppend_AddsAfterExisting_AndKeepsPlace()
    {
        var plan = new QueuePlan
        {
            Paused = true,
            Started = true,
            Index = 0,
            Items =
            {
                new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Forever } },
                new PlanItem { ActionId = "tin", Stop = new StopSpec { Kind = StopKind.Exhaust } },
            },
        };
        var edited = BlueprintEditor.TryAppend(plan, Catalog(), Three());
        Assert.True(edited.Ok);
        Assert.Equal(new[] { "oak", "tin", "oak", "tin", "oak" }, edited.Plan!.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(StopKind.Forever, edited.Plan.Items[0].Stop.Kind);
        Assert.Equal(StopKind.Level, edited.Plan.Items[2].Stop.Kind);
        Assert.Equal(StopKind.Forever, edited.Plan.Items[3].Stop.Kind);
        Assert.Equal(StopKind.Exhaust, edited.Plan.Items[4].Stop.Kind);
        Assert.True(edited.Plan.Paused);
        Assert.True(edited.Plan.Started);
        Assert.Equal(0, edited.Plan.Index);
        Assert.Equal(2, plan.Items.Count);

        var duplicate = BlueprintEditor.TryAppend(plan, Catalog(), new BlueprintFile
        {
            Version = 1,
            Items = { new BlueprintItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Forever } } },
        });
        Assert.True(duplicate.Ok);
        Assert.Equal(new[] { "oak", "tin", "oak" }, duplicate.Plan!.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(StopKind.Forever, duplicate.Plan.Items[2].Stop.Kind);
    }

    [Fact]
    public void TryAppend_RejectsTheWholeFile()
    {
        var plan = Sample();
        var catalog = Catalog();

        Assert.Equal("这个蓝图打不开", BlueprintEditor.TryAppend(plan, catalog, null).Error);
        Assert.Equal("这个蓝图打不开", BlueprintEditor.TryAppend(plan, catalog, new BlueprintFile { Version = 2, Items = Three().Items }).Error);
        Assert.Equal("这份蓝图里没有任务", BlueprintEditor.TryAppend(plan, catalog, new BlueprintFile { Version = 1 }).Error);
        Assert.Equal("游戏还没报出动作", BlueprintEditor.TryAppend(plan, null, Three()).Error);

        var missingStop = Three();
        missingStop.Items[1].Stop = null;
        Assert.Equal("第 2 件没有结束条件", BlueprintEditor.TryAppend(plan, catalog, missingStop).Error);

        var unknownKind = Three();
        unknownKind.Items[0].Stop = new StopSpec { Kind = (StopKind)99 };
        Assert.Equal("第 1 件的结束条件不认识", BlueprintEditor.TryAppend(plan, catalog, unknownKind).Error);

        var missingLeaf = Three();
        missingLeaf.Items[1].ActionId = "missing";
        Assert.Equal("第 2 件不在目录里：missing", BlueprintEditor.TryAppend(plan, catalog, missingLeaf).Error);

        Assert.Equal(3, plan.Items.Count);
        Assert.Equal(0, plan.Index);
        Assert.True(plan.Started);

        var root = Directory.CreateTempSubdirectory("melvor-blueprint-bad");
        try
        {
            var path = Path.Combine(root.FullName, "broken.json");
            File.WriteAllText(path, "{");
            Assert.Null(BlueprintStore.Read(path));
            File.WriteAllText(path, """{ "version": 1, "items": [ { "actionId": "oak", "stop": { "kind": "nope" } } ] }""");
            Assert.Null(BlueprintStore.Read(path));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void RejectPlanPath_BlocksTheLivePlan_AllowsAnotherFile()
    {
        var root = Directory.CreateTempSubdirectory("melvor-blueprint-path");
        try
        {
            var planPath = Path.Combine(root.FullName, "plans.json");
            var other = Path.Combine(root.FullName, "other.json");
            Assert.Equal("不能保存到计划文件", BlueprintEditor.RejectPlanPath(Path.Combine(root.FullName, "PLANS.JSON"), planPath));
            Assert.Null(BlueprintEditor.RejectPlanPath(other, planPath));

            var blueprint = Three();
            BlueprintStore.Write(other, blueprint);
            var read = BlueprintStore.Read(other)!;
            Assert.Equal(3, read.Items.Count);
        }
        finally
        {
            root.Delete(true);
        }
    }
}

public sealed class ShortageTests
{
    [Fact]
    public void Plan_RoundTripsShortage_OldFileStaysFalse_CopyKeepsIt()
    {
        var root = Directory.CreateTempSubdirectory("melvor-shortage-plan");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            var plan = new QueuePlan
            {
                Started = true,
                Items = { new PlanItem { ActionId = "bolts", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 10 }, Shortage = true } },
            };
            PlanStore.Write(path, plan);
            var read = PlanStore.Read(path)!;
            Assert.True(read.Items[0].Shortage);
            Assert.Contains("\"shortage\": true", File.ReadAllText(path), StringComparison.Ordinal);
            Assert.True(read.Copy().Items[0].Shortage);

            File.WriteAllText(path, """{"paused":false,"started":true,"index":0,"items":[{"actionId":"old","stop":{"kind":"forever"}}]}""");
            var old = PlanStore.Read(path)!;
            Assert.False(old.Items[0].Shortage);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void Blueprint_DropsShortage()
    {
        var plan = new QueuePlan
        {
            Items =
            {
                new PlanItem
                {
                    ActionId = "oak",
                    Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 4 },
                    Shortage = true,
                },
            },
        };
        var taken = BlueprintEditor.TryTake(plan, new[] { 0 });
        Assert.True(taken.Ok);
        Assert.DoesNotContain("shortage", System.Text.Json.JsonSerializer.Serialize(taken.Blueprint), StringComparison.OrdinalIgnoreCase);
        var catalog = new[]
        {
            new CatalogNode { Id = "wood", Name = "伐木", Children = { CatalogNode.Leaf("oak", "橡木") } },
        };
        var appended = BlueprintEditor.TryAppend(new QueuePlan(), catalog, taken.Blueprint);
        Assert.True(appended.Ok);
        Assert.False(appended.Plan!.Items[0].Shortage);
        Assert.Equal("oak", appended.Plan.Items[0].ActionId);
        Assert.Equal(4, appended.Plan.Items[0].Stop.Count);
    }

    [Fact]
    public void Row_ShortageIsRed_DoneIsGray_CurrentIsGreen_FutureIgnoresFlag()
    {
        var plan = new QueuePlan
        {
            Started = true,
            Index = 2,
            Items =
            {
                new PlanItem { ActionId = "a", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 }, Shortage = true },
                new PlanItem { ActionId = "b", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 } },
                new PlanItem { ActionId = "c", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 } },
                new PlanItem { ActionId = "d", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 }, Shortage = true },
            },
        };
        var skipped = QueueMarks.For(plan, 0);
        var done = QueueMarks.For(plan, 1);
        var current = QueueMarks.For(plan, 2);
        var future = QueueMarks.For(plan, 3);
        Assert.Equal("材料不够", skipped.Status);
        Assert.Equal(QueueTone.Shortage, skipped.Tone);
        Assert.True(skipped.Back.R > skipped.Back.G + 20 && skipped.Back.R > skipped.Back.B + 20);
        Assert.NotEqual(QueueMarks.PausedBack, skipped.Back);
        Assert.Equal("已结束", done.Status);
        Assert.True(done.Fore.R < 200 && Math.Abs(done.Fore.R - done.Fore.G) < 40);
        Assert.True(done.Back.R < 80);
        Assert.Equal("当前", current.Status);
        Assert.True(current.Back.G > current.Back.R + 15 && current.Back.G > current.Back.B + 10);
        Assert.Equal("未开始", future.Status);
        Assert.Equal(QueueMarks.Paper, future.Back);
    }

    [Fact]
    public void Stop_MaterialsShort_Advances_MetWins_UnclearPauses()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan);
        var before = plan.Index;
        var skipped = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ActionStopped = true, MaterialsShort = true }, plan);
        MaterialSkip.NoteStop(plan, before, skipped);
        Assert.Equal(1, plan.Index);
        Assert.False(plan.Paused);
        Assert.True(skipped.Start);
        Assert.True(skipped.Shortage);
        Assert.Equal("second", skipped.ActionId);
        Assert.True(plan.Items[0].Shortage);

        var met = new QueueLoop(true);
        var donePlan = StopMemberTests.TwoCraft();
        met.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, donePlan);
        var metBefore = donePlan.Index;
        var done = met.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ActionStopped = true, ConditionMet = true, MaterialsShort = true }, donePlan);
        MaterialSkip.NoteStop(donePlan, metBefore, done);
        Assert.Equal(1, donePlan.Index);
        Assert.False(done.Shortage);
        Assert.False(donePlan.Items[0].Shortage);
        Assert.False(donePlan.Paused);

        var unclear = new QueueLoop(true);
        var held = StopMemberTests.TwoCraft();
        unclear.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, held);
        var paused = unclear.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ActionStopped = true }, held);
        Assert.True(held.Paused);
        Assert.Equal(0, held.Index);
        Assert.False(paused.Start);
        Assert.False(held.Items[0].Shortage);
    }

    [Fact]
    public void Walk_SkipsShortCrafts_UntilOneStarts_OrTheQueueEnds()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        var answers = new Queue<StartAnswer>(new[] { StartAnswer.Missing, StartAnswer.Started });
        MaterialSkip.Walk(plan, loop, _ => answers.Dequeue());
        Assert.True(plan.Items[0].Shortage);
        Assert.False(plan.Items[1].Shortage);
        Assert.Equal(1, plan.Index);
        Assert.False(plan.Paused);

        var none = new QueueLoop(true);
        var empty = StopMemberTests.TwoCraft();
        MaterialSkip.Walk(empty, none, _ => StartAnswer.Missing);
        Assert.Equal(2, empty.Index);
        Assert.True(empty.Items[0].Shortage);
        Assert.True(empty.Items[1].Shortage);
        Assert.False(empty.Paused);
    }

    [Fact]
    public void Walk_OtherRefusal_DoesNotSkip()
    {
        var loop = new QueueLoop(true);
        var plan = StopMemberTests.TwoCraft();
        MaterialSkip.Walk(plan, loop, _ => StartAnswer.Refused);
        Assert.Equal(0, plan.Index);
        Assert.False(plan.Items[0].Shortage);
        Assert.False(plan.Paused);
    }

    [Fact]
    public void Walk_ExhaustAndCombat_AreNotMarkedShort()
    {
        var exhaust = new QueuePlan
        {
            Started = true,
            Items =
            {
                new PlanItem { ActionId = "cook", Stop = new StopSpec { Kind = StopKind.Exhaust } },
                new PlanItem { ActionId = "next", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 } },
            },
        };
        MaterialSkip.Walk(exhaust, new QueueLoop(true), _ => StartAnswer.Missing);
        Assert.Equal(0, exhaust.Index);
        Assert.False(exhaust.Items[0].Shortage);

        var fight = new QueuePlan
        {
            Started = true,
            Items = { new PlanItem { ActionId = "slime", AreaId = "woods", Stop = new StopSpec { Kind = StopKind.Exhaust } } },
        };
        var called = false;
        MaterialSkip.Walk(fight, new QueueLoop(true), _ =>
        {
            called = true;
            return StartAnswer.Missing;
        });
        Assert.False(called);
        Assert.Equal(0, fight.Index);
        Assert.False(fight.Items[0].Shortage);

        var resume = new QueuePlan
        {
            Started = true,
            Index = 0,
            Items = { new PlanItem { ActionId = "bolts", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 1 }, Shortage = true } },
        };
        MaterialSkip.Walk(resume, new QueueLoop(true), _ => StartAnswer.Started);
        Assert.False(resume.Items[0].Shortage);
    }

    [Fact]
    public void TryAdd_BackKeepsPlace_FrontBecomesFirst_InvalidLeavesTheQueue()
    {
        var catalog = new[]
        {
            new CatalogNode
            {
                Id = "wood",
                Name = "伐木",
                Children = { CatalogNode.Leaf("oak", "橡木"), CatalogNode.Leaf("tin", "锡") },
            },
        };
        var plan = new QueuePlan
        {
            Started = true,
            Paused = true,
            Index = 1,
            Items =
            {
                new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Forever } },
                new PlanItem { ActionId = "tin", Stop = new StopSpec { Kind = StopKind.Exhaust } },
            },
        };
        var back = PlanEditor.TryAdd(plan, catalog, "oak", new StopSpec { Kind = StopKind.CraftCount, Count = 4 });
        Assert.True(back.Ok);
        Assert.Equal(1, back.Plan!.Index);
        Assert.True(back.Plan.Started);
        Assert.True(back.Plan.Paused);
        Assert.Equal(new[] { "oak", "tin", "oak" }, back.Plan.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(4, back.Plan.Items[2].Stop.Count);

        var front = PlanEditor.TryAdd(plan, catalog, "oak", new StopSpec { Kind = StopKind.CraftCount, Count = 3 }, atFront: true);
        Assert.True(front.Ok);
        Assert.Equal(0, front.Plan!.Index);
        Assert.True(front.Plan.Started);
        Assert.False(front.Plan.Paused);
        Assert.True(front.Plan.Items[1].Finished);
        Assert.Equal(new[] { "oak", "oak", "tin" }, front.Plan.Items.Select(item => item.ActionId).ToArray());
        Assert.Equal(3, front.Plan.Items[0].Stop.Count);
        Assert.Equal(StopKind.Forever, front.Plan.Items[1].Stop.Kind);

        Assert.False(PlanEditor.TryAdd(plan, null, "oak", new StopSpec { Kind = StopKind.Forever }, atFront: true).Ok);
        Assert.False(PlanEditor.TryAdd(plan, catalog, "missing", new StopSpec { Kind = StopKind.Forever }, atFront: true).Ok);
        Assert.False(PlanEditor.TryAdd(plan, catalog, "oak", new StopSpec { Kind = (StopKind)99 }, atFront: true).Ok);
        Assert.Equal(2, plan.Items.Count);
        Assert.Equal(1, plan.Index);
        Assert.True(plan.Paused);
        Assert.True(plan.Started);

        var appended = BlueprintEditor.TryAppend(plan, catalog, new BlueprintFile
        {
            Version = 1,
            Items = { new BlueprintItem { ActionId = "tin", Stop = new StopSpec { Kind = StopKind.Exhaust } } },
        });
        Assert.True(appended.Ok);
        Assert.Equal(1, appended.Plan!.Index);
        Assert.Equal(new[] { "oak", "tin", "tin" }, appended.Plan.Items.Select(item => item.ActionId).ToArray());
    }

    [Fact]
    public void TryBegin_KeepsRows_AndDoesNotReplaceAFileItCannotRead()
    {
        var root = Directory.CreateTempSubdirectory("melvor-begin");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            PlanStore.Write(path, new QueuePlan
            {
                Items =
                {
                    new PlanItem { ActionId = "smith", Stop = new StopSpec { Kind = StopKind.Exhaust } },
                    new PlanItem { ActionId = "thief", Stop = new StopSpec { Kind = StopKind.Exhaust } },
                },
            });
            Assert.True(PlanStore.TryBegin(path));
            var kept = PlanStore.Read(path);
            Assert.NotNull(kept);
            Assert.True(kept.Started);
            Assert.False(kept.Paused);
            Assert.Equal(new[] { "smith", "thief" }, kept.Items.Select(item => item.ActionId).ToArray());

            File.WriteAllText(path, "{ not json");
            Assert.False(PlanStore.TryBegin(path));
            Assert.Equal("{ not json", File.ReadAllText(path));
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void TryUpdate_NeverReplacesTheDiskQueueWithFewerTasks()
    {
        var root = Directory.CreateTempSubdirectory("melvor-shield");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            PlanStore.Write(path, new QueuePlan
            {
                Started = true,
                Index = 1,
                Items =
                {
                    new PlanItem { ActionId = "smith", Stop = new StopSpec { Kind = StopKind.Exhaust } },
                    new PlanItem { ActionId = "thief", Stop = new StopSpec { Kind = StopKind.Exhaust } },
                    new PlanItem { ActionId = "fish", Stop = new StopSpec { Kind = StopKind.Forever } },
                },
            });

            var empty = PlanStore.TryUpdate(path, _ => new QueuePlan { Started = false });
            Assert.False(empty.Written);
            Assert.False(empty.Unreadable);
            var afterEmpty = PlanStore.Read(path)!;
            Assert.True(afterEmpty.Started);
            Assert.Equal(1, afterEmpty.Index);
            Assert.Equal(new[] { "smith", "thief", "fish" }, afterEmpty.Items.Select(item => item.ActionId).ToArray());

            var one = PlanStore.TryUpdate(path, disk =>
            {
                disk.Items.RemoveRange(1, 2);
                return disk;
            });
            Assert.False(one.Written);
            Assert.Equal(3, PlanStore.Read(path)!.Items.Count);

            var memory = new QueuePlan
            {
                Paused = true,
                Index = 1,
                Items =
                {
                    new PlanItem { ActionId = "smith", Stop = new StopSpec { Kind = StopKind.Exhaust } },
                    new PlanItem { ActionId = "thief", Stop = new StopSpec { Kind = StopKind.Exhaust }, Shortage = true },
                    new PlanItem { ActionId = "fish", Stop = new StopSpec { Kind = StopKind.Forever } },
                },
            };
            var status = PlanStore.TryUpdate(path, disk => PlanStatus.CopyRun(memory, disk));
            Assert.True(status.Written);
            var afterStatus = PlanStore.Read(path)!;
            Assert.Equal(3, afterStatus.Items.Count);
            Assert.True(afterStatus.Paused);
            Assert.Equal(1, afterStatus.Index);
            Assert.True(afterStatus.Items[1].Shortage);

            Assert.False(PlanStore.TryUpdate(path, disk => PlanStatus.CopyRun(new QueuePlan { Paused = false }, disk)).Written);
            Assert.Equal(3, PlanStore.Read(path)!.Items.Count);

            var appended = PlanStore.TryUpdate(path, disk =>
            {
                disk.Items.Add(new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Forever } });
                return disk;
            });
            Assert.True(appended.Written);
            Assert.Equal(new[] { "smith", "thief", "fish", "oak" }, PlanStore.Read(path)!.Items.Select(item => item.ActionId).ToArray());

            var cleared = PlanStore.TryUpdate(path, _ => new QueuePlan(), allowFewer: true);
            Assert.True(cleared.Written);
            Assert.Empty(PlanStore.Read(path)!.Items);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void MissingPlanDuringLockIsUnreadable_NotEmptyQueue()
    {
        var root = Directory.CreateTempSubdirectory("melvor-lock");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            using (PlanLock.Enter(path))
            {
                Assert.Null(PlanStore.Read(path));
                var skipped = PlanStore.TryUpdate(Path.Combine(root.FullName, "other.json"), _ => null);
                Assert.False(skipped.Written);
            }

            Assert.NotNull(PlanStore.Read(path));
            Assert.Empty(PlanStore.Read(path)!.Items);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public async Task ConcurrentUpdates_KeepTaskCountMonotonic_AndNeverWriteEmptyPlan()
    {
        var root = Directory.CreateTempSubdirectory("melvor-race");
        try
        {
            var path = Path.Combine(root.FullName, "plans.json");
            PlanStore.Write(path, new QueuePlan
            {
                Started = true,
                Items = { new PlanItem { ActionId = "oak", Stop = new StopSpec { Kind = StopKind.Forever } } },
            });
            var failures = 0;
            var writers = new List<Task>();
            for (var t = 0; t < 4; t++)
            {
                var id = "w" + t;
                writers.Add(Task.Run(() =>
                {
                    for (var i = 0; i < 15; i++)
                    {
                        var updated = PlanStore.TryUpdate(path, disk =>
                        {
                            disk.Items.Add(new PlanItem { ActionId = id + i, Stop = new StopSpec { Kind = StopKind.Forever } });
                            return disk;
                        });
                        if (!updated.Written)
                            Interlocked.Increment(ref failures);
                    }
                }));
            }

            for (var t = 0; t < 2; t++)
            {
                writers.Add(Task.Run(() =>
                {
                    for (var i = 0; i < 15; i++)
                    {
                        var updated = PlanStore.TryUpdate(path, _ => new QueuePlan { Started = false });
                        if (updated.Written)
                            Interlocked.Increment(ref failures);
                    }
                }));
            }

            writers.Add(Task.Run(() =>
            {
                for (var i = 0; i < 40; i++)
                {
                    var read = PlanStore.Read(path);
                    if (read != null && read.Items.Count == 0)
                        Interlocked.Increment(ref failures);
                    Thread.Sleep(1);
                }
            }));
            await Task.WhenAll(writers);
            Assert.Equal(0, failures);
            var final = PlanStore.Read(path)!;
            Assert.Equal(1 + 4 * 15, final.Items.Count);
            Assert.True(final.Started);
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void FrontInsert_KeepsFinishedRows_AndTheInterruptedProgress_ThenClearsPause()
    {
        var catalog = new[] { CatalogNode.Leaf("tree", "砍树"), CatalogNode.Leaf("ore", "挖矿"), CatalogNode.Leaf("fish", "钓鱼") };
        var plan = new QueuePlan
        {
            Started = true,
            Paused = true,
            Index = 1,
            Items =
            {
                new PlanItem { ActionId = "tree", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 10 } },
                new PlanItem { ActionId = "ore", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 100 } },
            },
        };
        var edited = PlanEditor.TryAdd(plan, catalog, "fish", new StopSpec { Kind = StopKind.CraftCount, Count = 4 }, atFront: true, held: new TaskProgress { Done = 40, Target = 100 });
        Assert.True(edited.Ok, edited.Error);
        Assert.Equal(0, edited.Plan!.Index);
        Assert.True(edited.Plan.Started);
        Assert.False(edited.Plan.Paused);
        Assert.Equal(new[] { "fish", "tree", "ore" }, edited.Plan.Items.Select(item => item.ActionId).ToArray());
        Assert.True(edited.Plan.Items[1].Finished);
        Assert.False(edited.Plan.Items[2].Finished);
        Assert.Equal(40, edited.Plan.Items[2].HeldDone);
        Assert.Equal(100, edited.Plan.Items[2].HeldTarget);
        Assert.Equal("已结束", QueueMarks.For(edited.Plan, 1).Status);
        Assert.Equal(QueueTone.Done, QueueMarks.For(edited.Plan, 1).Tone);
        Assert.Equal("当前", QueueMarks.For(edited.Plan, 0).Status);
        Assert.Equal(2, plan.Items.Count);
        Assert.True(plan.Paused);

        var back = PlanEditor.TryAdd(plan, catalog, "fish", new StopSpec { Kind = StopKind.CraftCount, Count = 4 });
        Assert.Equal(1, back.Plan!.Index);
        Assert.True(back.Plan.Paused);
        Assert.False(back.Plan.Items[0].Finished);
        Assert.Null(back.Plan.Items[1].HeldDone);
    }

    [Fact]
    public void FinishedRow_IsSkipped_AndResumeAddsTheHeldCount()
    {
        var resumed = ProgressMath.Resume(new TaskProgress { Done = 0, Target = 100 }, 40, 100, addHeld: true);
        Assert.Equal(40, resumed!.Done);
        Assert.Equal(100, resumed.Target);
        Assert.Equal(40, ProgressMath.Percent(resumed));
        var later = ProgressMath.Resume(new TaskProgress { Done = 5, Target = 100 }, 40, 100, addHeld: true);
        Assert.Equal(45, later!.Done);
        Assert.Equal(new TaskProgress { Done = 7, Target = 10 }.Done, ProgressMath.Resume(new TaskProgress { Done = 7, Target = 10 }, 40, 100, addHeld: false)!.Done);

        var loop = new QueueLoop(true);
        var plan = new QueuePlan
        {
            Started = true,
            Items =
            {
                new PlanItem { ActionId = "fish", Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 4 } },
                new PlanItem { ActionId = "tree", Finished = true, Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 10 } },
                new PlanItem { ActionId = "ore", HeldDone = 40, HeldTarget = 100, Stop = new StopSpec { Kind = StopKind.CraftCount, Count = 100 } },
            },
        };
        Assert.Equal("fish", loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true }, plan).ActionId);
        var done = loop.Tick(new LoopView { SaveLoaded = true, ProcessAlive = true, ActionStopped = true, ConditionMet = true }, plan);
        Assert.Equal(2, plan.Index);
        Assert.True(plan.Items[1].Finished);
        Assert.True(done.Start);
        Assert.Equal("ore", done.ActionId);
        Assert.False(plan.Paused);
        Assert.Equal(40, plan.Items[2].HeldDone);
        var handed = PlanEditor.HandStop(plan.Items[2]);
        Assert.Equal(60, handed.Count);
        Assert.Equal(100, plan.Items[2].Stop.Count);
        Assert.Equal(10, PlanEditor.HandStop(plan.Items[1]).Count);
    }
}

public sealed class OwnStopTests
{
    [Fact]
    public void Ignores_OnlyWithinTheWindow_ThenAGenuineStopCounts()
    {
        Assert.True(OwnStop.Ignores(100, 100));
        Assert.True(OwnStop.Ignores(100, 102));
        Assert.False(OwnStop.Ignores(100, 103));
    }
}
