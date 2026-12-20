using System.Reflection;

namespace ActiveActionQueue;

public sealed class QueueMod
{
    public void OnLoad()
    {
        string? directory;
        try
        {
            directory = Path.GetDirectoryName(typeof(QueueMod).Assembly.Location);
        }
        catch (Exception)
        {
            return;
        }

        if (string.IsNullOrEmpty(directory))
            return;

        var log = new ModLog(Path.Combine(directory, "ActiveActionQueue.log"));
        try
        {
            var dll = GameDll.BesideMods(directory);
            if (dll == null)
            {
                log.Line("没有游戏程序集，失败");
                log.Line("停止驱动");
                return;
            }

            var startMembers = StartMemberScanner.ReadFile(dll);
            var start = StartMemberGate.Decide(startMembers);
            var stop = StopMemberGate.Match(StopMemberScanner.ReadFile(dll));
            log.Line(InspectionLog.Format(start, stop));
            var session = new QueueSession(directory, log, start, stop.Ok && start.MayCall);
            var thread = new System.Threading.Thread(() =>
            {
                System.Threading.Thread.Sleep(8000);
                try
                {
                    if (!session.HookFrame())
                    {
                        log.Line("没有帧回调，停止驱动");
                        session.Halt();
                    }
                }
                catch (Exception ex)
                {
                    log.Line(ex.GetType().Name + " 失败");
                    log.Line("停止驱动");
                    session.Halt();
                }
            })
            {
                IsBackground = true,
            };
            thread.Start();
        }
        catch (Exception ex)
        {
            log.Line(ex.GetType().Name + " 失败");
            log.Line("停止驱动");
        }
    }
}

public static class GameDll
{
    public static string? BesideMods(string modDirectory)
    {
        var mods = Path.GetDirectoryName(modDirectory);
        var game = mods == null ? null : Path.GetDirectoryName(mods);
        if (game == null)
            return null;
        var dll = Path.Combine(game, "data_GamesByMalcs.Melvor2_windows_x86_64", "GamesByMalcs.Melvor2.dll");
        return File.Exists(dll) ? dll : null;
    }
}

public sealed class ModLog
{
    readonly string _path;

    public ModLog(string path) => _path = path;

    public void Line(string text)
    {
        try
        {
            var clean = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\n', '\n');
            var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff ") + clean + Environment.NewLine;
            File.AppendAllText(_path, line);
        }
        catch (Exception)
        {
        }
    }
}

sealed class QueueSession
{
    const int FindIntervalStartup = 600;
    const int FindIntervalAfterLoad = 30;

    readonly string _directory;
    readonly ModLog _log;
    readonly StartMemberDecision _start;
    readonly QueueLoop _loop;
    object? _game;
    int _frame;
    bool _saveWasLoaded;
    bool _loggedOfflineGap;
    bool _met;
    bool _stopped;
    bool _ignoreOwnStop;
    int _ignoreOwnStopFrame;
    bool _bankFullArmed;
    bool _watchCombat;
    string? _enemyStyle;
    string? _enemyId;
    string? _retargetMiss;
    bool _slayerWaited;
    int _slayerNoted = -1;
    string? _seenFood;
    int _seenFoodQty = -1;
    bool _notedThiefFood;
    string? _seenThiefFood;
    int _seenThiefQty = -1;
    string? _heldId;
    DateTime _heldStamp;
    string? _armingId;
    bool _heldHandOk;
    bool _progressArmed;
    bool _progressGameOwns;
    bool _progressFileShown;
    bool _clearedStaleProgress;
    string? _lastFrameBeat;
    string? _lastViewBeat;
    StopKind _progressKind;
    ProgressSample? _progressSample;
    long? _heldDone;
    long? _heldTarget;
    bool _heldAdds;
    bool _ignoreReplaceStop;
    long? _progressDone;
    long? _progressTarget;

    public QueueSession(string directory, ModLog log, StartMemberDecision start, bool driving)
    {
        _directory = directory;
        _log = log;
        _start = start;
        _loop = new QueueLoop(driving);
    }

    public void Halt() => _loop.Halt();

    public bool HookFrame()
    {
        var godot = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "GodotSharp");
        var engine = godot?.GetType("Godot.Engine");
        var loop = engine?.GetMethod("GetMainLoop", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
        var frame = loop?.GetType().GetEvent("ProcessFrame");
        _log.Line("HookFrame loop=" + (loop?.GetType().FullName ?? "null") + " frame=" + (frame?.EventHandlerType?.FullName ?? "null"));
        if (loop == null || frame?.EventHandlerType == null)
            return false;
        var handler = Delegate.CreateDelegate(frame.EventHandlerType, this, nameof(OnFrame));
        frame.AddEventHandler(loop, handler);
        return true;
    }

    public void OnFrame()
    {
        try
        {
            Step();
        }
        catch (Exception ex) when (IsTransientIo(ex))
        {
            if (_frame % 60 == 0)
                _log.Line(ex.GetType().Name + " 读计划失败，下帧再试");
        }
        catch (Exception ex)
        {
            _log.Line(ex.GetType().Name + " 失败");
            _log.Line("inner=" + (ex.InnerException?.GetType().FullName ?? "null") + " msg=" + (ex.InnerException?.Message ?? ""));
            _log.Line("stack=" + (ex.InnerException?.StackTrace ?? ex.StackTrace));
            Halt();
        }
    }

    void Step()
    {
        _frame++;
        if ((_frame % 60) == 0)
        {
            var beat = "帧 game=" + (_game != null) + " save=" + (_game != null && LiveWorld.IsSaveLoaded(_game));
            if (beat != _lastFrameBeat)
            {
                _lastFrameBeat = beat;
                _log.Line("帧 " + _frame + " game=" + (_game != null) + " save=" + (_game != null && LiveWorld.IsSaveLoaded(_game)));
            }
        }
        if (_game == null)
        {
            if (ShouldFindGame(_frame, _saveWasLoaded))
                _game = LiveWorld.FindGame();
        }
        else if (_saveWasLoaded && !LiveWorld.IsSaveLoaded(_game))
        {
            _game = LiveWorld.FindGame();
        }

        var game = _game;
        var saveLoaded = LiveWorld.IsSaveLoaded(game);
        if (!saveLoaded)
        {
            if (_saveWasLoaded)
                _loop.ResetCatalog();
            _saveWasLoaded = false;
            _clearedStaleProgress = false;
            _met = false;
            _stopped = false;
            DisarmProgress(true);
            var idle = _loop.Tick(new LoopView { SaveLoaded = false, ProcessAlive = true }, new QueuePlan());
            if (idle.Start)
                _log.Line("调度在存档未加载时要开始，停止驱动");
            return;
        }

        var offline = LiveWorld.IsOffline(game, out var sawOfflineFlag);
        if (!sawOfflineFlag && !_loggedOfflineGap)
        {
            _loggedOfflineGap = true;
            _log.Line("没有离线结算标志");
        }

        if (_bankFullArmed && LiveWorld.QueueStopRaised(game))
            _met = true;

        var planPath = Path.Combine(_directory, "plans.json");
        var stamp = File.Exists(planPath) ? File.GetLastWriteTimeUtc(planPath) : DateTime.MinValue;
        var plan = PlanToTick(PlanStore.Read(planPath));
        if (plan == null)
            return;
        var now = SlayerFiles.ReadNow(Path.Combine(_directory, "slayer-now.json"));
        if (SlayerWait.CanRelease(plan, now))
        {
            var updated = PlanStore.TryUpdate(planPath, disk => SlayerWait.CanRelease(disk, now) ? SlayerWait.Release(disk) : null);
            if (updated.Written && updated.Plan != null)
            {
                plan = updated.Plan;
                _loop.CancelArm();
                _stopped = false;
                _met = false;
                _ignoreOwnStop = false;
            }
        }
        if (_armingId != null && game != null && LiveWorld.CurrentRunning(game, _armingId))
        {
            _armingId = null;
            _stopped = false;
        }
        if (_heldId != null && game != null && CurrentId(plan) == _heldId && LiveWorld.CurrentRunning(game, _heldId))
        {
            _log.Line("动作已经在跑，当作开始成功 " + _heldId);
            NoteRunning(game, plan, _heldHandOk);
        }
        else if (_heldId != null && stamp != _heldStamp)
        {
            _loop.CancelArm();
            _heldId = null;
            _met = false;
            _log.Line("计划文件更新，再试");
        }
        if (!_watchCombat || CombatItem(plan) == null)
            _watchCombat = _watchCombat && CombatItem(plan) != null;
        _slayerWaited = false;
        if (_watchCombat && !offline && game != null && CombatItem(plan) is PlanItem fighting)
        {
            CombatLive.Refill(game);
            WatchCombat(game, planPath, plan, fighting);
        }
        if (_stopped && _watchCombat && game != null && LiveWorld.CurrentRunning(game, CurrentId(plan)))
            _stopped = false;

        if (!offline && game != null && plan.Started && !plan.Paused && plan.Index >= 0 && plan.Index < plan.Items.Count && ThievingFood.Owns(plan.Items[plan.Index]))
        {
            var bar = CombatLive.FoodBar(game, "ThievingEntity");
            if (bar == null)
            {
                if (!_notedThiefFood)
                {
                    _notedThiefFood = true;
                    _log.Line("扒窃食物栏没找到");
                }
            }
            else
            {
                CombatLive.Refill(game, bar);
                var stealing = plan.Items[plan.Index];
                var stock = CombatLive.Read(game, bar);
                var ownedNow = 0;
                foreach (var food in stock.Foods)
                {
                    if (food.Id == stock.FoodId)
                        ownedNow = food.Quantity;
                }
                if (stock.FoodId != _seenThiefFood || ownedNow != _seenThiefQty)
                {
                    _seenThiefFood = stock.FoodId;
                    _seenThiefQty = ownedNow;
                    _log.Line("扒窃当前食物 " + (stock.FoodId ?? "无") + " x" + ownedNow);
                }
                var running = LiveWorld.CurrentRunning(game, stealing.ActionId);
                var move = ThievingFood.Next(stealing, stock.Foods, stock.FoodId, running);
                if (move.Done && !_met)
                {
                    stealing.Shortage = false;
                    _met = true;
                    if (running)
                        LiveWorld.ForceStopCurrent(game);
                    if (!running || !LiveWorld.CurrentRunning(game, stealing.ActionId))
                        _stopped = true;
                    _log.Line("扒窃食物吃完 " + stealing.ActionId);
                }
                else if (move.FoodId != null && FoodRefill.EatenUp(stock.Foods, stock.FoodId))
                    ChooseFood(game, move.FoodId, bar);
            }
        }

        var materialsShort = false;
        if (_stopped && !_met && game != null && plan.Index >= 0 && plan.Index < plan.Items.Count && MaterialSkip.Counts(plan.Items[plan.Index]))
            materialsShort = LiveStop.RecipeBlocked(game, plan.Items[plan.Index].ActionId);
        var view = new LoopView
        {
            SaveLoaded = true,
            Offline = offline,
            ProcessAlive = true,
            CurrentRunning = LiveWorld.CurrentRunning(game, CurrentId(plan)),
            ConditionMet = _met,
            ActionStopped = _stopped,
            MaterialsShort = materialsShort,
        };
        if (_frame % 300 == 0)
        {
            var summary = "V running=" + view.CurrentRunning + " met=" + view.ConditionMet + " stopped=" + view.ActionStopped + " idx=" + plan.Index;
            var actions = game?.GetType().GetProperty("ActionManager")?.GetValue(game)?.GetType().GetProperty("ActiveActions")?.GetValue(game?.GetType().GetProperty("ActionManager")?.GetValue(game)) as System.Collections.IEnumerable;
            if (actions != null)
            {
                foreach (var a in actions)
                {
                    if (a == null)
                        continue;
                    var desc = a.GetType().GetProperty("CurrentDescription")?.GetValue(a);
                    var did = desc?.GetType().GetProperty("Id")?.GetValue(desc) as string ?? "?";
                    var started = a.GetType().GetProperty("IsStarted")?.GetValue(a);
                    summary += " | " + a.GetType().Name + " " + did + " started=" + started;
                }
            }

            if (summary != _lastViewBeat)
            {
                _lastViewBeat = summary;
                _log.Line(summary);
            }
        }
        var beforeIndex = plan.Index;
        var beforePaused = plan.Paused;
        var beforeReason = plan.PauseReason;
        var outcome = _loop.Tick(view, plan);
        if (plan.Index != beforeIndex)
        {
            _watchCombat = false;
            _enemyStyle = null;
            _enemyId = null;
        }
        _saveWasLoaded = true;
        if (view.ActionStopped)
        {
            _met = false;
            _stopped = false;
            _bankFullArmed = false;
            DisarmProgress(true);
        }

        if (outcome.WriteCatalog && game != null)
        {
            var skills = LiveWorld.ListSkills(game);
            CatalogStore.Write(Path.Combine(_directory, "catalog.json"), skills);
            FarmWatch.WriteCatalog(game, Path.Combine(_directory, "farm-catalog.json"));
            WriteCombatCatalog(game);
            WriteSlayer(game);
        }

        if (game != null && _frame % 300 == 0)
        {
            FarmWatch.Tend(game, FarmFiles.ReadChoices(Path.Combine(_directory, "farm-choices.json")), _log.Line);
            WriteCombatCatalog(game);
            WriteSlayer(game);
        }

        if (FarmWatch.IsPlot(CurrentId(plan), Path.Combine(_directory, "farm-catalog.json")) && outcome.Start)
        {
            outcome.Start = false;
            plan.Paused = true;
            _log.Line("农务已改到田地页，队列暂停");
        }

        if (!_clearedStaleProgress)
        {
            _clearedStaleProgress = true;
            ProgressStore.Clear(ProgressPath());
        }

        if (_ignoreReplaceStop && LiveWorld.CurrentRunning(game, CurrentId(plan)))
            _ignoreReplaceStop = false;
        if (outcome.Replace && outcome.StopCurrent)
            _ignoreReplaceStop = true;
        if (outcome.StopCurrent)
        {
            CurrentStop.Apply(
                outcome,
                IgnoreOwnStop,
                () =>
                {
                    LiveStop.ClearLevelWatch();
                    DisarmProgress(true);
                },
                () => LiveWorld.ForceStopCurrent(game));
        }
        else if (outcome.Replace)
        {
            IgnoreOwnStop();
            LiveStop.ClearLevelWatch();
            DisarmProgress(true);
        }

        var progressStop = ConsumeProgressStop(game);
        var quantityStop = game != null && LiveStop.QuantityReached(game);
        if (progressStop || LiveStop.LevelReached(game) || quantityStop)
        {
            if (quantityStop)
                _log.Line("银行数量到了，停止当前动作");
            if (progressStop)
            {
                _log.Line("进度到了，停止当前动作 " + (_progressSample?.Counter?.Detail ?? ""));
                if (game != null && plan.Index >= 0 && plan.Index < plan.Items.Count)
                    LiveStop.LogProducts(game, plan.Items[plan.Index].ActionId, "停止后", _log);
            }
            _met = true;
            LiveWorld.ForceStopCurrent(game);
            MarkStopped();
            LiveStop.ClearLevelWatch();
        }

        MaterialSkip.NoteStop(plan, beforeIndex, outcome);
        if (outcome.Start && outcome.ActionId != null && outcome.Stop != null && game != null)
        {
            MaterialSkip.Walk(plan, _loop, _ => TryCraft(game, planPath, plan));
            if (CombatItem(plan) is PlanItem combatItem)
                BeginCombat(game, planPath, plan, combatItem);
        }

        if (outcome.Paused && !_slayerWaited)
            plan.PauseReason = "";
        if (plan.Index != beforeIndex || plan.Paused != beforePaused || plan.PauseReason != beforeReason || ShortageChanged(plan, planPath))
        {
            var updated = PlanStore.TryUpdate(planPath, disk => PlanStatus.CopyRun(plan, disk));
            if (updated.Unreadable)
                _log.Line("计划文件读不了，没有覆盖");
        }
    }

    StartAnswer TryCraft(object game, string planPath, QueuePlan plan)
    {
        if (plan.Index < 0 || plan.Index >= plan.Items.Count)
            return StartAnswer.Refused;
        var item = plan.Items[plan.Index];
        var staleStatus = Path.Combine(_directory, "status.txt");
        if (File.Exists(staleStatus))
            File.Delete(staleStatus);
        _armingId = item.ActionId;
        object? thiefFood = null;
        if (ThievingFood.Owns(item))
        {
            thiefFood = CombatLive.FoodBar(game, "ThievingEntity");
            var stock = CombatLive.Read(game, thiefFood);
            var opening = ThievingFood.Next(item, stock.Foods, stock.FoodId, false);
            if (opening.Done)
            {
                item.Shortage = false;
                _armingId = null;
                _met = true;
                _stopped = true;
                _loop.CancelArm();
                _log.Line("扒窃一开始就没有食物 " + item.ActionId);
                return StartAnswer.Started;
            }

            if (opening.FoodId != null && thiefFood != null)
            {
                ChooseFood(game, opening.FoodId, thiefFood);
                _log.Line("扒窃食物 " + opening.FoodId);
            }
            else if (opening.FoodId != null)
                _log.Line("扒窃食物栏没找到");
        }

        var handStop = PlanEditor.HandStop(item);
        var handOk = LiveStop.TryHand(game, item.ActionId, handStop, MarkMet, _log);
        if (!handOk)
            _log.Line("设停止条件失败，仍切换动作");
        var carriedOver = item.Stop.Kind == StopKind.CraftCount;
        if (item.Stop.Kind == StopKind.Quantity && !handOk)
        {
            _armingId = null;
            _met = false;
            _log.Line("银行数量读不到，没有开始 " + item.ActionId);
            return StartAnswer.Refused;
        }

        if (!carriedOver && item.Stop.Kind != StopKind.Quantity && (LiveWorld.IsConditionAlreadyMet(game) || LiveStop.LevelReached(game)))
        {
            _armingId = null;
            LiveWorld.ForceStopCurrent(game);
            MarkMet(true);
            MarkStopped();
            LiveStop.ClearLevelWatch();
            return StartAnswer.Started;
        }

        if (!LiveStop.TryStart(game, _start, item.ActionId, _log))
        {
            if (LiveWorld.CurrentRunning(game, item.ActionId))
            {
                _log.Line("TryStart 返回 false，但动作已经在跑");
                NoteRunning(game, plan, handOk);
                return StartAnswer.Started;
            }

            if (LiveStop.LastStartRecipeUnavailable && MaterialSkip.Counts(item))
            {
                _armingId = null;
                return StartAnswer.Missing;
            }
            _armingId = null;
            _met = false;
            _heldId = item.ActionId;
            _heldHandOk = handOk;
            _heldStamp = File.Exists(planPath) ? File.GetLastWriteTimeUtc(planPath) : DateTime.MinValue;
            var why = LiveStop.LastStartMissingMaterials
                ? "材料不够，游戏拒绝开始这项，没有切换。"
                : LiveStop.LastStartRecipeUnavailable
                    ? "配方条件不满足，游戏拒绝开始这项，没有切换。"
                    : "游戏拒绝开始这项，没有切换。";
            File.WriteAllText(Path.Combine(_directory, "status.txt"), why);
            _log.Line("TryStart 返回 false，点开始会再试 " + item.ActionId);
            return StartAnswer.Refused;
        }

        var statusPath = Path.Combine(_directory, "status.txt");
        if (File.Exists(statusPath))
            File.Delete(statusPath);
        LiveStop.WatchStopped(game, item.ActionId, MarkStopped, _log);
        _bankFullArmed = item.Stop.Kind == StopKind.BankFull;
        var owned = handOk;
        if (item.Stop.Kind is StopKind.CraftCount or StopKind.Exhaust)
            owned = LiveStop.TryHand(game, item.ActionId, handStop, MarkMet, _log);
        if (!ThievingFood.Owns(item))
            ArmProgress(game, item, owned && !LiveStop.LevelWatching);
        return StartAnswer.Started;
    }

    static bool ShortageChanged(QueuePlan plan, string planPath)
    {
        var disk = PlanStore.Read(planPath);
        if (disk == null || disk.Items.Count != plan.Items.Count)
            return true;
        for (var i = 0; i < plan.Items.Count; i++)
        {
            if (disk.Items[i].RunKey == plan.Items[i].RunKey && disk.Items[i].Shortage != plan.Items[i].Shortage)
                return true;
        }

        return false;
    }

    internal static bool ShouldFindGame(int frame, bool saveWasLoaded)
        => frame % (saveWasLoaded ? FindIntervalAfterLoad : FindIntervalStartup) == 0;

    internal static bool IsTransientIo(Exception ex)
        => ex is IOException or UnauthorizedAccessException;

    internal static QueuePlan? PlanToTick(QueuePlan? read)
        => read;

    void WriteCombatCatalog(object game)
    {
        var combat = CombatFiles.ReadGame(game);
        if (combat != null)
            CombatFiles.WriteIfChanged(Path.Combine(_directory, "combat-catalog.json"), combat);
    }

    static PlanItem? CombatItem(QueuePlan plan)
    {
        if (plan.Index < 0 || plan.Index >= plan.Items.Count)
            return null;
        var item = plan.Items[plan.Index];
        if (string.IsNullOrEmpty(item.AreaId) && string.IsNullOrEmpty(item.MasterId))
            return null;
        return item;
    }

    void WriteSlayer(object game)
    {
        var read = SlayerLive.Read(game);
        if (read == null)
        {
            if (_slayerNoted != 0)
            {
                _slayerNoted = 0;
                _log.Line("屠杀名单没读到");
            }

            return;
        }

        var count = read.Value.Masters.Masters.Count;
        if (count != _slayerNoted)
        {
            _slayerNoted = count;
            _log.Line("屠杀名单 " + count);
        }

        SlayerFiles.WriteIfChanged(Path.Combine(_directory, "slayer-masters.json"), read.Value.Masters);
        SlayerFiles.WriteNowIfChanged(Path.Combine(_directory, "slayer-now.json"), read.Value.Now);
    }

    void WatchCombat(object game, string planPath, QueuePlan plan, PlanItem item)
    {
        var stock = CombatLive.Read(game);
        var owned = stock.Foods.FirstOrDefault(food => food.Id == stock.FoodId)?.Quantity ?? 0;
        if (stock.FoodId != _seenFood || owned != _seenFoodQty)
        {
            _seenFood = stock.FoodId;
            _seenFoodQty = owned;
            _log.Line("战斗食物 " + (stock.FoodId ?? "无") + " x" + owned);
        }

        if (!string.IsNullOrEmpty(item.MasterId))
        {
            WatchSlayer(game, plan, item);
            return;
        }

        var live = CombatLive.EnemyStyle(game) ?? _enemyStyle;
        var order = PlanCombat(game, item, live, false);
        if (order.Done)
        {
            if (!_met)
                _log.Line("战斗耗尽");
            FinishCombat(game, plan);
            return;
        }

        if (order.Pause)
        {
            plan.Paused = true;
            var reason = order.Reason ?? "战斗不能继续";
            File.WriteAllText(Path.Combine(_directory, "status.txt"), reason);
            _log.Line(reason);
            return;
        }

        if (!string.IsNullOrEmpty(order.LoadoutId) && CombatLive.CurrentLoadoutId(game) != order.LoadoutId)
        {
            IgnoreOwnStop();
            CombatLive.SwapLoadout(game, order.LoadoutId);
            _enemyStyle = live;
            var restarted = CombatLive.SelectEnemy(game, item.AreaId!, item.ActionId) && CombatLive.Start(game);
            if (!CombatOrderPlanner.InterruptedSwap(restarted).Start)
            {
                _armingId = null;
                _heldId = item.RunKey;
                _heldHandOk = true;
                _heldStamp = File.Exists(planPath) ? File.GetLastWriteTimeUtc(planPath) : DateTime.MinValue;
                _log.Line("换页后没有重新开始 " + item.ActionId);
                return;
            }

            _ignoreOwnStop = false;
            _stopped = false;
            _log.Line("换成装备栏 " + order.LoadoutId);
            return;
        }

        if (!string.IsNullOrEmpty(order.LoadoutId))
            _enemyStyle = live;
        if (order.FoodId != null)
        {
            ChooseFood(game, order.FoodId);
            _log.Line("换成食物 " + order.FoodId);
        }
    }

    void ChooseFood(object game, string foodId, object? foodBar = null)
    {
        var stock = CombatLive.Read(game, foodBar);
        CombatLive.SelectFood(game, foodId, foodBar);
        if (FoodRefill.EatenUp(stock.Foods, stock.FoodId))
        {
            CombatLive.Refill(game, foodBar);
            _log.Line("吃光后补血 " + foodId + " 现在 " + (CombatLive.SelectedFoodId(game, foodBar) ?? "无"));
        }
    }

    void WatchSlayer(object game, QueuePlan plan, PlanItem item)
    {
        var picture = Picture(game, item.MasterId);
        var foods = CombatLive.Read(game);
        var order = SlayerPlanner.Follow(_enemyId, picture.EnemyId, _enemyStyle, picture.Style, picture.Known, picture.Board, picture.Stocks, foods.Foods, foods.FoodId);
        if (order.Pause && order.Reason == SlayerWait.Reason)
        {
            _slayerWaited = true;
            IgnoreOwnStop();
            _stopped = false;
            plan.Paused = true;
            plan.PauseReason = SlayerWait.Reason;
            _enemyId = null;
            _log.Line("屠杀没有目标，暂停");
            return;
        }

        if (order.Done)
        {
            _met = true;
            FinishCombat(game, plan);
            return;
        }

        if (order.Pause)
        {
            plan.Paused = true;
            plan.PauseReason = "";
            File.WriteAllText(Path.Combine(_directory, "status.txt"), order.Reason ?? "战斗不能继续");
            return;
        }

        if (!string.IsNullOrEmpty(order.LoadoutId) && CombatLive.CurrentLoadoutId(game) != order.LoadoutId)
        {
            IgnoreOwnStop();
            CombatLive.SwapLoadout(game, order.LoadoutId);
            _enemyStyle = picture.Style;
            _enemyId = picture.EnemyId;
            var restarted = picture.AreaId != null && picture.EnemyId != null && CombatLive.SelectEnemy(game, picture.AreaId, picture.EnemyId) && CombatLive.Start(game);
            if (!CombatOrderPlanner.InterruptedSwap(restarted).Start)
            {
                _log.Line("换页后没有重新开始 " + item.MasterId);
                return;
            }

            _ignoreOwnStop = false;
            _stopped = false;
            return;
        }

        if (SlayerPlanner.SwitchTarget(_enemyId, picture.EnemyId))
        {
            IgnoreOwnStop();
            var enemyId = picture.EnemyId!;
            if (picture.AreaId == null || !CombatLive.SelectEnemy(game, picture.AreaId, enemyId) || !CombatLive.Start(game))
            {
                var note = "屠杀目标没有重新开始 " + enemyId;
                if (_retargetMiss != note)
                {
                    _retargetMiss = note;
                    _log.Line(note);
                }

                return;
            }

            _ignoreOwnStop = false;
            _stopped = false;
            _retargetMiss = null;
            _enemyStyle = picture.Style;
            _enemyId = enemyId;
            return;
        }

        _enemyStyle = picture.Style;
        _enemyId = picture.EnemyId;
        if (order.FoodId != null)
            ChooseFood(game, order.FoodId);
    }

    void BeginSlayer(object game, string planPath, QueuePlan plan, PlanItem item)
    {
        var picture = Picture(game, item.MasterId);
        var foods = CombatLive.Read(game);
        var order = SlayerPlanner.Begin(picture.EnemyId, picture.Style, picture.AreaId, picture.Encounter, picture.Board, picture.Stocks, foods.Foods);
        if (order.Pause)
        {
            _armingId = null;
            _loop.CancelArm();
            plan.Paused = true;
            plan.PauseReason = order.Reason == SlayerWait.Reason ? SlayerWait.Reason : "";
            if (order.Reason == SlayerWait.Reason)
                _slayerWaited = true;
            File.WriteAllText(Path.Combine(_directory, "status.txt"), order.Reason ?? "战斗不能开始");
            _log.Line(order.Reason ?? "战斗不能开始");
            return;
        }

        if (order.Done)
        {
            _armingId = null;
            _met = true;
            _stopped = true;
            _loop.CancelArm();
            _log.Line("屠杀一开始就耗尽 " + item.MasterId);
            return;
        }

        if (!string.IsNullOrEmpty(order.LoadoutId))
            CombatLive.SwapLoadout(game, order.LoadoutId);
        if (order.FoodId != null)
            ChooseFood(game, order.FoodId);
        _armingId = picture.EnemyId;
        if (picture.AreaId == null || picture.EnemyId == null || !CombatLive.SelectEnemy(game, picture.AreaId, picture.EnemyId) || !CombatLive.Start(game))
        {
            _armingId = null;
            _heldId = item.RunKey;
            _heldHandOk = true;
            _heldStamp = File.Exists(planPath) ? File.GetLastWriteTimeUtc(planPath) : DateTime.MinValue;
            _log.Line("屠杀没有开始，点开始会再试 " + item.MasterId);
            return;
        }

        _ignoreOwnStop = false;
        _stopped = false;
        LiveStop.WatchStopped(game, item.RunKey, MarkStopped, _log);
        _watchCombat = true;
        _enemyStyle = picture.Style;
        _enemyId = picture.EnemyId;
        _log.Line("开始屠杀 " + order.LoadoutId + " " + item.MasterId + " " + picture.EnemyId);
    }

    SlayerView Picture(object game, string? masterId)
    {
        var masters = SlayerFiles.Read(Path.Combine(_directory, "slayer-masters.json"));
        var now = SlayerFiles.ReadNow(Path.Combine(_directory, "slayer-now.json"));
        var catalog = CombatFiles.Read(Path.Combine(_directory, "combat-catalog.json"));
        var board = CombatFiles.ReadStyles(Path.Combine(_directory, "combat-styles.json"));
        var master = masters?.Masters.FirstOrDefault(item => item.Id == masterId);
        var row = now?.Masters.FirstOrDefault(item => item.Id == masterId);
        var areas = master?.Areas ?? new List<string>();
        var encounter = SlayerEncounter.Styles(catalog, areas);
        var known = encounter.Where(style => !string.IsNullOrEmpty(style)).Select(style => style!).ToList();
        var stocks = new Dictionary<CombatSlot, CombatStock>();
        foreach (var slot in CombatStyle.Order)
        {
            var id = board[slot].LoadoutId;
            if (!string.IsNullOrEmpty(id))
                stocks[slot] = CombatLive.ReadLoadout(game, id);
        }

        string? style = null;
        if (!string.IsNullOrEmpty(row?.EnemyId) && catalog != null)
        {
            foreach (var area in catalog.Areas)
            {
                var monster = area.Monsters.FirstOrDefault(item => item.Id == row.EnemyId);
                if (monster != null)
                    style = monster.Style;
            }
        }

        return new SlayerView(row?.EnemyId, style, SlayerEncounter.AreaOf(catalog, areas, row?.EnemyId ?? ""), encounter, known, board, stocks);
    }

    readonly record struct SlayerView(
        string? EnemyId,
        string? Style,
        string? AreaId,
        IReadOnlyList<string?> Encounter,
        IReadOnlyList<string> Known,
        StyleBoard Board,
        Dictionary<CombatSlot, CombatStock> Stocks);

    CombatOrder PlanCombat(object game, PlanItem item, string? enemyStyle, bool begin)
    {
        var catalog = CombatFiles.Read(Path.Combine(_directory, "combat-catalog.json"));
        var board = CombatFiles.ReadStyles(Path.Combine(_directory, "combat-styles.json"));
        var encounter = CombatEncounter.Styles(catalog, item.AreaId, item.ActionId);
        var stocks = new Dictionary<CombatSlot, CombatStock>();
        foreach (var slot in CombatStyle.Order)
        {
            var id = board[slot].LoadoutId;
            if (!string.IsNullOrEmpty(id))
                stocks[slot] = CombatLive.ReadLoadout(game, id);
        }

        var foods = CombatLive.Read(game);
        if (begin)
            return CombatOrderPlanner.Begin(item.LoadoutId, CombatEncounter.Opening(catalog, item.AreaId, item.ActionId), encounter, board, stocks, foods.Foods);
        var known = encounter.Where(style => !string.IsNullOrEmpty(style)).Select(style => style!).ToList();
        return CombatOrderPlanner.Next(_enemyStyle, enemyStyle, known, board, stocks, foods.Foods, foods.FoodId);
    }

    void BeginCombat(object game, string planPath, QueuePlan plan, PlanItem item)
    {
        try
        {
            BeginCombatNow(game, planPath, plan, item);
        }
        catch (Exception ex)
        {
            _armingId = null;
            _heldId = item.RunKey;
            _heldHandOk = true;
            _heldStamp = File.Exists(planPath) ? File.GetLastWriteTimeUtc(planPath) : DateTime.MinValue;
            _loop.CancelArm();
            _log.Line("战斗没有开始 " + (ex.InnerException?.Message ?? ex.Message));
        }
    }

    void BeginCombatNow(object game, string planPath, QueuePlan plan, PlanItem item)
    {
        _armingId = item.RunKey;
        if (!string.IsNullOrEmpty(item.MasterId))
        {
            BeginSlayer(game, planPath, plan, item);
            return;
        }

        var order = PlanCombat(game, item, null, true);
        if (order.Pause)
        {
            _armingId = null;
            _loop.CancelArm();
            plan.Paused = true;
            var reason = order.Reason ?? "战斗不能开始";
            File.WriteAllText(Path.Combine(_directory, "status.txt"), reason);
            _log.Line(reason);
            return;
        }

        if (order.Done)
        {
            _armingId = null;
            _met = true;
            _stopped = true;
            _loop.CancelArm();
            _log.Line("战斗一开始就耗尽 " + item.ActionId);
            return;
        }

        if (!string.IsNullOrEmpty(order.LoadoutId))
            CombatLive.SwapLoadout(game, order.LoadoutId);
        var stock = CombatLive.Read(game);
        _log.Line("战斗读取 武器 " + stock.Gear + " 法术 " + stock.SpellReady + " 符文 " + string.Join(",", stock.Runes.Select(rune => rune.Have + "/" + rune.Need)) + " 食物 " + stock.Foods.Count);
        if (order.FoodId != null)
            ChooseFood(game, order.FoodId);
        if (string.IsNullOrEmpty(item.AreaId) || !CombatLive.SelectEnemy(game, item.AreaId, item.ActionId) || !CombatLive.Start(game))
        {
            _armingId = null;
            _heldId = item.RunKey;
            _heldHandOk = true;
            _heldStamp = File.Exists(planPath) ? File.GetLastWriteTimeUtc(planPath) : DateTime.MinValue;
            _log.Line("战斗没有开始，点开始会再试 " + item.ActionId);
            return;
        }

        LiveStop.WatchStopped(game, item.ActionId, MarkStopped, _log);
        _watchCombat = true;
        _enemyStyle = CombatEncounter.Opening(CombatFiles.Read(Path.Combine(_directory, "combat-catalog.json")), item.AreaId, item.ActionId);
        _seenFood = null;
        _seenFoodQty = -1;
        _log.Line("开始战斗 " + order.LoadoutId + " " + item.AreaId + " " + item.ActionId + " 食物 " + order.FoodId);
    }

    void MarkMet(bool met)
    {
        if (met)
            _met = true;
    }

    void IgnoreOwnStop()
    {
        _ignoreOwnStop = true;
        _ignoreOwnStopFrame = _frame;
    }

    void FinishCombat(object game, QueuePlan plan)
    {
        _met = true;
        if (_stopped)
            return;
        LiveWorld.ForceStopCurrent(game);
        if (!LiveWorld.CurrentRunning(game, CurrentId(plan)))
        {
            _ignoreOwnStop = false;
            _stopped = true;
        }
    }

    void MarkStopped()
    {
        if (_armingId != null)
            return;
        if (_ignoreReplaceStop)
            return;
        if (_ignoreOwnStop)
        {
            _ignoreOwnStop = false;
            if (OwnStop.Ignores(_ignoreOwnStopFrame, _frame))
                return;
        }

        _stopped = true;
    }

    static string CurrentId(QueuePlan plan)
        => plan.Index >= 0 && plan.Index < plan.Items.Count ? plan.Items[plan.Index].ActionId : "";

    void NoteRunning(object game, QueuePlan plan, bool handOk)
    {
        var statusPath = Path.Combine(_directory, "status.txt");
        if (File.Exists(statusPath))
            File.Delete(statusPath);
        var actionId = CurrentId(plan);
        if (actionId.Length > 0 && plan.Index >= 0 && plan.Index < plan.Items.Count)
        {
            LiveStop.WatchStopped(game, actionId, MarkStopped, _log);
            if (!_progressArmed)
                ArmProgress(game, plan.Items[plan.Index], handOk);
        }

        _heldId = null;
    }

    string ProgressPath() => Path.Combine(_directory, "progress.json");

    void ArmProgress(object game, PlanItem item, bool handOk)
    {
        var stop = item.Stop;
        _progressArmed = true;
        _progressGameOwns = handOk && !LiveStop.LevelWatching;
        _progressKind = stop.Kind;
        _heldDone = item.HeldDone;
        _heldTarget = item.HeldTarget;
        _heldAdds = stop.Kind is StopKind.CraftCount or StopKind.Exhaust;
        _progressSample = LiveProgress.Capture(game, item.ActionId, stop);
        _log.Line("进度 " + stop.Kind + " owns=" + _progressGameOwns + " base=" + (_progressSample.CountBaseline?.ToString() ?? _progressSample.StockBaseline?.ToString() ?? "-") + " 已做=" + (_heldDone?.ToString() ?? "-") + "/" + (_heldTarget?.ToString() ?? "-") + " event=" + (_progressSample.Counter == null ? "none" : "on") + " " + (_progressSample.Counter?.Detail ?? ""));
        if (stop.Kind == StopKind.CraftCount)
            LiveStop.LogProducts(game, item.ActionId, "开始前", _log);
        PublishProgress(ShownProgress(CurrentProgress(game)));
    }

    TaskProgress? CurrentProgress(object? game)
    {
        if (_progressKind == StopKind.Quantity)
            return LiveStop.QuantityProgress(game);
        return _progressSample == null ? null : LiveProgress.Measure(_progressKind, _progressSample);
    }

    TaskProgress? ShownProgress(TaskProgress? live)
        => ProgressMath.Resume(live, _heldDone, _heldTarget, _heldAdds);

    bool ConsumeProgressStop(object? game)
    {
        if (!_progressArmed || game == null)
            return false;
        if (_progressKind != StopKind.Quantity && _progressSample == null)
            return false;
        var progress = ShownProgress(CurrentProgress(game));
        PublishProgress(progress);
        if (!ProgressMath.ShouldForceStop(_progressGameOwns, progress))
            return false;
        DisarmProgress(false);
        return true;
    }

    void DisarmProgress(bool clearFile)
    {
        _progressArmed = false;
        _progressSample = null;
        _heldDone = null;
        _heldTarget = null;
        _heldAdds = false;
        if (clearFile)
            PublishProgress(null);
    }

    void PublishProgress(TaskProgress? progress)
    {
        var path = ProgressPath();
        if (progress == null)
        {
            if (_progressFileShown)
                ProgressStore.Clear(path);
            _progressFileShown = false;
            _progressDone = null;
            _progressTarget = null;
            return;
        }

        if (_progressFileShown && _progressDone == progress.Done && _progressTarget == progress.Target)
            return;
        ProgressStore.Write(path, progress);
        _progressFileShown = true;
        _progressDone = progress.Done;
        _progressTarget = progress.Target;
    }
}

static class LiveWorld
{
    public static object? FindGame()
    {
        var godot = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "GodotSharp");
        var engine = godot?.GetType("Godot.Engine");
        var loop = engine?.GetMethod("GetMainLoop", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, null);
        return FindGameFrom(loop);
    }

    internal static object? FindGameFrom(object? loop)
    {
        var root = loop?.GetType().GetProperty("Root")?.GetValue(loop);
        if (root == null)
            return null;
        var found = Walk(root, 0);
        if (found != null)
            return found;
        var scene = loop?.GetType().GetProperty("CurrentScene")?.GetValue(loop);
        return scene == null ? null : Walk(scene, 0);
    }

    static object? Walk(object node, int depth)
    {
        if (depth > 30)
            return null;
        if (LooksLikeGame(node))
            return node;
        foreach (var property in node.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic))
        {
            if (property.GetIndexParameters().Length > 0 || property.Name is not ("Game" or "CurrentGame" or "GameDriver"))
                continue;
            try
            {
                var value = property.GetValue(node);
                if (LooksLikeGame(value))
                    return value;
                var nested = Walk(value, depth + 1);
                if (nested != null)
                    return nested;
            }
            catch (Exception)
            {
            }
        }

        var children = node.GetType().GetMethod("GetChildren", Type.EmptyTypes)?.Invoke(node, null) as System.Collections.IEnumerable;
        if (children == null)
            return null;
        foreach (var child in children)
        {
            if (child == null)
                continue;
            var found = Walk(child, depth + 1);
            if (found != null)
                return found;
        }

        return null;
    }

    static bool LooksLikeGame(object? value)
        => value != null
           && value.GetType().GetProperty("IsSaveLoaded") != null
           && value.GetType().GetProperty("ActionManager") != null;

    public static bool IsSaveLoaded(object? game)
        => game != null && game.GetType().GetProperty("IsSaveLoaded")?.GetValue(game) is true;

    public static bool IsOffline(object? game, out bool sawFlag)
    {
        sawFlag = false;
        var flags = game?.GetType().GetProperty("Flags")?.GetValue(game);
        var property = flags?.GetType().GetProperty("IsOffline");
        if (property == null)
            return false;
        sawFlag = true;
        return property.GetValue(flags) is true;
    }

    public static bool CurrentRunning(object? game, string actionId)
    {
        var actions = Actions(game);
        if (actions == null)
            return false;
        foreach (var action in actions)
        {
            if (action == null)
                continue;
            if (action.GetType().GetProperty("IsStarted")?.GetValue(action) is false)
                continue;
            if (actionId.Length == 0 || Matches(action, actionId))
                return true;
        }

        return false;
    }

    public static bool IsConditionAlreadyMet(object? game)
    {
        var actions = Actions(game);
        if (actions == null)
            return false;
        foreach (var action in actions)
        {
            if (action == null)
                continue;
            var entity = action.GetType().GetProperty("Entity")?.GetValue(action);
            var components = entity?.GetType().GetProperty("Components")?.GetValue(entity) as System.Collections.IDictionary;
            if (components == null)
                continue;
            foreach (var value in components.Values)
            {
                if (value == null || value.GetType().GetMethod("SetStopFromOption", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) == null)
                    continue;
                var cond = value.GetType().GetProperty("StopCondition")?.GetValue(value);
                if (cond?.GetType().GetProperty("IsMet")?.GetValue(cond) is true)
                    return true;
            }
        }

        return false;
    }

    public static void ForceStopCurrent(object? game)
    {
        var actions = Actions(game);
        if (actions == null)
            return;
        foreach (var action in actions)
        {
            if (action == null || action.GetType().GetProperty("IsStarted")?.GetValue(action) is not true)
                continue;
            var tryStop = action.GetType().GetMethod("TryStop", BindingFlags.Public | BindingFlags.Instance);
            if (tryStop != null && tryStop.GetParameters().Length == 1)
                tryStop.Invoke(action, new object?[] { true });
            return;
        }
    }

    public static bool QueueStopRaised(object? game)
    {
        var actions = Actions(game);
        if (actions == null)
            return false;
        foreach (var action in actions)
        {
            if (action?.GetType().GetProperty("QueueStop")?.GetValue(action) is true)
                return true;
        }

        return false;
    }

    static System.Collections.IEnumerable? Actions(object? game)
    {
        var manager = game?.GetType().GetProperty("ActionManager")?.GetValue(game);
        return manager?.GetType().GetProperty("ActiveActions")?.GetValue(manager) as System.Collections.IEnumerable;
    }

    static bool Matches(object action, string actionId)
    {
        var wanted = ActionAddress.Split(actionId);
        var description = action.GetType().GetProperty("CurrentDescription")?.GetValue(action);
        var id = description?.GetType().GetProperty("Id")?.GetValue(description) as string;
        var entity = action.GetType().GetProperty("Entity")?.GetValue(action);
        var entityId = entity?.GetType().GetProperty("Id")?.GetValue(entity) as string;
        if (wanted.SkillId.Length == 0)
            return id == actionId || entityId == actionId;
        var recipeHit = id == wanted.EntityId || entityId == wanted.EntityId;
        var skillHit = id == wanted.SkillId || entityId == wanted.SkillId;
        return recipeHit && skillHit;
    }

    public static List<CatalogNode> ListSkills(object game)
    {
        var listed = new List<CatalogNode>();
        var entities = game.GetType().GetProperty("Entities")?.GetValue(game);
        var all = entities?.GetType().GetMethod("GetAllObjects")?.Invoke(entities, null) as System.Collections.IEnumerable;
        if (all == null)
            return listed;
        foreach (var entity in all)
        {
            if (entity == null)
                continue;
            var skill = BuildSkill(entity);
            if (skill != null && skill.Children.Count > 0)
                listed.Add(skill);
        }

        return ActionCatalog.WithoutCombat(listed);
    }

    static CatalogNode? BuildSkill(object entity)
    {
        var eid = entity.GetType().GetProperty("Id")?.GetValue(entity) as string;
        if (string.IsNullOrEmpty(eid))
            return null;
        var skill = new CatalogNode { Id = eid, Name = DisplayNameOf(entity) };
        if (eid == SkillStops.ThievingId)
        {
            if (entity.GetType().GetProperty("Components")?.GetValue(entity) is System.Collections.IDictionary thiefComps)
            {
                foreach (var value in thiefComps.Values)
                {
                    if (value == null || !IsActionComponent(value))
                        continue;
                    FillThieving(skill, value, BuildRecipeMaps(value));
                    break;
                }
            }

            return skill;
        }

        if (entity.GetType().GetProperty("Components")?.GetValue(entity) is System.Collections.IDictionary comps)
        {
            foreach (var value in comps.Values)
            {
                if (value == null || !IsActionComponent(value))
                    continue;
                var maps = BuildRecipeMaps(value);
                if (FillFromGroups(skill, value, "ActiveCategories", maps))
                    return skill;
                if (FillFromGroups(skill, value, "Locations", maps))
                    return skill;
                break;
            }
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        CollectLeaves(entity, 0, skill.Children, seen, eid);
        return skill;
    }

    sealed class RecipeMaps
    {
        public Dictionary<object?, string> ByRef { get; } = new();
        public Dictionary<string, string> ByName { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, string> IdToName { get; } = new(StringComparer.Ordinal);
    }

    static bool FillFromGroups(CatalogNode skill, object component, string propertyName, RecipeMaps maps)
    {
        object? pv;
        try
        {
            pv = component.GetType().GetProperty(propertyName)?.GetValue(component);
        }
        catch (Exception)
        {
            return false;
        }

        if (pv is not System.Collections.IEnumerable seq || pv is string)
            return false;
        var any = false;
        foreach (var item in seq)
        {
            if (item == null)
                continue;
            var key = item.GetType().GetProperty("Key")?.GetValue(item);
            var keyId = key?.GetType().GetProperty("Id")?.GetValue(key) as string ?? "";
            var val = item.GetType().GetProperty("Value")?.GetValue(item);
            if (string.IsNullOrEmpty(keyId) || val == null)
                continue;
            var group = new CatalogNode { Id = keyId, Name = GroupNameOf(val) };
            FillRecipeChildren(group, val, maps, skill.Id);
            skill.Children.Add(group);
            any = true;
        }

        return any;
    }

    static void FillThieving(CatalogNode skill, object component, RecipeMaps maps)
    {
        foreach (var name in new[] { "ActiveLocations", "Locations" })
        {
            object? pv;
            try
            {
                pv = component.GetType().GetProperty(name)?.GetValue(component);
            }
            catch (Exception)
            {
                continue;
            }

            if (pv is not System.Collections.IEnumerable seq || pv is string)
                continue;
            var added = new List<CatalogNode>();
            foreach (var item in seq)
            {
                if (item == null)
                    continue;
                var key = item.GetType().GetProperty("Key")?.GetValue(item);
                var keyId = key?.GetType().GetProperty("Id")?.GetValue(key) as string ?? "";
                var val = item.GetType().GetProperty("Value")?.GetValue(item);
                if (string.IsNullOrEmpty(keyId) || val == null)
                    continue;
                var group = new CatalogNode { Id = keyId, Name = GroupNameOf(val) };
                FillRecipeChildren(group, val, maps, skill.Id);
                group.Children = CatalogSort.ByLevel(group.Children).ToList();
                group.Level = LevelOf(val) ?? LowestLevel(group);
                added.Add(group);
            }

            if (added.Count == 0)
                continue;
            foreach (var group in CatalogSort.ByLevel(added))
                skill.Children.Add(group);
            return;
        }
    }

    static int? LowestLevel(CatalogNode group)
    {
        int? best = null;
        foreach (var child in group.Children)
        {
            if (child.Level is not int level)
                continue;
            if (best == null || level < best)
                best = level;
        }

        return best;
    }

    static void FillRecipeChildren(CatalogNode parent, object node, RecipeMaps maps, string skillId)
    {
        foreach (var prop in node.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.GetIndexParameters().Length > 0 || !prop.Name.Contains("Recipe", StringComparison.Ordinal))
                continue;
            object? pv;
            try
            {
                pv = prop.GetValue(node);
            }
            catch (Exception)
            {
                continue;
            }

            if (pv is not System.Collections.IEnumerable seq || pv is string)
                continue;
            foreach (var item in seq)
            {
                if (item == null)
                    continue;
                var key = item.GetType().GetProperty("Key")?.GetValue(item);
                var keyId = key?.GetType().GetProperty("Id")?.GetValue(key) as string ?? "";
                var val = item.GetType().GetProperty("Value")?.GetValue(item);
                var target = val ?? item;
                var id = target.GetType().GetProperty("Id")?.GetValue(target) as string ?? "";
                if ((string.IsNullOrEmpty(id) || id == "?") && maps.ByRef.TryGetValue(target, out var byRef))
                    id = byRef;
                else if ((string.IsNullOrEmpty(id) || id == "?") && maps.ByName.TryGetValue(DisplayNameOf(target), out var byName))
                    id = byName;
                if (string.IsNullOrEmpty(id))
                    continue;
                var name = DisplayNameOf(target);
                if (string.IsNullOrEmpty(name) && maps.IdToName.TryGetValue(id, out var mappedName))
                    name = mappedName;
                parent.Children.Add(new CatalogNode { Id = ActionAddress.Join(skillId, id), Name = name, Level = LevelOf(target) });
            }
        }
    }

    static RecipeMaps BuildRecipeMaps(object component)
    {
        var maps = new RecipeMaps();
        foreach (var prop in component.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.GetIndexParameters().Length > 0 || prop.Name is not ("ActiveRecipes" or "Recipes"))
                continue;
            object? pv;
            try
            {
                pv = prop.GetValue(component);
            }
            catch (Exception)
            {
                continue;
            }

            if (pv is not System.Collections.IEnumerable seq || pv is string)
                continue;
            foreach (var item in seq)
            {
                if (item == null)
                    continue;
                var key = item.GetType().GetProperty("Key")?.GetValue(item);
                var keyId = key?.GetType().GetProperty("Id")?.GetValue(key) as string;
                var val = item.GetType().GetProperty("Value")?.GetValue(item);
                if (keyId == null || val == null)
                    continue;
                maps.ByRef[val] = keyId;
                var vname = DisplayNameOf(val);
                if (!string.IsNullOrEmpty(vname) && !maps.ByName.ContainsKey(vname))
                    maps.ByName[vname] = keyId;
            }
        }

        var config = component.GetType().GetProperty("Config")?.GetValue(component);
        if (config != null)
        {
            foreach (var prop in config.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.GetIndexParameters().Length > 0 || !prop.Name.Contains("Recipe", StringComparison.Ordinal))
                    continue;
                object? pv;
                try
                {
                    pv = prop.GetValue(config);
                }
                catch (Exception)
                {
                    continue;
                }

                if (pv is not System.Collections.IEnumerable seq || pv is string)
                    continue;
                foreach (var item in seq)
                {
                    if (item == null)
                        continue;
                    var key = item.GetType().GetProperty("Key")?.GetValue(item);
                    var keyId = key?.GetType().GetProperty("Id")?.GetValue(key) as string;
                    var val = item.GetType().GetProperty("Value")?.GetValue(item);
                    var target = val ?? item;
                    var id = target.GetType().GetProperty("Id")?.GetValue(target) as string ?? keyId ?? "";
                    var vname = DisplayNameOf(target);
                    if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(vname) && !maps.IdToName.ContainsKey(id))
                        maps.IdToName[id] = vname;
                }
            }
        }

        return maps;
    }

    static string GroupNameOf(object group)
    {
        var name = DisplayNameOf(group);
        if (!string.IsNullOrEmpty(name))
            return name;
        foreach (var propName in new[] { "Data", "Location" })
        {
            object? pv;
            try
            {
                pv = group.GetType().GetProperty(propName)?.GetValue(group);
            }
            catch (Exception)
            {
                continue;
            }

            if (pv == null)
                continue;
            var nested = DisplayNameOf(pv);
            if (!string.IsNullOrEmpty(nested))
                return nested;
        }

        return "";
    }

    static bool IsActionComponent(object component)
    {
        for (var type = component.GetType(); type != null; type = type.BaseType)
        {
            if (type.Name == "ActionComponent")
                return true;
        }

        return false;
    }

    static string DisplayNameOf(object obj)
    {
        var display = obj.GetType().GetProperty("DisplayName")?.GetValue(obj);
        var name = display?.GetType().GetProperty("Text")?.GetValue(display) as string;
        if (!string.IsNullOrWhiteSpace(name))
            return name;
        return display?.ToString() ?? obj.GetType().GetProperty("Id")?.GetValue(obj) as string ?? "";
    }

    internal static void CollectLeaves(object obj, int depth, List<CatalogNode> leaves, HashSet<string> seen, string? skillId = null)
    {
        if (depth > 3)
            return;
        var space = obj.GetType().Namespace ?? "";
        if (space.StartsWith("Godot", StringComparison.Ordinal) || space.StartsWith("System", StringComparison.Ordinal))
            return;
        foreach (var property in obj.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0)
                continue;
            if (property.Name is not ("Recipes" or "Config" or "Components"))
                continue;
            object? value;
            try
            {
                value = property.GetValue(obj);
            }
            catch (Exception)
            {
                continue;
            }

            if (value == null)
                continue;
            if (property.Name == "Components" && value is System.Collections.IDictionary dictionary)
            {
                foreach (var child in dictionary.Values)
                {
                    if (child != null)
                        CollectLeaves(child, depth + 1, leaves, seen, skillId);
                }

                continue;
            }

            if (property.Name == "Config")
            {
                CollectLeaves(value, depth + 1, leaves, seen, skillId);
                continue;
            }

            if (value is System.Collections.IEnumerable sequence && value is not string)
            {
                foreach (var item in sequence)
                {
                    if (item != null)
                        TryAddLeaf(item, leaves, seen, skillId);
                }
            }
        }
    }

    static void TryAddLeaf(object item, List<CatalogNode> leaves, HashSet<string> seen, string? skillId)
    {
        if (item.GetType().GetProperty("Id")?.GetValue(item) is not string id || id.Length == 0)
            return;
        if (!seen.Add(id))
            return;
        var leafId = string.IsNullOrEmpty(skillId) ? id : ActionAddress.Join(skillId, id);
        leaves.Add(new CatalogNode { Id = leafId, Name = DisplayNameOf(item), Level = LevelOf(item) });
    }

    internal static int? LevelOf(object recipe)
    {
        var stated = StatedLevel(recipe);
        if (stated != null)
            return stated;
        var xp = ExperienceOf(recipe);
        if (xp == null)
            return null;
        try
        {
            var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "GamesByMalcs.Melvor2");
            var tableType = asm?.GetTypes().FirstOrDefault(t => t.Name == "StandardExperienceTable");
            var table = tableType?.GetProperty("Default", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            var level = table?.GetType().GetMethod("GetLevelFromXp")?.Invoke(table, new object[] { xp.Value });
            return level is int lv ? lv : null;
        }
        catch (Exception)
        {
            return null;
        }
    }

    static int? StatedLevel(object recipe)
    {
        foreach (var name in new[] { "LevelRequirement", "UnlockLevel" })
        {
            if (recipe.GetType().GetProperty(name)?.GetValue(recipe) is int level && level > 0)
                return level;
        }

        try
        {
            var requirements = recipe.GetType().GetProperty("Requirements")?.GetValue(recipe);
            var conditions = requirements?.GetType().GetProperty("Conditions")?.GetValue(requirements);
            if (conditions is not System.Collections.IEnumerable seq || conditions is string)
                return null;
            foreach (var condition in seq)
            {
                if (condition == null || !condition.GetType().Name.Contains("Level", StringComparison.Ordinal))
                    continue;
                foreach (var name in new[] { "Level", "RequiredLevel", "UnlockLevel" })
                {
                    if (condition.GetType().GetProperty(name)?.GetValue(condition) is int level && level > 0)
                        return level;
                }
            }
        }
        catch (Exception)
        {
            return null;
        }

        return null;
    }

    internal static int? ExperienceOf(object recipe)
    {
        try
        {
            var requirements = recipe.GetType().GetProperty("Requirements")?.GetValue(recipe);
            var conditions = requirements?.GetType().GetProperty("Conditions")?.GetValue(requirements);
            if (conditions is not System.Collections.IEnumerable seq || conditions is string)
                return null;
            foreach (var condition in seq)
            {
                if (condition == null || !condition.GetType().Name.Contains("ExperienceCondition", StringComparison.Ordinal))
                    continue;
                var xp = condition.GetType().GetProperty("Experience")?.GetValue(condition);
                return xp is int experience && experience > 0 ? experience : null;
            }
        }
        catch (Exception)
        {
            return null;
        }

        return null;
    }
}


static class LiveStop
{
    static string? _watchSkill;
    static int _watchLevel;
    static string? _watchItem;
    static long _watchAmount;
    static long _watchBaseline;
    static long _watchGain;

    public static void ArmLevelWatch(string skillId, int level)
    {
        _watchSkill = skillId;
        _watchLevel = level;
    }

    public static void ClearLevelWatch()
    {
        _watchSkill = null;
        _watchItem = null;
        _watchBaseline = 0;
        _watchGain = 0;
    }

    internal static bool LevelWatching => _watchSkill != null;

    public static bool LevelReached(object? game)
    {
        if (_watchSkill == null || game == null)
            return false;
        var experience = FindExperience(game, _watchSkill);
        return experience?.GetType().GetProperty("Level")?.GetValue(experience) is int level && level >= _watchLevel;
    }

    public static bool QuantityReached(object? game)
    {
        if (_watchItem == null || game == null)
            return false;
        var owned = OwnedCount(game, _watchItem);
        return owned != null && owned >= _watchAmount;
    }

    static void ArmQuantityWatch(string itemId, long baseline, long amount)
    {
        _watchItem = itemId;
        _watchBaseline = baseline;
        _watchGain = amount;
        _watchAmount = baseline > long.MaxValue - amount ? long.MaxValue : baseline + amount;
    }

    internal static TaskProgress? QuantityProgress(object? game)
    {
        if (_watchItem == null || _watchGain <= 0 || game == null)
            return null;
        var owned = OwnedCount(game, _watchItem);
        if (owned == null)
            return null;
        return ProgressMath.Gain(_watchBaseline, owned, _watchGain);
    }

    static long? OwnedCount(object game, string itemId)
    {
        if (!TryData(game, "GamesByMalcs.Melvor2.Data.Items.Item", itemId, out var item) || item == null)
            return null;
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null)
                continue;
            if (entity.GetType().GetProperty("Id")?.GetValue(entity) as string != "MelvorBase:Bank")
                continue;
            if (entity.GetType().GetProperty("Components")?.GetValue(entity) is not System.Collections.IDictionary components)
                return null;
            foreach (var value in components.Values)
            {
                if (value == null || !ImplementsInterface(value, "IInventory"))
                    continue;
                foreach (var method in value.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public))
                {
                    if (method.Name != "GetQuantity")
                        continue;
                    var parameters = method.GetParameters();
                    if (parameters.Length != 1 || !parameters[0].ParameterType.IsInstanceOfType(item))
                        continue;
                    try
                    {
                        return method.Invoke(value, new[] { item }) switch
                        {
                            int n => n,
                            long n => n,
                            _ => null,
                        };
                    }
                    catch (Exception)
                    {
                        return null;
                    }
                }
            }
        }

        return null;
    }

    public static bool TryHand(object game, string actionId, StopSpec stop, Action<bool> onMet, ModLog log)
    {
        ClearLevelWatch();
        if (stop.Kind == StopKind.Exhaust && ActionAddress.Split(actionId).SkillId == SkillStops.ThievingId)
        {
            log.Line("TryHand 扒窃耗尽由插件看食物");
            return true;
        }

        if (stop.Kind == StopKind.Quantity)
        {
            if (string.IsNullOrEmpty(stop.ItemOrCurrencyId) || stop.Amount is not long amount || amount <= 0)
            {
                log.Line("TryHand 数量没填完整");
                return false;
            }

            var owned = OwnedCount(game, stop.ItemOrCurrencyId);
            log.Line("TryHand 银行 " + stop.ItemOrCurrencyId + " 有 " + (owned?.ToString() ?? "?") + " 再要 " + amount);
            if (owned == null)
                return false;
            ArmQuantityWatch(stop.ItemOrCurrencyId, owned.Value, amount);
            log.Line("TryHand 银行采到 " + (owned.Value > long.MaxValue - amount ? long.MaxValue : owned.Value + amount) + " 再停");
            return true;
        }

        if (stop.Kind == StopKind.Forever)
        {
            log.Line("TryHand 无限，不设停止条件");
            return true;
        }

        if (stop.Kind == StopKind.BankFull)
            return SetBankFull(log);
        var option = MakeStopOption(game, actionId, stop, log);
        log.Line("TryHand option=" + (option?.GetType().FullName ?? "null"));
        if (option == null)
        {
            if (stop.Kind == StopKind.CraftCount && stop.Count is int cuts
                && (TryArmCutTree(game, actionId, cuts, onMet, log) || TryArmMineRock(game, actionId, cuts, onMet, log)))
                return true;
            return false;
        }
        var component = FindUntil(game, actionId, log);
        log.Line("TryHand until=" + (component?.GetType().FullName ?? "null"));
        var method = component?.GetType().GetMethod("SetStopFromOption", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        log.Line("TryHand setStopFromOption=" + (method == null ? "null" : method.ToString()));
        if (component == null || method == null)
        {
            if (stop.Kind == StopKind.Level && stop.SkillId != null && stop.Level != null)
            {
                ArmLevelWatch(stop.SkillId, stop.Level.Value);
                log.Line("TryHand 这个技能没有停止组件，改由插件看等级 " + stop.SkillId + " " + stop.Level.Value);
                return true;
            }

            log.Line("SetStopFromOption 对不上，失败");
            return false;
        }

        ClearLevelWatch();
        RememberSelectedStop(component, option, log);

        try
        {
            method.Invoke(component, new[] { option });
        }
        catch (Exception ex)
        {
            log.Line("TryHand invoke " + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
            return false;
        }
        var cond = component.GetType().GetProperty("StopCondition")?.GetValue(component);
        var goal = component.GetType().GetProperty("StopGoal")?.GetValue(component);
        log.Line("TryHand stopCondition=" + (cond?.GetType().FullName ?? "null") + " stopGoal=" + (goal?.GetType().FullName ?? "null"));
        if (!StopWasSet(cond, goal))
        {
            log.Line("TryHand 停止条件是空的，失败");
            return false;
        }
        if (cond != null)
        {
            var isMet = cond.GetType().GetProperty("IsMet")?.GetValue(cond);
            log.Line("TryHand condIsMet=" + (isMet?.ToString() ?? "null"));
            var level = cond.GetType().GetProperty("Level")?.GetValue(cond);
            log.Line("TryHand condLevel=" + (level?.ToString() ?? "null"));
            if (isMet is true)
            {
                StopHost(component, log);
                log.Line("TryHand stoppedAlreadyMet");
            }
            WatchMet(component, onMet);
        }
        if (goal != null)
            WatchComplete(goal, onMet, component, log);
        return true;
    }

    internal static bool StopWasSet(object? condition, object? goal) => condition != null || goal != null;

    static void RememberSelectedStop(object component, object option, ModLog log)
    {
        var selected = component.GetType().GetProperty("SelectedStopOption", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (selected?.CanWrite != true)
            return;
        try
        {
            selected.SetValue(component, option);
            log.Line("TryHand selectedStopOption=set");
        }
        catch (Exception ex)
        {
            log.Line("TryHand selectedStopOption " + ex.GetType().Name);
        }
    }

    static bool TryArmCutTree(object game, string actionId, int count, Action<bool> onMet, ModLog log)
    {
        if (count <= 0)
            return false;
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null)
                continue;
            var component = FindActionComponent(entity, actionId);
            if (component == null || !component.GetType().Name.Contains("Woodcutting", StringComparison.Ordinal))
                continue;
            var recipe = FindRecipe(component, actionId);
            if (recipe == null)
            {
                log.Line("TryHand 伐木配方对不上 " + actionId);
                return false;
            }
            var goalType = component.GetType().Assembly.GetType("GamesByMalcs.Melvor2.Entities.Woodcutting.Goals.CutTreeGoal");
            var ctor = goalType?.GetConstructors().FirstOrDefault(c => c.GetParameters().Length == 5);
            if (ctor == null)
            {
                log.Line("TryHand 伐木次数对不上，失败");
                return false;
            }
            object goal;
            try
            {
                goal = ctor.Invoke(new object?[] { recipe, component, "", (double)count, null });
            }
            catch (Exception ex)
            {
                log.Line("TryHand 伐木次数 " + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
                return false;
            }
            var active = goal.GetType().GetMethod("CreateActive")?.Invoke(goal, null);
            if (active == null)
            {
                log.Line("TryHand 伐木次数没有激活，失败");
                return false;
            }
            try
            {
                active.GetType().GetMethod("SetActive")?.Invoke(active, null);
            }
            catch (Exception ex)
            {
                log.Line("TryHand 伐木次数激活 " + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
                return false;
            }
            WatchComplete(active, onMet, component, log);
            log.Line("TryHand 伐木次数 " + count + " " + actionId);
            return true;
        }

        return false;
    }

    static bool TryArmMineRock(object game, string actionId, int count, Action<bool> onMet, ModLog log)
    {
        if (count <= 0)
            return false;
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null)
                continue;
            var component = FindActionComponent(entity, actionId);
            if (component == null || !component.GetType().Name.Contains("Mining", StringComparison.Ordinal))
                continue;
            var recipe = FindRecipe(component, actionId) ?? FindGatheringTarget(component, "Rocks", actionId);
            var category = recipe?.GetType().GetProperty("Category")?.GetValue(recipe);
            if (recipe == null || category == null)
            {
                log.Line("TryHand 采矿配方对不上 " + actionId);
                return false;
            }
            var goalType = component.GetType().Assembly.GetType("GamesByMalcs.Melvor2.Entities.Mining.Goals.MineRockGoal");
            var ctor = goalType?.GetConstructors().FirstOrDefault(c => c.GetParameters().Length == 6);
            if (ctor == null)
            {
                log.Line("TryHand 采矿次数对不上，失败");
                return false;
            }
            object goal;
            try
            {
                goal = ctor.Invoke(new object?[] { category, recipe, component, "", (double)count, null });
            }
            catch (Exception ex)
            {
                log.Line("TryHand 采矿次数 " + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
                return false;
            }
            var active = goal.GetType().GetMethod("CreateActive")?.Invoke(goal, null);
            if (active == null)
            {
                log.Line("TryHand 采矿次数没有激活，失败");
                return false;
            }
            try
            {
                active.GetType().GetMethod("SetActive")?.Invoke(active, null);
            }
            catch (Exception ex)
            {
                log.Line("TryHand 采矿次数激活 " + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
                return false;
            }
            WatchComplete(active, onMet, component, log);
            log.Line("TryHand 采矿次数 " + count + " " + actionId);
            return true;
        }

        return false;
    }

    static void WatchComplete(object goal, Action<bool> onMet, object host, ModLog log)
    {
        var ev = goal.GetType().GetEvent("IsCompleteChanged");
        if (ev?.EventHandlerType == null)
        {
            log.Line("TryHand 目标完成事件对不上");
            return;
        }
        SubscribeBool(ev, goal, met =>
        {
            if (!met)
                return;
            onMet(true);
            StopHost(host, log);
            log.Line("TryHand 制作次数到了");
        }, "NewValue");
        if (goal.GetType().GetProperty("IsComplete")?.GetValue(goal) is true)
        {
            onMet(true);
            StopHost(host, log);
            log.Line("TryHand 制作次数已经到了");
        }
    }

    static void StopHost(object host, ModLog log)
    {
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        var action = host.GetType().GetProperty("Action", flags)?.GetValue(host) ?? host;
        var tryStop = action.GetType().GetMethod("TryStop", flags, null, new[] { typeof(bool) }, null)
            ?? action.GetType().GetMethod("TryStop", flags, null, Type.EmptyTypes, null);
        if (tryStop == null)
        {
            log.Line("TryHand 停不了当前动作");
            return;
        }
        try
        {
            if (tryStop.GetParameters().Length == 1)
                tryStop.Invoke(action, new object?[] { true });
            else
                tryStop.Invoke(action, null);
        }
        catch (Exception ex)
        {
            log.Line("TryHand 停止 " + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
        }
    }

    internal static bool RecipeBlocked(object game, string actionId)
    {
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null)
                continue;
            var component = FindActionComponent(entity, actionId);
            if (component == null)
                continue;
            var recipe = ProbeRecipe(component, actionId);
            return StartGate.RecipeUnavailable(recipe.CanMake, recipe.RequirementsMet, gatheringTarget: false);
        }

        return false;
    }

    static (bool? CanMake, bool? RequirementsMet) ProbeRecipe(object component, string actionId)
    {
        if (component.GetType().GetProperty("ActiveRecipes")?.GetValue(component) is not System.Collections.IEnumerable activeRecipes)
            return (null, null);
        foreach (var recipe in activeRecipes)
        {
            if (recipe == null)
                continue;
            var key = recipe.GetType().GetProperty("Key")?.GetValue(recipe);
            var keyId = key?.GetType().GetProperty("Id")?.GetValue(key) as string;
            if (keyId != ActionAddress.Split(actionId).EntityId)
                continue;
            var value = recipe.GetType().GetProperty("Value")?.GetValue(recipe);
            if (value == null)
                return (null, null);
            bool? canMake = null;
            var canCreate = component.GetType().GetMethod("CanCreateRecipe", BindingFlags.Public | BindingFlags.Instance);
            if (canCreate != null && canCreate.GetParameters().Length == 1 && canCreate.GetParameters()[0].ParameterType.IsInstanceOfType(value))
                canMake = canCreate.Invoke(component, new[] { value }) is true;
            bool? requirementsMet = null;
            var reqMet = component.GetType().GetMethod("AreRecipeRequirementsMet", BindingFlags.Public | BindingFlags.Instance);
            if (reqMet != null && reqMet.GetParameters().Length == 1 && reqMet.GetParameters()[0].ParameterType.IsInstanceOfType(value))
                requirementsMet = reqMet.Invoke(component, new[] { value }) is true;
            return (canMake, requirementsMet);
        }

        return (null, null);
    }

    internal static bool LastStartMissingMaterials { get; private set; }
    internal static bool LastStartRecipeUnavailable { get; private set; }

    public static bool TryStart(object game, StartMemberDecision decision, string actionId, ModLog log)
    {
        LastStartMissingMaterials = false;
        LastStartRecipeUnavailable = false;
        if (!decision.MayCall || decision.Signature == null || !StartMemberGate.AllowsCall(decision, decision.Signature))
            return false;
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null)
                continue;
            var component = FindActionComponent(entity, actionId, log);
            if (component == null)
                continue;
            var method = component.GetType().GetMethod("TryStart", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            if (method == null || ReflectSignature(method) != decision.Signature)
            {
                log.Line("开始成员签名对不上，失败");
                return false;
            }

            if (FishingDescribes(component, actionId))
            {
                log.Line("TS 已经在做这项");
                return true;
            }

            var stopMethod = component.GetType().GetMethod("TryStop", BindingFlags.Public | BindingFlags.Instance);
            if (stopMethod != null && stopMethod.GetParameters().Length == 1)
            {
                var stopped = stopMethod.Invoke(component, new object?[] { true });
                log.Line("TS tryStop=" + (stopped?.ToString() ?? "null"));
            }

            var recipe = FindRecipe(component, actionId);
            object? selectArg = recipe;
            bool? canMake = null;
            bool? requirementsMet = null;
            var activeRecipes = component.GetType().GetProperty("ActiveRecipes")?.GetValue(component) as System.Collections.IEnumerable;
            if (activeRecipes != null)
            {
                var metList = new List<string>();
                foreach (var ar in activeRecipes)
                {
                    if (ar == null)
                        continue;
                    var key = ar.GetType().GetProperty("Key")?.GetValue(ar);
                    var keyId = key?.GetType().GetProperty("Id")?.GetValue(key) as string;
                    var val = ar.GetType().GetProperty("Value")?.GetValue(ar);
                    var reqMet = component.GetType().GetMethod("AreRecipeRequirementsMet", BindingFlags.Public | BindingFlags.Instance);
                    var canCreate = component.GetType().GetMethod("CanCreateRecipe", BindingFlags.Public | BindingFlags.Instance);
                    if (reqMet != null && val != null && reqMet.GetParameters().Length == 1 && reqMet.GetParameters()[0].ParameterType.IsInstanceOfType(val))
                    {
                        var ok = reqMet.Invoke(component, new[] { val }) is true;
                        if (ok)
                        {
                            var can = canCreate != null && canCreate.GetParameters().Length == 1 && canCreate.GetParameters()[0].ParameterType.IsInstanceOfType(val) && canCreate.Invoke(component, new[] { val }) is true;
                            metList.Add((keyId ?? "?") + (can ? "*" : ""));
                        }
                    }
                    if (keyId == ActionAddress.Split(actionId).EntityId)
                    {
                        selectArg = val;
                        if (reqMet != null && val != null && reqMet.GetParameters().Length == 1 && reqMet.GetParameters()[0].ParameterType.IsInstanceOfType(val))
                            requirementsMet = reqMet.Invoke(component, new[] { val }) is true;
                        if (canCreate != null && val != null && canCreate.GetParameters().Length == 1 && canCreate.GetParameters()[0].ParameterType.IsInstanceOfType(val))
                            canMake = canCreate.Invoke(component, new[] { val }) is true;
                    }
                }
                log.Line("TS metRecipes=" + string.Join(",", metList.Take(20)));
            }
            else
            {
                log.Line("TS activeRecipes=null");
            }
            log.Line("TS selectArg=" + (selectArg?.GetType().Name ?? "null"));
            if (StartGate.RecipeUnavailable(canMake, requirementsMet, HasGatheringTarget(component, actionId)))
            {
                LastStartRecipeUnavailable = true;
                LastStartMissingMaterials = canMake == false;
                log.Line((canMake == false ? "材料不够，不能做 " : "配方条件不满足，不能做 ") + actionId);
                return false;
            }

            if (selectArg != null)
            {
                var deselect = component.GetType().GetMethod("DeselectRecipe", BindingFlags.Public | BindingFlags.Instance);
                if (deselect != null && deselect.GetParameters().Length == 0)
                {
                    try
                    {
                        deselect.Invoke(component, null);
                        log.Line("TS deselectInvoked");
                    }
                    catch (Exception ex)
                    {
                        log.Line("TS deselectEx=" + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
                    }
                }
                var select = component.GetType().GetMethod("SelectRecipe", BindingFlags.Public | BindingFlags.Instance);
                if (select != null && select.GetParameters().Length == 1 && select.GetParameters()[0].ParameterType.IsInstanceOfType(selectArg))
                {
                    try
                    {
                        var reqMet = component.GetType().GetMethod("AreRecipeRequirementsMet", BindingFlags.Public | BindingFlags.Instance);
                        var ok = reqMet?.Invoke(component, new[] { selectArg }) is true;
                        log.Line("TS preReqMet=" + ok);
                        var cat = selectArg.GetType().GetProperty("Category")?.GetValue(selectArg);
                        log.Line("TS cat=" + (cat?.GetType().GetProperty("Id")?.GetValue(cat) as string ?? "?"));
                        log.Line("TS comp=" + component.GetType().FullName);
                        var selCatProp = component.GetType().GetProperty("SelectedCategory");
                        var selCat = selCatProp?.GetValue(component);
                        log.Line("TS selCat=" + (selCat?.GetType().GetProperty("Id")?.GetValue(selCat) as string ?? "?"));
                        var catProp = component.GetType().GetProperty("ActiveCategories");
                        if (catProp?.GetValue(component) is System.Collections.IEnumerable cats)
                        {
                            foreach (var c in cats)
                            {
                                if (c == null)
                                    continue;
                                var key = c.GetType().GetProperty("Key")?.GetValue(c);
                                var cid = key?.GetType().GetProperty("Id")?.GetValue(key) as string ?? "?";
                                if (cid == "MelvorBase:RecipeBases")
                                {
                                    var val = c.GetType().GetProperty("Value")?.GetValue(c);
                                    var selectCat = component.GetType().GetMethod("SelectCategory", BindingFlags.Public | BindingFlags.Instance);
                                    if (selectCat != null && selectCat.GetParameters().Length == 1 && val != null && selectCat.GetParameters()[0].ParameterType.IsInstanceOfType(val))
                                    {
                                        selectCat.Invoke(component, new[] { val });
                                        log.Line("TS selectCatInvoked");
                                    }
                                }
                            }
                        }
                        else
                        {
                            log.Line("TS cats=null");
                        }
                        var selCat2 = component.GetType().GetProperty("SelectedCategory")?.GetValue(component);
                        log.Line("TS selCat2=" + (selCat2?.GetType().GetProperty("Id")?.GetValue(selCat2) as string ?? "?"));
                        select.Invoke(component, new[] { selectArg });
                        log.Line("TS selectInvoked");
                        var selField = FindPrivateField(component.GetType(), "_selectedRecipe");
                        var selFieldVal = selField?.GetValue(component);
                        log.Line("TS selFieldType=" + (selFieldVal?.GetType().FullName ?? "null"));
                        if (selFieldVal == null && selField != null)
                        {
                            selField.SetValue(component, selectArg);
                            log.Line("TS selFieldForced");
                        }
                        var selNow = component.GetType().GetProperty("SelectedRecipe")?.GetValue(component);
                        log.Line("TS selNowType=" + (selNow?.GetType().FullName ?? "null"));
                    }
                    catch (Exception ex)
                    {
                        log.Line("TS selectEx=" + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
                    }
                }
            }
            var selAfter = component.GetType().GetProperty("SelectedRecipe")?.GetValue(component);
            log.Line("TS selectedAfter=" + (selAfter?.GetType().GetProperty("Id")?.GetValue(selAfter) as string ?? "?"));
            var descAfter = component.GetType().GetProperty("CurrentDescription")?.GetValue(component);
            log.Line("TS descAfter=" + (descAfter?.GetType().GetProperty("Id")?.GetValue(descAfter) as string ?? "?"));
            var creating = component.GetType().GetProperty("CreatingRecipe")?.GetValue(component);
            log.Line("TS creating=" + (creating?.GetType().GetProperty("Id")?.GetValue(creating) as string ?? "?"));
            var arCount = component.GetType().GetProperty("ActiveRecipes")?.GetValue(component) as System.Collections.ICollection;
            log.Line("TS arCount=" + (arCount?.Count.ToString() ?? "?"));

            SelectGatheringTarget(component, actionId, log);
            StopWhateverIsRunning(game, log);
            var thieving = TryStartThieving(component, actionId, log, () => method.Invoke(component, Array.Empty<object?>()) is true);
            if (thieving != null)
            {
                if (thieving == false)
                {
                    log.Line("TryStart 返回 false，失败");
                    return false;
                }

                log.Line("开始主动作 " + actionId);
                return true;
            }

            var fishing = TryStartFishing(component, actionId, log, () => method.Invoke(component, Array.Empty<object?>()) is true);
            if (fishing != null)
            {
                if (fishing == false)
                {
                    log.Line("TryStart 返回 false，失败");
                    return false;
                }

                log.Line("开始主动作 " + actionId);
                return true;
            }

            var started = method.Invoke(component, Array.Empty<object?>()) is true;
            if (!started && StartGathering(component, actionId, log, () => method.Invoke(component, Array.Empty<object?>()) is true))
                started = true;
            if (!started)
            {
                log.Line("TryStart 返回 false，失败");
                return false;
            }

            log.Line("开始主动作 " + actionId);
            return true;
        }

        log.Line("匹配不到组件，失败");
        return false;
    }

    public static void WatchStopped(object game, string actionId, Action onStopped, ModLog? log = null)
    {
        var actions = game.GetType().GetProperty("ActionManager")?.GetValue(game)
            ?.GetType().GetProperty("ActiveActions")?.GetValue(game.GetType().GetProperty("ActionManager")?.GetValue(game));
        if (actions is not System.Collections.IEnumerable list)
        {
            log?.Line("WS no actions");
            return;
        }
        foreach (var action in list)
        {
            if (action == null)
                continue;
            var desc = action.GetType().GetProperty("CurrentDescription")?.GetValue(action);
            var did = desc?.GetType().GetProperty("Id")?.GetValue(desc) as string ?? "?";
            var stopped = action.GetType().GetEvent("Stopped");
            log?.Line("WS action=" + action.GetType().Name + " desc=" + did + " ev=" + (stopped?.EventHandlerType?.FullName ?? "null"));
            if (stopped?.EventHandlerType == null)
                continue;
            var invoke = stopped.EventHandlerType.GetMethod("Invoke");
            var parameters = invoke?.GetParameters();
            if (parameters == null || parameters.Length != 2)
                continue;
            var sender = System.Linq.Expressions.Expression.Parameter(parameters[0].ParameterType, "sender");
            var args = System.Linq.Expressions.Expression.Parameter(parameters[1].ParameterType, "args");
            var call = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(onStopped), onStopped.GetType().GetMethod("Invoke")!);
            var lambda = System.Linq.Expressions.Expression.Lambda(stopped.EventHandlerType, call, sender, args);
            stopped.AddEventHandler(action, lambda.Compile());
            log?.Line("WS subscribed " + did);
            return;
        }

        _ = actionId;
    }

    static string ReflectSignature(MethodInfo method)
    {
        var args = string.Join(", ", method.GetParameters().Select(p => (p.ParameterType.FullName ?? p.ParameterType.Name) + " " + p.Name));
        var returned = method.ReturnType.FullName ?? method.ReturnType.Name;
        return returned + " " + method.Name + "(" + args + ")";
    }

    static System.Reflection.FieldInfo? FindPrivateField(Type type, string name)
    {
        for (var t = type; t != null; t = t.BaseType)
        {
            var f = t.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (f != null)
                return f;
        }

        return null;
    }

    internal static object? MatchingComponent(object entity, string actionId)
        => FindActionComponent(entity, actionId);

    static object? FindActionComponent(object entity, string actionId, ModLog? log = null)
    {
        var skillId = entity.GetType().GetProperty("Id")?.GetValue(entity) as string ?? "";
        var recipeId = ActionAddress.Split(actionId).EntityId;
        if (ActionTarget.First(new[] { new ActionTarget.Candidate(skillId, recipeId) }, actionId) == null)
            return null;
        actionId = recipeId;
        if (entity.GetType().GetProperty("Components")?.GetValue(entity) is not System.Collections.IDictionary components)
            return null;
        foreach (var value in components.Values)
        {
            if (value == null || !IsActionComponent(value))
                continue;
            var id = value.GetType().GetProperty("Id")?.GetValue(value) as string ?? "?";
            var eid = value.GetType().GetProperty("Entity")?.GetValue(value)?.GetType().GetProperty("Id")?.GetValue(value?.GetType().GetProperty("Entity")?.GetValue(value)) as string ?? "?";
            var desc = value.GetType().GetProperty("CurrentDescription")?.GetValue(value);
            var did = desc?.GetType().GetProperty("Id")?.GetValue(desc) as string ?? "?";
            log?.Line("AC " + value.GetType().Name + " id=" + id + " eid=" + eid + " desc=" + did + " want=" + actionId);
            if (value.GetType().Name.Contains("Cooking", StringComparison.Ordinal))
            {
                var config = value.GetType().GetProperty("Config")?.GetValue(value);
                foreach (var prop in config?.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance) ?? Array.Empty<System.Reflection.PropertyInfo>())
                {
                    if (prop.GetIndexParameters().Length > 0 || !prop.Name.Contains("Recipe", StringComparison.Ordinal))
                        continue;
                    if (prop.GetValue(config) is System.Collections.IEnumerable list && list is not string)
                    {
                        var ids = new List<string>();
                        foreach (var r in list)
                            ids.Add(r?.GetType().GetProperty("Id")?.GetValue(r) as string ?? "?");
                        log?.Line("AC cooking config." + prop.Name + "=" + string.Join(",", ids.Take(8)));
                    }
                }
                foreach (var m in value.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (m.Name is "TryStart" or "SelectRecipe" or "SelectCurrentAction" or "StartCreating" or "TryStop")
                    {
                        var ps = string.Join(",", m.GetParameters().Select(x => (x.ParameterType.FullName ?? x.ParameterType.Name) + " " + x.Name));
                        log?.Line("AC cooking sig " + m.Name + "(" + ps + ") -> " + (m.ReturnType.FullName ?? m.ReturnType.Name));
                    }
                }
            }
            if (ComponentMatches(value, actionId))
                return value;
        }

        return null;
    }

    static bool IsActionComponent(object component)
    {
        for (var type = component.GetType(); type != null; type = type.BaseType)
        {
            if (type.Name == "ActionComponent")
                return true;
        }

        return false;
    }

    static bool ComponentMatches(object component, string actionId)
    {
        actionId = ActionAddress.Split(actionId).EntityId;
        if (component.GetType().GetProperty("Id")?.GetValue(component) as string == actionId)
            return true;
        var entity = component.GetType().GetProperty("Entity")?.GetValue(component);
        if (entity?.GetType().GetProperty("Id")?.GetValue(entity) as string == actionId)
            return true;
        var description = component.GetType().GetProperty("CurrentDescription")?.GetValue(component);
        if (description?.GetType().GetProperty("Id")?.GetValue(description) as string == actionId)
            return true;
        return FindRecipe(component, actionId) != null || HasGatheringTarget(component, actionId);
    }

    static void StopWhateverIsRunning(object game, ModLog log)
    {
        var manager = game.GetType().GetProperty("ActionManager")?.GetValue(game);
        var stop = manager?.GetType().GetMethod("TryStopActive", BindingFlags.Public | BindingFlags.Instance);
        if (stop == null || stop.GetParameters().Length != 1)
            return;
        var stopped = stop.Invoke(manager, new object?[] { true });
        log.Line("TS stopActive=" + (stopped?.ToString() ?? "null"));
    }

    static bool? TryStartThieving(object component, string actionId, ModLog log, Func<bool> tryStart)
    {
        if (ActionAddress.Split(actionId).SkillId != SkillStops.ThievingId)
            return null;
        var wanted = ActionAddress.Split(actionId).EntityId;
        object? location = null;
        object? recipe = null;
        foreach (var name in new[] { "ActiveLocations", "Locations" })
        {
            foreach (var (_, spot) in Entries(Prop(component, name)))
            {
                foreach (var (_, child) in Entries(Prop(spot, "Recipes")))
                {
                    var id = IdOf(child) ?? IdOf(Prop(child, "Recipe"));
                    if (id != wanted)
                        continue;
                    location = spot;
                    recipe = child;
                    break;
                }

                if (location != null)
                    break;
            }

            if (location != null)
                break;
        }

        if (location == null)
            return false;
        InvokeOne(component, "SelectCategory", location, log, "TS thievingCategory");
        InvokeOne(component, "SetCurrentLocation", location, log, "TS thievingLocation");
        if (recipe != null)
        {
            InvokeOne(component, "SelectRecipe", recipe, log, "TS thievingRecipe");
            InvokeOne(component, "TryStartActiveRecipe", recipe, log, "TS thievingActive");
            InvokeOne(component, "StartActiveRecipe", recipe, log, "TS thievingStart");
        }

        return tryStart() || ThievingRunning(component, actionId);
    }

    static bool ThievingRunning(object component, string actionId)
    {
        var wanted = ActionAddress.Split(actionId).EntityId;
        var current = Prop(component, "CurrentRecipe") ?? Prop(component, "SelectedRecipe");
        var id = IdOf(current) ?? IdOf(Prop(current, "Recipe"));
        if (id != wanted)
            return false;
        return component.GetType().GetProperty("IsStarted")?.GetValue(component) is not false;
    }

    static bool? TryStartFishing(object component, string actionId, ModLog log, Func<bool> tryStart)
    {
        var setLocation = component.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(method => method.Name == "SetCurrentLocation" && method.GetParameters().Length == 1);
        if (setLocation == null)
            return null;
        var location = FindActiveLocation(component, actionId);
        if (location != null && setLocation.GetParameters()[0].ParameterType.IsInstanceOfType(location))
        {
            try
            {
                setLocation.Invoke(component, new[] { location });
                log.Line("TS fishingLocation=" + actionId);
            }
            catch (Exception ex)
            {
                log.Line("TS fishingLocationEx=" + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
            }
        }

        var recipes = FindActiveFishingRecipes(component, location, actionId);
        if (location == null && recipes.Count == 0)
            return null;
        if (recipes.Count == 0)
            return tryStart();
        foreach (var recipe in recipes)
        {
            InvokeOne(component, "SelectRecipe", recipe, log, "TS fishingRecipe");
            if (tryStart() || FishingDescribes(component, actionId))
                return true;
            InvokeOne(component, "StartFishingRecipe", recipe, log, "TS startFishing");
            if (tryStart() || FishingDescribes(component, actionId))
                return true;
        }

        return false;
    }

    static object? FindActiveLocation(object component, string actionId)
    {
        actionId = ActionAddress.Split(actionId).EntityId;
        object? locations;
        try
        {
            locations = component.GetType().GetProperty("Locations")?.GetValue(component);
        }
        catch (Exception)
        {
            return null;
        }

        foreach (var (key, item) in Entries(locations))
        {
            if (IdOf(key) == actionId || IdOf(item) == actionId || IdOf(Prop(item, "Location")) == actionId)
                return item;
        }

        return null;
    }

    static List<object> FindActiveFishingRecipes(object component, object? location, string actionId)
    {
        actionId = ActionAddress.Split(actionId).EntityId;
        var found = new List<object>();
        void Add(object? recipe)
        {
            if (recipe != null && !found.Contains(recipe))
                found.Add(recipe);
        }

        var locationIsTarget = location != null && (IdOf(location) == actionId || IdOf(Prop(location, "Location")) == actionId);
        if (location != null)
        {
            var selected = Prop(location, "SelectedRecipe");
            if (selected != null && (locationIsTarget || FishingRecipeMatches(selected, actionId)))
                Add(selected);
            foreach (var (_, item) in Entries(Prop(location, "Recipes")))
            {
                if (locationIsTarget || FishingRecipeMatches(item, actionId))
                    Add(item);
            }
        }

        foreach (var (key, item) in Entries(Prop(component, "Recipes")))
        {
            if (IdOf(key) == actionId || FishingRecipeMatches(item, actionId))
                Add(item);
        }

        return found;
    }

    static bool FishingDescribes(object component, string actionId)
    {
        actionId = ActionAddress.Split(actionId).EntityId;
        if (component.GetType().GetProperty("IsStarted")?.GetValue(component) is not true)
            return false;
        var description = component.GetType().GetProperty("CurrentDescription")?.GetValue(component);
        return IdOf(description) == actionId || IdOf(Prop(description, "Recipe")) == actionId;
    }

    static bool FishingRecipeMatches(object recipe, string actionId)
    {
        actionId = ActionAddress.Split(actionId).EntityId;
        if (IdOf(recipe) == actionId || IdOf(Prop(recipe, "Recipe")) == actionId || IdOf(Prop(recipe, "Location")) == actionId)
            return true;
        var activeLocation = Prop(recipe, "ActiveLocation");
        return IdOf(activeLocation) == actionId || IdOf(Prop(activeLocation, "Location")) == actionId;
    }

    static void InvokeOne(object target, string methodName, object arg, ModLog log, string label, bool includeNonPublic = false)
    {
        var flags = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        if (includeNonPublic)
            flags |= BindingFlags.NonPublic;
        System.Reflection.MethodInfo? method = null;
        for (var type = target.GetType(); method == null && type != null; type = type.BaseType)
        {
            method = type.GetMethods(flags)
                .FirstOrDefault(candidate => candidate.Name == methodName && candidate.GetParameters().Length == 1 && candidate.GetParameters()[0].ParameterType.IsInstanceOfType(arg));
        }
        if (method == null)
        {
            log.Line(label + "=no-method");
            return;
        }

        try
        {
            method.Invoke(target, new[] { arg });
            log.Line(label + "=" + (IdOf(arg) ?? IdOf(Prop(arg, "Recipe")) ?? arg.GetType().Name));
        }
        catch (Exception ex)
        {
            log.Line(label + "Ex=" + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
        }
    }

    static object? Prop(object? target, string name)
    {
        if (target == null)
            return null;
        try
        {
            return target.GetType().GetProperty(name)?.GetValue(target);
        }
        catch (Exception)
        {
            return null;
        }
    }

    static IEnumerable<(object? Key, object Item)> Entries(object? collection)
    {
        if (collection is not System.Collections.IEnumerable list || collection is string)
            yield break;
        foreach (var entry in list)
        {
            if (entry == null)
                continue;
            var keyProp = entry.GetType().GetProperty("Key");
            var valueProp = entry.GetType().GetProperty("Value");
            if (keyProp != null && valueProp != null)
            {
                var value = valueProp.GetValue(entry);
                if (value != null)
                    yield return (keyProp.GetValue(entry), value);
                continue;
            }

            yield return (null, entry);
        }
    }

    static bool StartGathering(object component, string actionId, ModLog log, Func<bool> tryStart)
    {
        foreach (var (propertyName, methodName) in new[] { ("Trees", "StartCuttingTree"), ("Rocks", "StartMiningRock") })
        {
            var target = FindGatheringTarget(component, propertyName, actionId);
            if (target == null)
                continue;
            var category = Prop(target, "Category");
            var selectedCategory = component.GetType().GetProperty("SelectedCategory");
            if (category != null && selectedCategory?.CanWrite == true && selectedCategory.PropertyType.IsInstanceOfType(category))
            {
                selectedCategory.SetValue(component, category);
                log.Line("TS category=" + (IdOf(category) ?? category.GetType().Name));
            }

            InvokeOne(component, propertyName == "Trees" ? "SelectTree" : "SelectRock", target, log, "TS reselect");
            InvokeOne(component, methodName, target, log, "TS " + methodName, includeNonPublic: true);
            log.Line("TS canStart=" + CanStart(component) + " selected=" + (IdOf(Prop(component, "SelectedTree") ?? Prop(component, "SelectedRock")) ?? "?") + " cutting=" + (IdOf(Prop(component, "CuttingTree") ?? Prop(component, "CurrentRock")) ?? "?"));
            if (tryStart() || FishingDescribes(component, actionId))
                return true;
        }

        return false;
    }

    static string CanStart(object component)
    {
        for (var type = component.GetType(); type != null; type = type.BaseType)
        {
            var method = type.GetMethod("CanStart", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
            if (method == null)
                continue;
            try
            {
                return method.Invoke(component, null)?.ToString() ?? "null";
            }
            catch (Exception ex)
            {
                return ex.GetType().Name;
            }
        }

        return "missing";
    }

    static void SelectGatheringTarget(object component, string actionId, ModLog log)
    {
        foreach (var (propertyName, methodName) in new[] { ("Trees", "SelectTree"), ("Rocks", "SelectRock") })
        {
            var target = FindGatheringTarget(component, propertyName, actionId);
            var select = component.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance);
            if (target == null || select == null || select.GetParameters().Length != 1)
                continue;
            if (!select.GetParameters()[0].ParameterType.IsInstanceOfType(target))
                continue;
            select.Invoke(component, new[] { target });
            log.Line("TS " + methodName + "=" + actionId);
        }
    }

    static bool HasGatheringTarget(object component, string actionId)
        => FindGatheringTarget(component, "Trees", actionId) != null || FindGatheringTarget(component, "Rocks", actionId) != null;

    static object? FindGatheringTarget(object component, string propertyName, string actionId)
    {
        actionId = ActionAddress.Split(actionId).EntityId;
        if (component.GetType().GetProperty(propertyName)?.GetValue(component) is not System.Collections.IEnumerable list || list is string)
            return null;
        foreach (var item in list)
        {
            if (item == null)
                continue;
            var target = item.GetType().GetProperty("Value")?.GetValue(item) ?? item;
            if (IdOf(target) == actionId || IdOf(target.GetType().GetProperty("Recipe")?.GetValue(target)) == actionId)
                return target;
        }

        return null;
    }

    static string? IdOf(object? value)
        => value?.GetType().GetProperty("Id")?.GetValue(value) as string;

    static bool SetBankFull(ModLog log)
    {
        var asm = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "GamesByMalcs.Melvor2");
        var manager = asm?.GetType("GamesByMalcs.Melvor2.Settings.LocalSettingsManager");
        var settings = manager?.GetProperty("Settings", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
        var gameSettings = settings?.GetType().GetProperty("Game")?.GetValue(settings);
        var property = gameSettings?.GetType().GetProperty("StopActionOnBankFull");
        if (property == null || !property.CanWrite)
        {
            log.Line("银行满对不上，失败");
            return false;
        }

        property.SetValue(gameSettings, true);
        return true;
    }

    static void WatchMet(object component, Action<bool> onMet)
    {
        var condition = component.GetType().GetProperty("StopCondition")?.GetValue(component);
        var met = condition?.GetType().GetEvent("Met");
        if (condition == null || met?.EventHandlerType == null)
            return;
        SubscribeBool(met, condition, onMet, "IsMet");
    }

    static void SubscribeBool(EventInfo ev, object target, Action<bool> onMet, string propertyName)
    {
        var invoke = ev.EventHandlerType!.GetMethod("Invoke")!;
        var parameters = invoke.GetParameters();
        var sender = System.Linq.Expressions.Expression.Parameter(parameters[0].ParameterType, "sender");
        var args = System.Linq.Expressions.Expression.Parameter(parameters[1].ParameterType, "args");
        var flag = System.Linq.Expressions.Expression.Property(args, propertyName);
        var call = System.Linq.Expressions.Expression.Call(System.Linq.Expressions.Expression.Constant(onMet), onMet.GetType().GetMethod("Invoke")!, flag);
        ev.AddEventHandler(target, System.Linq.Expressions.Expression.Lambda(ev.EventHandlerType, call, sender, args).Compile());
    }

    static object? MakeStopOption(object game, string actionId, StopSpec stop, ModLog log)
    {
        object? option = stop.Kind switch
        {
            StopKind.Quantity => MakeQuantityOption(game, stop, log),
            StopKind.Level => MakeLevelOption(game, stop),
            StopKind.CraftCount => MakeCraftCountOption(game, actionId, stop),
            StopKind.Exhaust => MakeExhaustOption(game, actionId, log),
            _ => null,
        };
        if (option == null)
            log.Line("停止条件对不上，失败");
        return option;
    }

    static object? MakeQuantityOption(object game, StopSpec stop, ModLog? log = null)
    {
        if (stop.ItemOrCurrencyId == null || stop.Amount == null)
            return null;
        var wallet = FindInventoryWallet(game, log);
        log?.Line("Q wallet=" + (wallet?.GetType().FullName ?? "null"));
        if (wallet == null)
            return null;
        var type = game.GetType().Assembly.GetType("GamesByMalcs.Melvor2.Components.Actions.StopOptions.OwnProductStopOption");
        log?.Line("Q type=" + (type?.FullName ?? "null"));
        var ctor = type?.GetConstructors().FirstOrDefault(c =>
        {
            var p = c.GetParameters();
            return p.Length == 3 && p[0].ParameterType.IsInstanceOfType(wallet);
        });
        log?.Line("Q ctor=" + (ctor == null ? "null" : string.Join(",", ctor.GetParameters().Select(x => x.ParameterType.Name))));
        if (ctor == null)
            return null;
        object? option;
        if (TryData(game, "GamesByMalcs.Melvor2.Data.Items.Item", stop.ItemOrCurrencyId, out var item))
        {
            log?.Line("Q item found=" + (item?.GetType().FullName ?? "null"));
            var items = Array.CreateInstance(item!.GetType(), 1);
            items.SetValue(item, 0);
            var currencies = Array.CreateInstance(game.GetType().Assembly.GetType("GamesByMalcs.Melvor2.Data.Currencies.Currency")!, 0);
            option = ctor.Invoke(new object?[] { wallet, items, currencies });
        }
        else if (TryData(game, "GamesByMalcs.Melvor2.Data.Currencies.Currency", stop.ItemOrCurrencyId, out var currency))
        {
            log?.Line("Q currency found=" + (currency?.GetType().FullName ?? "null"));
            var items = Array.CreateInstance(game.GetType().Assembly.GetType("GamesByMalcs.Melvor2.Data.Items.Item")!, 0);
            var currencies = Array.CreateInstance(currency!.GetType(), 1);
            currencies.SetValue(currency, 0);
            option = ctor.Invoke(new object?[] { wallet, items, currencies });
        }
        else
        {
            log?.Line("Q neither item nor currency for " + stop.ItemOrCurrencyId);
            return null;
        }

        var selected = option!.GetType().GetProperty("SelectedItemIndex");
        if (selected?.CanWrite == true)
            selected.SetValue(option, 0);
        var quantity = option.GetType().GetProperty("Quantity");
        if (quantity?.CanWrite != true)
            return null;
        SetWholeNumber(quantity, option, stop.Amount.Value);
        return option;
    }

    static object? MakeLevelOption(object game, StopSpec stop)
    {
        if (stop.SkillId == null || stop.Level == null)
            return null;
        var experience = FindExperience(game, stop.SkillId);
        if (experience == null)
            return null;
        var type = game.GetType().Assembly.GetType("GamesByMalcs.Melvor2.Components.ActionUntilX.LevelStopOption");
        var ctor = type?.GetConstructors().FirstOrDefault(c =>
        {
            var p = c.GetParameters();
            return p.Length == 1 && p[0].ParameterType.IsInstanceOfType(experience);
        });
        if (ctor == null)
            return null;
        var option = ctor.Invoke(new object?[] { experience });
        var level = option!.GetType().GetProperty("Level");
        if (level?.CanWrite != true)
            return null;
        level.SetValue(option, stop.Level.Value);
        return option;
    }

    static object? MakeCraftCountOption(object game, string actionId, StopSpec stop)
    {
        if (stop.Count == null)
            return null;
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null)
                continue;
            var component = FindActionComponent(entity, actionId);
            if (component == null)
                continue;
            var recipe = FindRecipe(component, actionId);
            if (recipe == null)
                continue;
            var optionType = FindRecipeStopOptionType(component, recipe);
            var ctor = optionType?.GetConstructors().FirstOrDefault(c =>
            {
                var p = c.GetParameters();
                return p.Length == 2 && p[0].ParameterType.IsInstanceOfType(component) && p[1].ParameterType.IsInstanceOfType(recipe);
            });
            if (ctor == null)
                continue;
            var option = ctor.Invoke(new object?[] { component, recipe });
            var count = option!.GetType().GetProperty("Count");
            if (count?.CanWrite != true)
                return null;
            count.SetValue(option, stop.Count.Value);
            return option;
        }

        return null;
    }

    static object? MakeExhaustOption(object game, string actionId, ModLog log)
    {
        object? wallet = null;
        var items = new List<object>();
        var currencies = new List<object>();
        var found = false;
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null)
                continue;
            var component = FindActionComponent(entity, actionId);
            if (component == null)
                continue;
            if (ImplementsInterface(component, "IInventoryWalletComponent"))
                wallet = component;
            var recipe = FindRecipe(component, actionId);
            if (recipe == null)
                continue;
            var ingredients = recipe.GetType().GetProperty("Ingredients")?.GetValue(recipe);
            if (ingredients != null)
            {
                if (ingredients.GetType().GetProperty("Items")?.GetValue(ingredients) is System.Collections.IEnumerable itemList)
                {
                    foreach (var iq in itemList)
                    {
                        if (iq == null)
                            continue;
                        var item = iq.GetType().GetProperty("Item")?.GetValue(iq);
                        if (item == null)
                            continue;
                        items.Add(item);
                        found = true;
                        log.Line("E item=" + (item.GetType().GetProperty("Id")?.GetValue(item) as string ?? "?"));
                    }
                }

                if (ingredients.GetType().GetProperty("Currencies")?.GetValue(ingredients) is System.Collections.IEnumerable currencyList)
                {
                    foreach (var cq in currencyList)
                    {
                        if (cq == null)
                            continue;
                        var currency = cq.GetType().GetProperty("Currency")?.GetValue(cq);
                        if (currency == null)
                            continue;
                        currencies.Add(currency);
                        found = true;
                        log.Line("E currency=" + (currency.GetType().GetProperty("Id")?.GetValue(currency) as string ?? "?"));
                    }
                }
            }

            break;
        }

        if (!found && TryData(game, "GamesByMalcs.Melvor2.Data.Items.Item", actionId, out var fallbackItem) && fallbackItem != null)
        {
            items.Add(fallbackItem);
            found = true;
            log.Line("E fallback item=" + actionId);
        }

        log.Line("E wallet=" + (wallet?.GetType().FullName ?? "null"));
        if (wallet == null || !found || items.Count == 0)
        {
            log.Line("E 读不出配方输入，失败");
            return null;
        }

        var type = game.GetType().Assembly.GetType("GamesByMalcs.Melvor2.Components.Actions.StopOptions.IngredientsRemainingStopOption");
        log.Line("E type=" + (type?.FullName ?? "null"));
        var ctor = type?.GetConstructors().FirstOrDefault(c =>
        {
            var p = c.GetParameters();
            return p.Length == 3 && p[0].ParameterType.IsInstanceOfType(wallet);
        });
        log.Line("E ctor=" + (ctor == null ? "null" : string.Join(",", ctor.GetParameters().Select(x => x.ParameterType.Name))));
        if (ctor == null)
            return null;
        var itemArray = Array.CreateInstance(items[0].GetType(), items.Count);
        for (var i = 0; i < items.Count; i++)
            itemArray.SetValue(items[i], i);
        var currencyType = currencies.Count > 0 ? currencies[0].GetType() : game.GetType().Assembly.GetType("GamesByMalcs.Melvor2.Data.Currencies.Currency");
        if (currencyType == null)
            return null;
        var currencyArray = Array.CreateInstance(currencyType, currencies.Count);
        for (var i = 0; i < currencies.Count; i++)
            currencyArray.SetValue(currencies[i], i);
        object? option;
        try
        {
            option = ctor.Invoke(new object?[] { wallet, itemArray, currencyArray });
        }
        catch (Exception ex)
        {
            log.Line("E ctor " + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
            return null;
        }

        try
        {
            var selected = option!.GetType().GetProperty("SelectedItemIndex");
            if (selected?.CanWrite == true)
                selected.SetValue(option, 0);
            var quantity = option.GetType().GetProperty("Quantity");
            if (quantity?.CanWrite == true)
                SetWholeNumber(quantity, option, 0);
        }
        catch (Exception ex)
        {
            log.Line("E quantity " + ex.GetType().Name + " " + (ex.InnerException?.Message ?? ex.Message));
        }

        return option;
    }

    static void SetWholeNumber(System.Reflection.PropertyInfo property, object target, long value)
    {
        if (property.PropertyType == typeof(long))
            property.SetValue(target, value);
        else
            property.SetValue(target, (int)value);
    }

    static object? FindRecipe(object component, string actionId)
    {
        actionId = ActionAddress.Split(actionId).EntityId;
        var config = component.GetType().GetProperty("Config")?.GetValue(component);
        if (config == null)
            return null;
        foreach (var property in config.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.GetIndexParameters().Length > 0 || !property.Name.Contains("Recipe", StringComparison.Ordinal))
                continue;
            object? value;
            try
            {
                value = property.GetValue(config);
            }
            catch (Exception)
            {
                continue;
            }

            if (value is not System.Collections.IEnumerable list || list is string)
                continue;
            foreach (var recipe in list)
            {
                if (recipe != null && recipe.GetType().GetProperty("Id")?.GetValue(recipe) as string == actionId)
                    return recipe;
            }
        }

        return null;
    }

    static Type? FindRecipeStopOptionType(object component, object recipe)
    {
        foreach (var type in component.GetType().Assembly.GetTypes())
        {
            if (type.Name is not ("RecipeCreationsStopOption" or "RecipeCooksStopOption") || type.IsAbstract)
                continue;
            if (type.GetConstructors().Any(c =>
            {
                var p = c.GetParameters();
                return p.Length == 2 && p[0].ParameterType.IsInstanceOfType(component) && p[1].ParameterType.IsInstanceOfType(recipe);
            }))
                return type;
        }

        return null;
    }

    static object? FindUntil(object game, string actionId, ModLog? log = null)
    {
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null)
                continue;
            var eid = entity.GetType().GetProperty("Id")?.GetValue(entity) as string ?? "?";
            if (eid.Contains("Cooking", StringComparison.Ordinal) || eid.Contains("Crafting", StringComparison.Ordinal) || eid.Contains("Mining", StringComparison.Ordinal))
            {
                if (entity.GetType().GetProperty("Components")?.GetValue(entity) is System.Collections.IDictionary comps)
                {
                    foreach (var value in comps.Values)
                    {
                        if (value == null)
                            continue;
                        var hasSSC = value.GetType().GetMethod("SetStopCondition", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null;
                        var hasSSFO = value.GetType().GetMethod("SetStopFromOption", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null;
                        var hasSSO = value.GetType().GetMethod("set_SelectedStopOption", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null;
                        log?.Line("U " + eid + " comp=" + value.GetType().Name + " SSC=" + hasSSC + " SSFO=" + hasSSFO + " SSO=" + hasSSO);
                    }
                }
            }
            var hit = ComponentWith(entity, "SetStopFromOption");
            if (hit != null)
                log?.Line("U entity " + eid + " comp=" + hit.GetType().Name + " match=" + EntityMatches(entity, actionId));
            if (hit != null && EntityMatches(entity, actionId))
                return hit;
        }

        return null;
    }

    static object? FindExperience(object game, string skillId)
    {
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null || entity.GetType().GetProperty("Id")?.GetValue(entity) as string != skillId)
                continue;
            var components = entity.GetType().GetProperty("Components")?.GetValue(entity) as System.Collections.IDictionary;
            if (components == null)
                continue;
            foreach (var value in components.Values)
            {
                if (value != null && value.GetType().Name.Contains("Experience", StringComparison.Ordinal))
                    return value;
            }
        }

        return null;
    }

    static object? FindInventoryWallet(object game, ModLog? log = null)
    {
        var count = 0;
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null)
                continue;
            count++;
            var id = entity.GetType().GetProperty("Id")?.GetValue(entity) as string ?? "";
            if (count <= 40 || id.Contains("Bank", StringComparison.Ordinal))
                log?.Line("W entity " + count + " id=" + id + " type=" + entity.GetType().Name);
            if (!id.Contains("Bank", StringComparison.Ordinal))
                continue;
            var comps = entity.GetType().GetProperty("Components")?.GetValue(entity);
            log?.Line("W bank comps type=" + (comps?.GetType().FullName ?? "null"));
            if (comps is not System.Collections.IDictionary components)
                continue;
            foreach (var value in components.Values)
            {
                if (value == null)
                    continue;
                var ifaces = string.Join(",", value.GetType().GetInterfaces().Select(i => i.Name));
                log?.Line("W bank comp " + value.GetType().Name + " ifaces=" + ifaces);
                if (ImplementsInterface(value, "IInventoryWalletComponent"))
                    return value;
            }
        }

        return null;
    }

    static bool ImplementsInterface(object value, string interfaceName)
    {
        foreach (var iface in value.GetType().GetInterfaces())
        {
            if (iface.Name == interfaceName)
                return true;
        }

        return false;
    }

    internal static void LogProducts(object game, string actionId, string when, ModLog log)
    {
        var wallet = FindInventoryWallet(game);
        foreach (var id in ProductIds(game, actionId))
        {
            if (wallet == null || !TryData(game, "GamesByMalcs.Melvor2.Data.Items.Item", id, out var item) || item == null)
            {
                log.Line(when + " " + id + "=?");
                continue;
            }
            long? qty = null;
            foreach (var method in wallet.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (method.Name != "GetQuantity")
                    continue;
                var parameters = method.GetParameters();
                if (parameters.Length != 1 || !parameters[0].ParameterType.IsInstanceOfType(item))
                    continue;
                try
                {
                    qty = method.Invoke(wallet, new[] { item }) switch
                    {
                        byte n => n,
                        short n => n,
                        int n => n,
                        long n => n,
                        _ => null,
                    };
                }
                catch (Exception)
                {
                    qty = null;
                }
                break;
            }
            log.Line(when + " " + id + "=" + (qty?.ToString() ?? "?"));
        }
    }

    static IEnumerable<string> ProductIds(object game, string actionId)
    {
        foreach (var entity in EnumerateEntities(game))
        {
            if (entity == null)
                continue;
            var component = FindActionComponent(entity, actionId);
            if (component == null)
                continue;
            var recipe = FindRecipe(component, actionId);
            if (recipe == null)
                yield break;
            var single = recipe.GetType().GetProperty("Product")?.GetValue(recipe);
            var singleItem = single?.GetType().GetProperty("Item")?.GetValue(single);
            var singleId = singleItem?.GetType().GetProperty("Id")?.GetValue(singleItem) as string;
            if (!string.IsNullOrEmpty(singleId))
                yield return singleId;
            if (recipe.GetType().GetProperty("Products")?.GetValue(recipe) is System.Collections.IEnumerable products && products is not string)
            {
                foreach (var entry in products)
                {
                    var item = entry?.GetType().GetProperty("Item")?.GetValue(entry);
                    var id = item?.GetType().GetProperty("Id")?.GetValue(item) as string;
                    if (!string.IsNullOrEmpty(id))
                        yield return id;
                }
            }
            yield break;
        }
    }

    static bool TryData(object game, string typeName, string id, out object? value)
    {
        value = null;
        var data = game.GetType().GetProperty("Data")?.GetValue(game);
        var type = game.GetType().Assembly.GetType(typeName);
        if (data == null || type == null)
            return false;
        var method = data.GetType().GetMethods().FirstOrDefault(m => m.Name == "TryGetObject" && m.IsGenericMethodDefinition && m.GetParameters().Length == 2);
        if (method == null)
            return false;
        var args = new object?[] { id, null };
        var ok = method.MakeGenericMethod(type).Invoke(data, args) is true;
        value = args[1];
        return ok && value != null;
    }

    static IEnumerable<object?> EnumerateEntities(object game)
    {
        var entities = game.GetType().GetProperty("Entities")?.GetValue(game);
        var all = entities?.GetType().GetMethod("GetAllObjects")?.Invoke(entities, null) as System.Collections.IEnumerable;
        if (all == null)
            yield break;
        foreach (var entity in all)
            yield return entity;
    }

    static object? ComponentWith(object entity, string methodName)
    {
        if (entity.GetType().GetProperty("Components")?.GetValue(entity) is not System.Collections.IDictionary components)
            return null;
        foreach (var value in components.Values)
        {
            if (value?.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null)
                return value;
        }

        return null;
    }

    static bool EntityMatches(object entity, string actionId)
    {
        var wanted = ActionAddress.Split(actionId);
        var eid = entity.GetType().GetProperty("Id")?.GetValue(entity) as string;
        if (wanted.SkillId.Length > 0 && eid != wanted.SkillId)
            return false;
        if (eid == wanted.EntityId)
            return true;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var leaves = new List<CatalogNode>();
        LiveWorld.CollectLeaves(entity, 0, leaves, seen);
        return leaves.Any(entry => entry.Id == wanted.EntityId);
    }
}

public static class StartGate
{
    public static bool MissingMaterials(bool? canMake, bool gatheringTarget)
        => canMake == false && !gatheringTarget;

    public static bool RecipeUnavailable(bool? canMake, bool? requirementsMet, bool gatheringTarget)
        => !gatheringTarget && (canMake == false || requirementsMet == false);
}
