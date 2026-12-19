using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public class RecipePlanTests
{
    static RecipeDef Recipe(string id, string skill, string name, string product, int batch, params (string Item, string ItemName, int Qty)[] inputs)
        => new()
        {
            Id = id,
            ActionId = id,
            SkillId = skill,
            SkillName = skill,
            Name = name,
            SourceName = name,
            Fixed = true,
            ProductId = product,
            ProductName = product,
            Batch = batch,
            Inputs = inputs.Select(input => new RecipeCost { ItemId = input.Item, Name = input.ItemName, Quantity = input.Qty }).ToList(),
        };

    static List<RecipeDef> ArrowChain() =>
    [
        Recipe("MelvorBase:NormalTree", "MelvorBase:Woodcutting", "普通树", "MelvorBase:NormalLog", 1),
        Recipe("MelvorBase:ArrowShaft", "MelvorBase:Fletching", "箭杆", "MelvorBase:ArrowShaft", 20, ("MelvorBase:NormalLog", "普通原木", 1)),
    ];

    static RecipeDef Unfixed(string id, string skill, string name, string product)
    {
        var recipe = Recipe(id, skill, name, product, 1);
        recipe.Fixed = false;
        return recipe;
    }

    static RecipeDef Addressed(string entityId, string skill, string name, string product, int batch, bool fixedYield, params (string Item, string ItemName, int Qty)[] inputs)
    {
        var recipe = Recipe(entityId, skill, name, product, batch, inputs);
        recipe.Fixed = fixedYield;
        recipe.ActionId = ActionAddress.Join(skill, entityId);
        return recipe;
    }

    static List<RecipeDef> GemBolts(string gem)
    {
        var entity = "MelvorBase:" + gem;
        var uncut = "MelvorBase:Uncut" + gem;
        return
        [
            Addressed(entity, "MelvorBase:Mining", gem + " Vein", uncut, 1, false),
            Addressed(entity, "MelvorBase:Crafting", gem, entity, 1, true, (uncut, "未加工", 1)),
            Addressed("MelvorBase:HeadlessBolts", "MelvorBase:Smithing", "无头弩箭", "MelvorBase:HeadlessBolts", 15, true),
            Addressed("MelvorBase:HeadlessBoltPack", "MelvorBase:Smithing", "无头弩箭包", "MelvorBase:HeadlessBolts", 1, true),
            Addressed("MelvorBase:" + gem + "Bolts", "MelvorBase:Fletching", gem + " Bolts", "MelvorBase:" + gem + "Bolts", 3, true,
                (entity, gem, 1), ("MelvorBase:HeadlessBolts", "无头弩箭", 3)),
        ];
    }

    static int CountOf(ExpandResult result, string actionId)
        => result.Tasks.Single(task => task.ActionId == actionId).Count;

    static PlannedTask BankOf(ExpandResult result, string actionId)
    {
        var task = result.Tasks.Single(task => task.ActionId == actionId);
        Assert.Equal(StopKind.Quantity, task.Kind);
        return task;
    }

    static int IndexOf(ExpandResult result, string actionId)
        => result.Tasks.FindIndex(task => task.ActionId == actionId);

    [Fact]
    public void ArrowShaft25_RoundsUp_AndChopsFirst()
    {
        var result = RecipeExpand.Expand(ArrowChain(), "MelvorBase:ArrowShaft", 25);
        Assert.True(result.Ok);
        Assert.Empty(result.Bring);
        Assert.Equal(2, CountOf(result, "MelvorBase:ArrowShaft"));
        Assert.Equal(2, CountOf(result, "MelvorBase:NormalTree"));
        Assert.True(IndexOf(result, "MelvorBase:NormalTree") < IndexOf(result, "MelvorBase:ArrowShaft"));
    }

    [Fact]
    public void IronArrows5_MinesOreBeforeTheBar_AndStillBringsFeathers()
    {
        var book = new List<RecipeDef>
        {
            Recipe("MelvorBase:NormalTree", "MelvorBase:Woodcutting", "普通树", "MelvorBase:NormalLog", 1),
            Recipe("MelvorBase:ArrowShaft", "MelvorBase:Fletching", "箭杆", "MelvorBase:ArrowShaft", 20, ("MelvorBase:NormalLog", "普通原木", 1)),
            Recipe("MelvorBase:HeadlessArrows", "MelvorBase:Fletching", "无头箭", "MelvorBase:HeadlessArrows", 10,
                ("MelvorBase:ArrowShaft", "箭杆", 10), ("MelvorBase:Feathers", "羽毛", 1)),
            Unfixed("MelvorBase:IronOre", "MelvorBase:Mining", "铁矿", "MelvorBase:IronOre"),
            Recipe("MelvorBase:IronBar", "MelvorBase:Smithing", "铁条", "MelvorBase:IronBar", 1, ("MelvorBase:IronOre", "铁矿", 1)),
            Recipe("MelvorBase:IronArrowtips", "MelvorBase:Smithing", "铁制箭头", "MelvorBase:IronArrowtips", 10, ("MelvorBase:IronBar", "铁条", 1)),
            Recipe("MelvorBase:IronArrows", "MelvorBase:Fletching", "铁制箭矢", "MelvorBase:IronArrows", 4,
                ("MelvorBase:IronArrowtips", "铁制箭头", 4), ("MelvorBase:HeadlessArrows", "无头箭", 4)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:IronArrows", 5);
        Assert.True(result.Ok);
        Assert.Equal(2, CountOf(result, "MelvorBase:IronArrows"));
        Assert.Equal(1, CountOf(result, "MelvorBase:NormalTree"));
        Assert.Equal(1, CountOf(result, "MelvorBase:ArrowShaft"));
        Assert.Equal(1, CountOf(result, "MelvorBase:IronBar"));
        Assert.Equal(1, CountOf(result, "MelvorBase:IronArrowtips"));
        Assert.Equal(1, CountOf(result, "MelvorBase:HeadlessArrows"));
        var ore = BankOf(result, "MelvorBase:IronOre");
        Assert.Equal("MelvorBase:IronOre", ore.ItemId);
        Assert.Equal(1, ore.Amount);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId == "MelvorBase:Feathers");
        Assert.Contains(result.Bring, item => item.Name == "羽毛" && item.Quantity == 1);
        Assert.DoesNotContain(result.Bring, item => item.Name == "铁矿");
        Assert.True(IndexOf(result, "MelvorBase:IronOre") < IndexOf(result, "MelvorBase:IronBar"));
        Assert.True(IndexOf(result, "MelvorBase:NormalTree") < IndexOf(result, "MelvorBase:ArrowShaft"));
        Assert.True(IndexOf(result, "MelvorBase:ArrowShaft") < IndexOf(result, "MelvorBase:HeadlessArrows"));
        Assert.True(IndexOf(result, "MelvorBase:IronBar") < IndexOf(result, "MelvorBase:IronArrowtips"));
        Assert.True(IndexOf(result, "MelvorBase:HeadlessArrows") < IndexOf(result, "MelvorBase:IronArrows"));
        Assert.True(IndexOf(result, "MelvorBase:IronArrowtips") < IndexOf(result, "MelvorBase:IronArrows"));
    }

    [Fact]
    public void SameOre_IsOneBankTarget_WithTheSum()
    {
        var book = new List<RecipeDef>
        {
            Unfixed("MelvorBase:IronOre", "MelvorBase:Mining", "铁矿", "MelvorBase:IronOre"),
            Recipe("MelvorBase:A", "MelvorBase:Smithing", "甲", "MelvorBase:A", 1, ("MelvorBase:IronOre", "铁矿", 2)),
            Recipe("MelvorBase:B", "MelvorBase:Smithing", "乙", "MelvorBase:B", 1, ("MelvorBase:IronOre", "铁矿", 3)),
            Recipe("MelvorBase:Pack", "MelvorBase:Smithing", "一套", "MelvorBase:Pack", 1,
                ("MelvorBase:A", "甲", 1), ("MelvorBase:B", "乙", 1)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Pack", 1);
        Assert.Equal(1, result.Tasks.Count(task => task.ActionId == "MelvorBase:IronOre"));
        Assert.Equal(5, BankOf(result, "MelvorBase:IronOre").Amount);
        Assert.True(IndexOf(result, "MelvorBase:IronOre") < IndexOf(result, "MelvorBase:A"));
        Assert.True(IndexOf(result, "MelvorBase:IronOre") < IndexOf(result, "MelvorBase:B"));
    }

    [Fact]
    public void ExtraUnfixedLog_DoesNotReplaceTheTree()
    {
        var book = ArrowChain();
        book.Add(Unfixed("MelvorBase:Chamomile", "MelvorBase:Farming", "洋甘菊", "MelvorBase:NormalLog"));
        var result = RecipeExpand.Expand(book, "MelvorBase:ArrowShaft", 25);
        Assert.True(result.Ok);
        Assert.Equal(2, CountOf(result, "MelvorBase:NormalTree"));
        Assert.Equal(StopKind.CraftCount, result.Tasks.Single(task => task.ActionId == "MelvorBase:NormalTree").Kind);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId == "MelvorBase:Chamomile");
        Assert.Empty(result.Bring);
    }

    [Fact]
    public void Coal_MinesTheNamedVein_NotDenseCoal()
    {
        var book = new List<RecipeDef>
        {
            Unfixed("MelvorBase:Coal", "MelvorBase:Mining", "煤炭", "MelvorBase:Coal"),
            Unfixed("MelvorBase:DenseCoal", "MelvorBase:Mining", "密集煤矿", "MelvorBase:Coal"),
            Recipe("MelvorBase:SteelBar", "MelvorBase:Smithing", "钢条", "MelvorBase:SteelBar", 1, ("MelvorBase:Coal", "煤炭", 4)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:SteelBar", 1);
        Assert.True(result.Ok);
        Assert.Equal(4, BankOf(result, "MelvorBase:Coal").Amount);
        Assert.Equal("MelvorBase:Coal", BankOf(result, "MelvorBase:Coal").ItemId);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId == "MelvorBase:DenseCoal");
        Assert.DoesNotContain(result.Bring, item => item.Name == "煤炭");
        Assert.True(IndexOf(result, "MelvorBase:Coal") < IndexOf(result, "MelvorBase:SteelBar"));
    }

    [Fact]
    public void Stone_WithThreeVeins_IsBrought()
    {
        var book = new List<RecipeDef>
        {
            Unfixed("MelvorBase:Stone", "MelvorBase:Mining", "石头", "MelvorBase:Stone"),
            Unfixed("MelvorBase:IcyDoorway", "MelvorBase:Mining", "寒冰之门", "MelvorBase:Stone"),
            Unfixed("MelvorBase:StoneDebris", "MelvorBase:Mining", "碎石堆", "MelvorBase:Stone"),
            Recipe("MelvorBase:Wall", "MelvorBase:Crafting", "墙", "MelvorBase:Wall", 1, ("MelvorBase:Stone", "石头", 6)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Wall", 1);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId is "MelvorBase:Stone" or "MelvorBase:IcyDoorway" or "MelvorBase:StoneDebris");
        Assert.Contains(result.Bring, item => item.Name == "石头" && item.Quantity == 6);
    }

    [Fact]
    public void BankGather_BringsItsOwnInputsOnce_WithoutExpandingThem()
    {
        var ore = Unfixed("MelvorBase:IronOre", "MelvorBase:Mining", "铁矿", "MelvorBase:IronOre");
        ore.Inputs.Add(new RecipeCost { ItemId = "MelvorBase:Pick", Name = "镐", Quantity = 1 });
        ore.Currencies.Add(new RecipeCost { ItemId = "MelvorBase:GoldPieces", Name = "金币", Quantity = 2 });
        var book = new List<RecipeDef>
        {
            ore,
            Recipe("MelvorBase:IronBar", "MelvorBase:Smithing", "铁条", "MelvorBase:IronBar", 1, ("MelvorBase:IronOre", "铁矿", 5)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:IronBar", 1);
        Assert.Equal(5, BankOf(result, "MelvorBase:IronOre").Amount);
        Assert.Contains(result.Bring, item => item.Name == "镐" && item.Quantity == 1);
        Assert.Contains(result.Bring, item => item.Name == "金币" && item.Quantity == 2);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId == "MelvorBase:Pick");
    }

    [Fact]
    public void BankTarget_PastIntMax_FailsTheWholeExpand()
    {
        var book = new List<RecipeDef>
        {
            Unfixed("MelvorBase:IronOre", "MelvorBase:Mining", "铁矿", "MelvorBase:IronOre"),
            Recipe("MelvorBase:IronBar", "MelvorBase:Smithing", "铁条", "MelvorBase:IronBar", 1, ("MelvorBase:IronOre", "铁矿", int.MaxValue)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:IronBar", 2);
        Assert.False(result.Ok);
        Assert.Empty(result.Tasks);
    }

    [Fact]
    public void SameLog_IsOneTask_WithTheSum()
    {
        var book = new List<RecipeDef>
        {
            Recipe("MelvorBase:NormalTree", "MelvorBase:Woodcutting", "普通树", "MelvorBase:NormalLog", 1),
            Recipe("MelvorBase:Shaft", "MelvorBase:Fletching", "箭杆", "MelvorBase:Shaft", 1, ("MelvorBase:NormalLog", "普通原木", 2)),
            Recipe("MelvorBase:Bow", "MelvorBase:Fletching", "弓", "MelvorBase:Bow", 1, ("MelvorBase:NormalLog", "普通原木", 3)),
            Recipe("MelvorBase:Pack", "MelvorBase:Fletching", "一套", "MelvorBase:Pack", 1,
                ("MelvorBase:Shaft", "箭杆", 1), ("MelvorBase:Bow", "弓", 1)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Pack", 1);
        Assert.Equal(1, result.Tasks.Count(task => task.ActionId == "MelvorBase:NormalTree"));
        Assert.Equal(5, CountOf(result, "MelvorBase:NormalTree"));
    }

    [Fact]
    public void Expand_DoesNotTakeABankArgument()
    {
        var again = RecipeExpand.Expand(ArrowChain(), "MelvorBase:ArrowShaft", 25);
        Assert.Equal(2, CountOf(again, "MelvorBase:NormalTree"));
    }

    [Fact]
    public void TwoFixedWays_AreBroughtInsteadOfChosen()
    {
        var book = new List<RecipeDef>
        {
            Recipe("MelvorBase:TreeA", "MelvorBase:Woodcutting", "树甲", "MelvorBase:Log", 1),
            Recipe("MelvorBase:TreeB", "MelvorBase:Woodcutting", "树乙", "MelvorBase:Log", 1),
            Recipe("MelvorBase:Chest", "MelvorBase:Crafting", "箱子", "MelvorBase:Chest", 1, ("MelvorBase:Log", "木头", 4)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Chest", 1);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId is "MelvorBase:TreeA" or "MelvorBase:TreeB");
        Assert.Contains(result.Bring, item => item.Name == "木头" && item.Quantity == 4);
    }

    [Fact]
    public void Currency_IsBrought()
    {
        var recipe = Recipe("MelvorBase:Spell", "MelvorBase:Runecrafting", "符文", "MelvorBase:Spell", 1);
        recipe.Currencies.Add(new RecipeCost { ItemId = "MelvorBase:GoldPieces", Name = "金币", Quantity = 5 });
        var result = RecipeExpand.Expand(new[] { recipe }, recipe.Id, 3);
        Assert.Contains(result.Bring, item => item.Name == "金币" && item.Quantity == 15);
        Assert.Single(result.Tasks);
    }

    [Fact]
    public void Cycle_IsBrought()
    {
        var book = new List<RecipeDef>
        {
            Recipe("MelvorBase:A", "MelvorBase:Crafting", "甲", "MelvorBase:ItemA", 1, ("MelvorBase:ItemB", "乙", 1)),
            Recipe("MelvorBase:B", "MelvorBase:Crafting", "乙", "MelvorBase:ItemB", 1, ("MelvorBase:ItemA", "甲", 1)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:A", 1);
        Assert.Contains(result.Bring, item => item.Name == "甲" && item.Quantity == 1);
        Assert.Contains(result.Tasks, task => task.ActionId == "MelvorBase:B");
    }

    [Fact]
    public void UnfixedRecipe_CannotBeExpanded()
    {
        var ore = Recipe("MelvorBase:IronOre", "MelvorBase:Mining", "铁矿", "MelvorBase:IronOre", 1);
        ore.Fixed = false;
        var result = RecipeExpand.Expand(new[] { ore }, ore.Id, 5);
        Assert.False(result.Ok);
        Assert.Equal("不能按个数排", result.Error);
        Assert.Empty(result.Tasks);
    }

    [Fact]
    public void BadCounts_DoNotProduceTasks()
    {
        Assert.False(RecipeCounts.TryParse("", out _));
        Assert.False(RecipeCounts.TryParse("0", out _));
        Assert.False(RecipeCounts.TryParse("-3", out _));
        Assert.False(RecipeCounts.TryParse("1.5", out _));
        var plan = new QueuePlan { Started = true, Index = 1, Items = { new PlanItem { ActionId = "keep" } } };
        var edited = BuiltinApply.TryApply(plan, new[] { CatalogNode.Leaf("keep", "留着") }, "0", ExpandResult.Fail("个数不合法"));
        Assert.False(edited.Ok);
        Assert.Null(edited.Plan);
        Assert.Single(plan.Items);
        Assert.Equal(1, plan.Index);
    }

    [Fact]
    public void MissingCatalogAction_AddsNothing()
    {
        var plan = new QueuePlan
        {
            Started = true,
            Index = 1,
            Paused = true,
            Items = { new PlanItem { ActionId = "keep", Stop = new StopSpec { Kind = StopKind.Forever } } },
        };
        var expanded = RecipeExpand.Expand(ArrowChain(), "MelvorBase:ArrowShaft", 25);
        var catalog = new[] { CatalogNode.Leaf("MelvorBase:ArrowShaft", "箭杆") };
        var edited = BuiltinApply.TryApply(plan, catalog, "25", expanded);
        Assert.False(edited.Ok);
        Assert.Null(edited.Plan);
        Assert.Single(plan.Items);
        Assert.True(plan.Paused);
        Assert.Equal(1, plan.Index);
    }

    [Fact]
    public void Apply_AppendsWithoutTouchingTheCurrentTask()
    {
        var plan = new QueuePlan
        {
            Started = true,
            Index = 1,
            Paused = false,
            Items =
            {
                new PlanItem { ActionId = "old-a" },
                new PlanItem { ActionId = "old-b" },
            },
        };
        var expanded = RecipeExpand.Expand(ArrowChain(), "MelvorBase:ArrowShaft", 25);
        var catalog = ArrowChain().Select(recipe => CatalogNode.Leaf(recipe.ActionId, recipe.Name)).ToList();
        var edited = BuiltinApply.TryApply(plan, catalog, "25", expanded);
        Assert.True(edited.Ok);
        Assert.Equal(1, edited.Plan!.Index);
        Assert.False(edited.Plan.Paused);
        Assert.True(edited.Plan.Started);
        Assert.Equal("old-a", edited.Plan.Items[0].ActionId);
        Assert.Equal("old-b", edited.Plan.Items[1].ActionId);
        Assert.Equal(StopKind.CraftCount, edited.Plan.Items[2].Stop.Kind);
        Assert.Equal(4, edited.Plan.Items.Count);
    }

    [Fact]
    public void Apply_WritesBankQuantityForOre_AndCraftCountForTheBar()
    {
        var book = new List<RecipeDef>
        {
            Unfixed("MelvorBase:IronOre", "MelvorBase:Mining", "铁矿", "MelvorBase:IronOre"),
            Recipe("MelvorBase:IronBar", "MelvorBase:Smithing", "铁条", "MelvorBase:IronBar", 1, ("MelvorBase:IronOre", "铁矿", 1)),
        };
        var plan = new QueuePlan
        {
            Started = true,
            Index = 0,
            Paused = true,
            Items = { new PlanItem { ActionId = "old", Stop = new StopSpec { Kind = StopKind.Forever } } },
        };
        var expanded = RecipeExpand.Expand(book, "MelvorBase:IronBar", 1);
        var catalog = book.Select(recipe => CatalogNode.Leaf(recipe.ActionId, recipe.Name)).ToList();
        var edited = BuiltinApply.TryApply(plan, catalog, "1", expanded);
        Assert.True(edited.Ok);
        Assert.Equal(0, edited.Plan!.Index);
        Assert.True(edited.Plan.Paused);
        Assert.Equal("old", edited.Plan.Items[0].ActionId);
        var ore = edited.Plan.Items[1];
        Assert.Equal("MelvorBase:IronOre", ore.ActionId);
        Assert.Equal(StopKind.Quantity, ore.Stop.Kind);
        Assert.Equal("MelvorBase:IronOre", ore.Stop.ItemOrCurrencyId);
        Assert.Equal(1, ore.Stop.Amount);
        Assert.Equal(StopKind.CraftCount, edited.Plan.Items[2].Stop.Kind);
        Assert.Equal(1, edited.Plan.Items[2].Stop.Count);
    }

    [Fact]
    public void Apply_RejectsABankTargetThatDoesNotFit()
    {
        var plan = new QueuePlan
        {
            Started = true,
            Index = 1,
            Items = { new PlanItem { ActionId = "keep" }, new PlanItem { ActionId = "stay" } },
        };
        var catalog = new[] { CatalogNode.Leaf("MelvorBase:IronOre", "铁矿") };
        foreach (var amount in new long[] { 0, -1, (long)int.MaxValue + 1 })
        {
            var expanded = ExpandResult.Done(
                new List<PlannedTask>
                {
                    new() { ActionId = "MelvorBase:IronOre", Kind = StopKind.Quantity, ItemId = "MelvorBase:IronOre", Amount = amount },
                },
                new List<BringItem>());
            var edited = BuiltinApply.TryApply(plan, catalog, "1", expanded);
            Assert.False(edited.Ok);
            Assert.Null(edited.Plan);
            Assert.Equal(2, plan.Items.Count);
            Assert.Equal(1, plan.Index);
        }
    }

    [Fact]
    public void NoCatalog_CannotApply()
    {
        var expanded = RecipeExpand.Expand(ArrowChain(), "MelvorBase:ArrowShaft", 25);
        var edited = BuiltinApply.TryApply(new QueuePlan(), null, "25", expanded);
        Assert.False(edited.Ok);
        Assert.Equal("游戏还没报出动作", edited.Error);
    }

    [Fact]
    public void Picker_GroupsFletchingAwayFromTrees_AndFallsBackToSourceName()
    {
        var book = ArrowChain();
        book[1].Name = "";
        book[1].SourceName = "Arrow Shaft";
        var fletching = BuiltinPicker.View(book, "MelvorBase:Fletching", "MelvorBase:ArrowShaft", "", true);
        Assert.Contains("Arrow Shaft", fletching.RecipeNames);
        Assert.DoesNotContain("普通树", fletching.RecipeNames);
        Assert.True(fletching.CountEnabled);
        Assert.False(fletching.ApplyEnabled);
        var mining = new RecipeDef
        {
            Id = "MelvorBase:IronOre",
            ActionId = "MelvorBase:IronOre",
            SkillId = "MelvorBase:Mining",
            SkillName = "采矿",
            Name = "铁矿",
            Fixed = false,
        };
        var ore = BuiltinPicker.View(book.Append(mining).ToList(), "MelvorBase:Mining", mining.Id, "5", true);
        Assert.False(ore.CountEnabled);
        Assert.Equal("不能按个数排", ore.Note);
        Assert.False(ore.ApplyEnabled);
    }

    [Fact]
    public void ShippedBook_MatchesTheCheckedGame()
    {
        var path = BookPath();
        var book = RecipeBook.Read(path);
        Assert.Equal("27079290", book.Build);
        var shaft = book.Recipes.Single(recipe => recipe.Id == "MelvorBase:ArrowShaft");
        Assert.Equal("弓匠", shaft.SkillName);
        Assert.Equal("箭杆", shaft.ShownName);
        Assert.True(shaft.Fixed);
        Assert.Equal(20, shaft.Batch);
        var arrows = book.Recipes.Single(recipe => recipe.Id == "MelvorBase:IronArrows");
        Assert.Equal("铁制箭矢", arrows.ShownName);
        Assert.Equal(4, arrows.Batch);
        var tree = book.Recipes.Single(recipe => recipe.Id == "MelvorBase:NormalTree");
        Assert.Equal("伐木", tree.SkillName);
        Assert.Equal("普通树", tree.ShownName);
        Assert.True(tree.Fixed);
        Assert.Equal(1, tree.Batch);
        Assert.Equal("MelvorBase:NormalLog", tree.ProductId);
        var ore = book.Recipes.Single(recipe => recipe.Id == "MelvorBase:IronOre");
        Assert.False(ore.Fixed);
        Assert.DoesNotContain(book.Recipes, recipe => recipe.Fixed && recipe.ProductId == "MelvorBase:Feathers");
        var view = BuiltinPicker.View(book.Recipes, shaft.SkillId, shaft.Id, "", true);
        Assert.Contains("箭杆", view.RecipeNames);
        Assert.DoesNotContain("普通树", view.RecipeNames);
    }

    static string BookPath()
    {
        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 8; i++)
        {
            var candidate = Path.Combine(dir, "MelvorQueueLauncher", "RecipeBook.json");
            if (File.Exists(candidate))
                return candidate;
            var parent = Path.GetDirectoryName(dir);
            if (string.IsNullOrEmpty(parent))
                break;
            dir = parent;
        }
        throw new FileNotFoundException("RecipeBook.json");
    }

    [Fact]
    public void Picker_ShowsBringNote_OnlyWhenSomethingMustBeSupplied()
    {
        var plain = BuiltinPicker.View(ArrowChain(), "MelvorBase:Fletching", "MelvorBase:ArrowShaft", "25", true);
        Assert.False(plain.NoteVisible);
        Assert.True(plain.ApplyEnabled);
        var withFeather = ArrowChain();
        withFeather[1].Inputs.Add(new RecipeCost { ItemId = "MelvorBase:Feathers", Name = "羽毛", Quantity = 1 });
        var noted = BuiltinPicker.View(withFeather, "MelvorBase:Fletching", "MelvorBase:ArrowShaft", "25", true);
        Assert.True(noted.NoteVisible);
        Assert.Contains("自备 羽毛", noted.Note);
    }

    [Fact]
    public void StopText_UsesTheChineseProductName_OrTheSourceName_OrTheId()
    {
        var ore = Unfixed("MelvorBase:IronOre", "MelvorBase:Mining", "铁矿石", "MelvorBase:IronOre");
        ore.ProductName = "铁矿石";
        var english = Unfixed("MelvorBase:IronOre", "MelvorBase:Mining", "", "MelvorBase:IronOre");
        english.Name = "";
        english.ProductName = "";
        english.SourceName = "Iron Ore";
        var stop = new StopSpec { Kind = StopKind.Quantity, ItemOrCurrencyId = "MelvorBase:IronOre", Amount = 1 };
        Assert.Equal("数量 铁矿石 1", BuiltinPicker.StopText(new[] { ore }, stop));
        Assert.DoesNotContain("MelvorBase:IronOre", BuiltinPicker.StopText(new[] { ore }, stop));
        Assert.Equal("数量 Iron Ore 1", BuiltinPicker.StopText(new[] { english }, stop));
        Assert.Equal(stop.Summary(), BuiltinPicker.StopText(Array.Empty<RecipeDef>(), stop));
    }

    [Fact]
    public void IronArrows_NoteListsFeathersOnly()
    {
        var book = new List<RecipeDef>
        {
            Recipe("MelvorBase:NormalTree", "MelvorBase:Woodcutting", "普通树", "MelvorBase:NormalLog", 1),
            Recipe("MelvorBase:ArrowShaft", "MelvorBase:Fletching", "箭杆", "MelvorBase:ArrowShaft", 20, ("MelvorBase:NormalLog", "普通原木", 1)),
            Recipe("MelvorBase:HeadlessArrows", "MelvorBase:Fletching", "无头箭", "MelvorBase:HeadlessArrows", 10,
                ("MelvorBase:ArrowShaft", "箭杆", 10), ("MelvorBase:Feathers", "羽毛", 1)),
            Unfixed("MelvorBase:IronOre", "MelvorBase:Mining", "铁矿", "MelvorBase:IronOre"),
            Recipe("MelvorBase:IronBar", "MelvorBase:Smithing", "铁条", "MelvorBase:IronBar", 1, ("MelvorBase:IronOre", "铁矿", 1)),
            Recipe("MelvorBase:IronArrowtips", "MelvorBase:Smithing", "铁制箭头", "MelvorBase:IronArrowtips", 10, ("MelvorBase:IronBar", "铁条", 1)),
            Recipe("MelvorBase:IronArrows", "MelvorBase:Fletching", "铁制箭矢", "MelvorBase:IronArrows", 4,
                ("MelvorBase:IronArrowtips", "铁制箭头", 4), ("MelvorBase:HeadlessArrows", "无头箭", 4)),
        };
        var view = BuiltinPicker.View(book, "MelvorBase:Fletching", "MelvorBase:IronArrows", "5", true);
        Assert.Equal("自备 羽毛 1", view.Note);
        Assert.DoesNotContain("铁矿", view.Note);
    }

    [Fact]
    public void BuiltinTree_KeepsArrowShaft_DropsTheTree_AndKeepsTheFishingSpot()
    {
        var catalog = new List<CatalogNode>
        {
            new()
            {
                Id = "MelvorBase:Woodcutting",
                Name = "伐木",
                Children = { new CatalogNode { Id = "MelvorBase:NormalTree", Name = "普通树", Level = 1 } },
            },
            new()
            {
                Id = "MelvorBase:Fletching",
                Name = "弓匠",
                Children = { new CatalogNode { Id = "MelvorBase:ArrowShaft", Name = "箭杆", Level = 5 } },
            },
            new()
            {
                Id = "MelvorBase:Fishing",
                Name = "钓鱼",
                Children =
                {
                    new CatalogNode
                    {
                        Id = "shallow",
                        Name = "浅滩",
                        Level = 1,
                        Children =
                        {
                            new CatalogNode { Id = "pond", Name = "浅水潭", Level = 1 },
                            new CatalogNode { Id = "other", Name = "别处", Level = 2 },
                        },
                    },
                    new CatalogNode
                    {
                        Id = "deep",
                        Name = "深海",
                        Level = 10,
                        Children = { new CatalogNode { Id = "abyss", Name = "深渊", Level = 10 } },
                    },
                },
            },
        };
        var tree = BuiltinTree.Filter(catalog, new[] { "MelvorBase:ArrowShaft", "pond" });
        Assert.DoesNotContain(tree, node => node.Name == "伐木");
        var fletching = tree.Single(node => node.Name == "弓匠");
        Assert.Equal("箭杆", fletching.Children.Single().Name);
        var fishing = tree.Single(node => node.Name == "钓鱼");
        var spot = fishing.Children.Single();
        Assert.Equal("浅滩", spot.Name);
        Assert.Equal("浅水潭", spot.Children.Single().Name);
    }

    [Fact]
    public void BuiltinTree_SortsByUnlockLevel_AndUsesTheLowestChildForASkill()
    {
        var catalog = new List<CatalogNode>
        {
            new()
            {
                Id = "late",
                Name = "晚",
                Children = { new CatalogNode { Id = "late-leaf", Name = "晚叶子", Level = 30 } },
            },
            new()
            {
                Id = "early",
                Name = "早",
                Children = { new CatalogNode { Id = "early-leaf", Name = "早叶子", Level = 5 } },
            },
            new()
            {
                Id = "none",
                Name = "无",
                Children = { new CatalogNode { Id = "none-leaf", Name = "无叶子" } },
            },
            new()
            {
                Id = "mixed",
                Name = "混",
                Level = 1,
                Children =
                {
                    new CatalogNode { Id = "high", Name = "高", Level = 20 },
                    new CatalogNode { Id = "low", Name = "低", Level = 5 },
                    new CatalogNode { Id = "blank", Name = "空" },
                },
            },
        };
        var tree = BuiltinTree.Filter(catalog, new[] { "late-leaf", "early-leaf", "none-leaf", "high", "low", "blank" });
        Assert.Equal(new[] { "混", "早", "晚", "无" }, tree.Select(node => node.Name).ToArray());
        Assert.Equal(new[] { "低", "高", "空" }, tree.Single(node => node.Name == "混").Children.Select(node => node.Name).ToArray());
    }

    [Fact]
    public void BuiltinTree_WithoutLevels_KeepsCatalogOrder()
    {
        var arrows = new CatalogNode
        {
            Id = "arrows",
            Name = "箭矢",
            Children =
            {
                new CatalogNode { Id = "dragon", Name = "龙箭" },
                new CatalogNode { Id = "stone", Name = "石箭" },
                new CatalogNode { Id = "iron", Name = "铁箭" },
            },
        };
        var tree = BuiltinTree.Filter(new[] { arrows }, new[] { "dragon", "stone", "iron" });
        Assert.Equal(new[] { "龙箭", "石箭", "铁箭" }, tree[0].Children.Select(node => node.Name).ToArray());
    }

    [Fact]
    public void BuiltinTree_KeepsOldBareLeaves_WhenTheBookIsQualified()
    {
        var catalog = new List<CatalogNode>
        {
            new()
            {
                Id = "MelvorBase:Mining",
                Name = "采矿",
                Children = { new CatalogNode { Id = "MelvorBase:Sapphire", Name = "蓝宝石矿脉", Level = 20 } },
            },
            new()
            {
                Id = "MelvorBase:Crafting",
                Name = "制造",
                Children = { new CatalogNode { Id = "MelvorBase:Sapphire", Name = "蓝宝石", Level = 20 } },
            },
            new()
            {
                Id = "MelvorBase:Combat",
                Name = "战斗",
                Children = { new CatalogNode { Id = "MelvorBase:SapphireDragon", Name = "蓝宝石龙" } },
            },
            new()
            {
                Id = "MelvorBase:Fletching",
                Name = "弓匠",
                Children = { new CatalogNode { Id = "MelvorBase:Fletching>MelvorBase:SapphireBolts", Name = "蓝宝石弩箭", Level = 26 } },
            },
        };
        var tree = BuiltinTree.Filter(catalog, new[]
        {
            "MelvorBase:Mining>MelvorBase:Sapphire",
            "MelvorBase:Crafting>MelvorBase:Sapphire",
            "MelvorBase:Fletching>MelvorBase:OtherBolts",
        });
        Assert.Equal(new[] { "采矿", "制造" }, tree.Select(node => node.Name).ToArray());
        Assert.Equal("蓝宝石矿脉", tree[0].Children.Single().Name);
        Assert.Equal("蓝宝石", tree[1].Children.Single().Name);
    }

    [Fact]
    public void BuiltinAdd_BareCatalogLeaf_UsesTheRecipeForThatSkill()
    {
        var book = GemBolts("Sapphire");
        static CatalogNode Skill(string id, params string[] leaves) => new()
        {
            Id = id,
            Name = id,
            Children = leaves.Select(leaf => CatalogNode.Leaf(leaf, leaf)).ToList(),
        };
        var catalog = new List<CatalogNode>
        {
            Skill("MelvorBase:Mining", "MelvorBase:Sapphire"),
            Skill("MelvorBase:Crafting", "MelvorBase:Sapphire"),
            Skill("MelvorBase:Smithing", "MelvorBase:HeadlessBolts", "MelvorBase:HeadlessBoltPack"),
            Skill("MelvorBase:Fletching", "MelvorBase:SapphireBolts"),
        };
        var listed = BuiltinApply.ListedAction(book, "MelvorBase:Fletching", "MelvorBase:SapphireBolts");
        Assert.Equal("MelvorBase:Fletching>MelvorBase:SapphireBolts", listed);
        Assert.Equal(listed, BuiltinApply.ListedAction(book, "MelvorBase:Fletching", listed));
        var edited = BuiltinApply.TryAddExpanded(new QueuePlan(), catalog, book, listed, BuiltinStopChoice.TotalCount, "3", out _);
        Assert.True(edited.Ok, edited.Error);
        Assert.Contains(edited.Plan!.Items, item => item.ActionId == "MelvorBase:Crafting>MelvorBase:Sapphire");
    }

    [Fact]
    public void MiningRock_IsNotBlockedForMissingRecipeMaterials()
    {
        Assert.False(StartGate.MissingMaterials(false, gatheringTarget: true));
        Assert.True(StartGate.MissingMaterials(false, gatheringTarget: false));
        Assert.False(StartGate.MissingMaterials(true, gatheringTarget: false));
        Assert.False(StartGate.MissingMaterials(null, gatheringTarget: false));
    }

    [Fact]
    public void RecipeUnavailable_IncludesRequirementsUnmet_ButNotGathering()
    {
        Assert.True(StartGate.RecipeUnavailable(canMake: true, requirementsMet: false, gatheringTarget: false));
        Assert.True(StartGate.RecipeUnavailable(canMake: false, requirementsMet: true, gatheringTarget: false));
        Assert.False(StartGate.RecipeUnavailable(canMake: true, requirementsMet: true, gatheringTarget: false));
        Assert.False(StartGate.RecipeUnavailable(canMake: null, requirementsMet: null, gatheringTarget: false));
        Assert.False(StartGate.RecipeUnavailable(canMake: true, requirementsMet: false, gatheringTarget: true));
    }

    [Fact]
    public void BuiltinAdd_TotalCount_QueuesUpstreamBeforeTheProduct()
    {
        var book = new List<RecipeDef>
        {
            Recipe("MelvorBase:NormalTree", "MelvorBase:Woodcutting", "普通树", "MelvorBase:NormalLog", 1),
            Recipe("MelvorBase:ArrowShaft", "MelvorBase:Fletching", "箭杆", "MelvorBase:ArrowShaft", 20, ("MelvorBase:NormalLog", "普通原木", 1)),
            Recipe("MelvorBase:HeadlessArrows", "MelvorBase:Fletching", "无头箭", "MelvorBase:HeadlessArrows", 10,
                ("MelvorBase:ArrowShaft", "箭杆", 10), ("MelvorBase:Feathers", "羽毛", 1)),
            Unfixed("MelvorBase:IronOre", "MelvorBase:Mining", "铁矿", "MelvorBase:IronOre"),
            Recipe("MelvorBase:IronBar", "MelvorBase:Smithing", "铁条", "MelvorBase:IronBar", 1, ("MelvorBase:IronOre", "铁矿", 1)),
            Recipe("MelvorBase:IronArrowtips", "MelvorBase:Smithing", "铁制箭头", "MelvorBase:IronArrowtips", 10, ("MelvorBase:IronBar", "铁条", 1)),
            Recipe("MelvorBase:IronArrows", "MelvorBase:Fletching", "铁制箭矢", "MelvorBase:IronArrows", 4,
                ("MelvorBase:IronArrowtips", "铁制箭头", 4), ("MelvorBase:HeadlessArrows", "无头箭", 4)),
        };
        var plan = new QueuePlan { Started = true, Index = 1, Items = { new PlanItem { ActionId = "keep" }, new PlanItem { ActionId = "stay" } } };
        var catalog = book.Select(recipe => CatalogNode.Leaf(recipe.ActionId, recipe.Name)).ToList();
        var edited = BuiltinApply.TryAddExpanded(plan, catalog, book, "MelvorBase:IronArrows", BuiltinStopChoice.TotalCount, "5", out var bring);
        Assert.True(edited.Ok, edited.Error);
        Assert.Equal(1, edited.Plan!.Index);
        Assert.Equal("keep", edited.Plan.Items[0].ActionId);
        var added = edited.Plan.Items.Skip(2).Select(item => item.ActionId).ToList();
        Assert.Contains("MelvorBase:NormalTree", added);
        Assert.Contains("MelvorBase:IronArrows", added);
        Assert.True(added.IndexOf("MelvorBase:NormalTree") < added.IndexOf("MelvorBase:IronArrows"));
        Assert.Equal(2, edited.Plan.Items.Last().Stop.Count);
        Assert.Contains(bring, item => item.Name == "羽毛");
        Assert.Equal(2, plan.Items.Count);

        var front = BuiltinApply.TryAddExpanded(plan, catalog, book, "MelvorBase:IronArrows", BuiltinStopChoice.TotalCount, "5", out _, atFront: true);
        Assert.True(front.Ok, front.Error);
        Assert.Equal(0, front.Plan!.Index);
        Assert.True(front.Plan.Started);
        Assert.Equal(1, plan.Index);
        var ids = front.Plan.Items.Select(item => item.ActionId).ToList();
        Assert.True(ids.IndexOf("MelvorBase:NormalTree") < ids.IndexOf("MelvorBase:IronArrows"));
        Assert.Equal("MelvorBase:IronArrows", ids[ids.IndexOf("keep") - 1]);
        Assert.Equal(new[] { "keep", "stay" }, ids.TakeLast(2).ToArray());

        var refused = BuiltinApply.TryAddExpanded(plan, null, book, "MelvorBase:IronArrows", BuiltinStopChoice.TotalCount, "5", out _, atFront: true);
        Assert.False(refused.Ok);
        Assert.Equal(2, plan.Items.Count);
        Assert.Equal(1, plan.Index);
    }

    [Fact]
    public void SapphireBolts3_MinesThenCutsThenFletches_AndBringsHeadlessBolts()
    {
        var book = GemBolts("Sapphire");
        var result = RecipeExpand.Expand(book, "MelvorBase:Fletching>MelvorBase:SapphireBolts", 3);
        Assert.True(result.Ok, result.Error);
        var vein = "MelvorBase:Mining>MelvorBase:Sapphire";
        var cut = "MelvorBase:Crafting>MelvorBase:Sapphire";
        var bolts = "MelvorBase:Fletching>MelvorBase:SapphireBolts";
        var mined = BankOf(result, vein);
        Assert.Equal(1, mined.Amount);
        Assert.Equal("MelvorBase:UncutSapphire", mined.ItemId);
        Assert.Equal(1, CountOf(result, cut));
        Assert.Equal(1, CountOf(result, bolts));
        Assert.True(IndexOf(result, vein) < IndexOf(result, cut));
        Assert.True(IndexOf(result, cut) < IndexOf(result, bolts));
        Assert.DoesNotContain(result.Bring, item => item.Name == "未加工");
        Assert.Equal(1, CountOf(result, "MelvorBase:Smithing>MelvorBase:HeadlessBolts"));
        Assert.True(IndexOf(result, "MelvorBase:Smithing>MelvorBase:HeadlessBolts") < IndexOf(result, bolts));
        Assert.DoesNotContain(result.Tasks, task => task.ActionId.EndsWith("HeadlessBoltPack", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Bring, item => item.Name == "无头弩箭");

        var plan = new QueuePlan();
        var catalog = book.Select(recipe => CatalogNode.Leaf(recipe.ActionId, recipe.Name)).ToList();
        var edited = BuiltinApply.TryAddExpanded(plan, catalog, book, bolts, BuiltinStopChoice.TotalCount, "3", out var bring);
        Assert.True(edited.Ok, edited.Error);
        Assert.Equal(vein, edited.Plan!.Items[0].ActionId);
        Assert.Equal(StopKind.Quantity, edited.Plan.Items[0].Stop.Kind);
        Assert.Equal(1, edited.Plan.Items[0].Stop.Amount);
        Assert.Equal(cut, edited.Plan.Items[1].ActionId);
        Assert.Equal(1, edited.Plan.Items[1].Stop.Count);
        Assert.Contains(edited.Plan.Items, item => item.ActionId == "MelvorBase:Smithing>MelvorBase:HeadlessBolts" && item.Stop.Count == 1);
        Assert.DoesNotContain(bring, item => item.Name == "无头弩箭");
    }

    [Fact]
    public void OtherGemBolts_MineBeforeTheCut()
    {
        foreach (var gem in new[] { "Ruby", "Emerald", "Diamond", "Topaz", "Jadestone" })
        {
            var book = GemBolts(gem);
            var result = RecipeExpand.Expand(book, "MelvorBase:Fletching>MelvorBase:" + gem + "Bolts", 3);
            Assert.True(result.Ok, result.Error);
            var vein = "MelvorBase:Mining>MelvorBase:" + gem;
            var cut = "MelvorBase:Crafting>MelvorBase:" + gem;
            Assert.Equal("MelvorBase:Uncut" + gem, BankOf(result, vein).ItemId);
            Assert.True(IndexOf(result, vein) < IndexOf(result, cut));
            Assert.Equal(1, CountOf(result, cut));
            Assert.DoesNotContain(result.Bring, item => item.Name == "未加工");
        }
    }

    [Fact]
    public void SeersIncense_BurnsAfterHerblore_AndBringsVials()
    {
        var book = new List<RecipeDef>
        {
            Addressed("MelvorBase:EmptyVial", "MelvorBase:Crafting", "药瓶包", "MelvorBase:EmptyVial", 1, true),
            Addressed("MelvorBase:SeersIncense", "MelvorBase:Herblore", "先知熏香", "MelvorBase:SeersIncense", 1, true,
                ("MelvorBase:EmptyVial", "药瓶包", 1)),
            Addressed("MelvorBase:SeersIncense", "MelvorBase:Firemaking", "先知熏香", "MelvorBase:EmptyVial", 1, true,
                ("MelvorBase:SeersIncense", "先知熏香", 1)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Firemaking>MelvorBase:SeersIncense", 1);
        Assert.True(result.Ok, result.Error);
        Assert.Equal(1, CountOf(result, "MelvorBase:Herblore>MelvorBase:SeersIncense"));
        Assert.Equal(1, CountOf(result, "MelvorBase:Firemaking>MelvorBase:SeersIncense"));
        Assert.Equal(1, CountOf(result, "MelvorBase:Crafting>MelvorBase:EmptyVial"));
        Assert.True(IndexOf(result, "MelvorBase:Crafting>MelvorBase:EmptyVial") < IndexOf(result, "MelvorBase:Herblore>MelvorBase:SeersIncense"));
        Assert.True(IndexOf(result, "MelvorBase:Herblore>MelvorBase:SeersIncense") < IndexOf(result, "MelvorBase:Firemaking>MelvorBase:SeersIncense"));
        Assert.DoesNotContain(result.Bring, item => item.Name == "药瓶包");
    }

    [Fact]
    public void TreantRemains_ChopsBeforeBurning_AsCraftCounts()
    {
        var book = new List<RecipeDef>
        {
            Addressed("MelvorBase:TreantRemains", "MelvorBase:Woodcutting", "树人残骸", "MelvorBase:TreantRemains", 1, true),
            Addressed("MelvorBase:TreantRemains", "MelvorBase:Firemaking", "树人残骸", "MelvorBase:Ash", 50, true,
                ("MelvorBase:TreantRemains", "树人残骸", 1)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Firemaking>MelvorBase:TreantRemains", 1);
        Assert.True(result.Ok, result.Error);
        Assert.Equal(StopKind.CraftCount, result.Tasks.Single(task => task.ActionId == "MelvorBase:Woodcutting>MelvorBase:TreantRemains").Kind);
        Assert.Equal(1, CountOf(result, "MelvorBase:Woodcutting>MelvorBase:TreantRemains"));
        Assert.Equal(1, CountOf(result, "MelvorBase:Firemaking>MelvorBase:TreantRemains"));
        Assert.True(IndexOf(result, "MelvorBase:Woodcutting>MelvorBase:TreantRemains") < IndexOf(result, "MelvorBase:Firemaking>MelvorBase:TreantRemains"));
    }

    [Fact]
    public void OakLog_Chops_WhenTheOtherSourceIsAPlot()
    {
        var book = new List<RecipeDef>
        {
            Addressed("MelvorBase:OakTree", "MelvorBase:Woodcutting", "橡树", "MelvorBase:OakLog", 1, true),
            Plot("MelvorBase:OakTree", "MelvorBase:Farming", "橡树", "MelvorBase:OakLog", 250,
                ("MelvorBase:OakTreeSeed", "橡树种子", 1)),
            Addressed("MelvorBase:OakBow", "MelvorBase:Fletching", "橡木弓", "MelvorBase:OakBow", 1, true,
                ("MelvorBase:OakLog", "橡木", 1)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Fletching>MelvorBase:OakBow", 1);
        Assert.True(result.Ok, result.Error);
        Assert.Equal(1, CountOf(result, "MelvorBase:Woodcutting>MelvorBase:OakTree"));
        Assert.DoesNotContain(result.Tasks, task => task.ActionId.StartsWith("MelvorBase:Farming>", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Bring, item => item.Name == "橡木");
        Assert.NotEqual(book[0].ActionId, book[1].ActionId);
    }

    static RecipeDef Plot(string entityId, string skill, string name, string product, int batch, params (string Item, string ItemName, int Qty)[] inputs)
    {
        var recipe = Addressed(entityId, skill, name, product, batch, true, inputs);
        recipe.Plot = true;
        return recipe;
    }

    [Fact]
    public void HerbloreHerb_IsBrought_AndThePotionStillQueues()
    {
        var book = new List<RecipeDef>
        {
            Plot("MelvorBase:PenrilHerb", "MelvorBase:Farming", "洋甘菊草", "MelvorBase:PenrilHerb", 100),
            Addressed("MelvorBase:PenrilPotion", "MelvorBase:Herblore", "草药", "MelvorBase:PenrilPotion", 1, true,
                ("MelvorBase:PenrilHerb", "草药", 1)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Herblore>MelvorBase:PenrilPotion", 1);
        Assert.True(result.Ok, result.Error);
        Assert.Equal(1, CountOf(result, "MelvorBase:Herblore>MelvorBase:PenrilPotion"));
        Assert.Contains(result.Bring, item => item.Name == "草药" && item.Quantity == 1);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId.StartsWith("MelvorBase:Farming>", StringComparison.Ordinal));
    }

    [Fact]
    public void Potato_IsBrought_EvenWhenPlantingIsNotInTheCatalog()
    {
        var book = new List<RecipeDef>
        {
            Plot("MelvorBase:Potato", "MelvorBase:Farming", "土豆", "MelvorBase:Potato", 50),
            Addressed("MelvorBase:PotatoSoup", "MelvorBase:Cooking", "土豆汤", "MelvorBase:PotatoSoup", 1, true,
                ("MelvorBase:Potato", "土豆", 1)),
        };
        var expanded = RecipeExpand.Expand(book, "MelvorBase:Cooking>MelvorBase:PotatoSoup", 1);
        Assert.True(expanded.Ok, expanded.Error);
        Assert.Contains(expanded.Bring, item => item.Name == "土豆" && item.Quantity == 1);
        var catalog = new[] { CatalogNode.Leaf("MelvorBase:Cooking>MelvorBase:PotatoSoup", "土豆汤") };
        var applied = BuiltinApply.TryApply(new QueuePlan(), catalog, "1", expanded);
        Assert.True(applied.Ok, applied.Error);
        Assert.Equal("MelvorBase:Cooking>MelvorBase:PotatoSoup", applied.Plan!.Items.Single().ActionId);
    }

    [Fact]
    public void Flour_Mills_AndBringsWheat()
    {
        var book = new List<RecipeDef>
        {
            Plot("MelvorBase:Wheat", "MelvorBase:Farming", "小麦", "MelvorBase:Wheat", 500),
            Addressed("MelvorBase:Flour", "MelvorBase:Farming", "面粉", "MelvorBase:Flour", 50, true,
                ("MelvorBase:Wheat", "小麦", 10)),
            Addressed("MelvorBase:Bread", "MelvorBase:Cooking", "面包", "MelvorBase:Bread", 1, true,
                ("MelvorBase:Flour", "面粉", 50)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Cooking>MelvorBase:Bread", 1);
        Assert.True(result.Ok, result.Error);
        Assert.Equal(1, CountOf(result, "MelvorBase:Farming>MelvorBase:Flour"));
        Assert.Contains(result.Bring, item => item.Name == "小麦" && item.Quantity == 10);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId.EndsWith("MelvorBase:Wheat", StringComparison.Ordinal));
    }

    [Fact]
    public void Sugar_Mills_AndBringsSugarcane()
    {
        var book = new List<RecipeDef>
        {
            Plot("MelvorBase:Sugarcane", "MelvorBase:Farming", "甘蔗", "MelvorBase:Sugarcane", 250),
            Addressed("MelvorBase:Sugar", "MelvorBase:Farming", "糖", "MelvorBase:Sugar", 50, true,
                ("MelvorBase:Sugarcane", "甘蔗", 10)),
            Addressed("MelvorBase:Cake", "MelvorBase:Cooking", "蛋糕", "MelvorBase:Cake", 1, true,
                ("MelvorBase:Sugar", "糖", 50)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Cooking>MelvorBase:Cake", 1);
        Assert.True(result.Ok, result.Error);
        Assert.Equal(1, CountOf(result, "MelvorBase:Farming>MelvorBase:Sugar"));
        Assert.Contains(result.Bring, item => item.Name == "甘蔗" && item.Quantity == 10);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId.EndsWith("MelvorBase:Sugarcane", StringComparison.Ordinal));
    }

    [Fact]
    public void FineGrain_BringsTheCrops_AndChopsTheFlax()
    {
        var book = new List<RecipeDef>
        {
            Plot("MelvorBase:Wheat", "MelvorBase:Farming", "小麦", "MelvorBase:Wheat", 500),
            Plot("MelvorBase:Corn", "MelvorBase:Farming", "玉米", "MelvorBase:Corn", 40),
            Addressed("MelvorBase:FlaxBush", "MelvorBase:Woodcutting", "亚麻", "MelvorBase:Flax", 1, true),
            Addressed("MelvorBase:FineGrain", "MelvorBase:Farming", "优质谷物", "MelvorBase:Grain", 240, true,
                ("MelvorBase:Wheat", "小麦", 40), ("MelvorBase:Corn", "玉米", 10), ("MelvorBase:Flax", "亚麻", 10)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Farming>MelvorBase:FineGrain", 1);
        Assert.True(result.Ok, result.Error);
        Assert.Contains(result.Bring, item => item.Name == "小麦" && item.Quantity == 40);
        Assert.Contains(result.Bring, item => item.Name == "玉米" && item.Quantity == 10);
        Assert.Equal(10, CountOf(result, "MelvorBase:Woodcutting>MelvorBase:FlaxBush"));
        Assert.True(IndexOf(result, "MelvorBase:Woodcutting>MelvorBase:FlaxBush") < IndexOf(result, "MelvorBase:Farming>MelvorBase:FineGrain"));
    }

    [Fact]
    public void FourGrainMills_StayBrought()
    {
        var book = new List<RecipeDef>
        {
            Addressed("MelvorBase:BasicGrain", "MelvorBase:Farming", "普通谷物", "MelvorBase:Grain", 20, true),
            Addressed("MelvorBase:QualityGrain", "MelvorBase:Farming", "较好谷物", "MelvorBase:Grain", 40, true),
            Addressed("MelvorBase:HighQualityGrain", "MelvorBase:Farming", "高质谷物", "MelvorBase:Grain", 80, true),
            Addressed("MelvorBase:FineGrain", "MelvorBase:Farming", "优质谷物", "MelvorBase:Grain", 240, true),
            Addressed("MelvorBase:Porridge", "MelvorBase:Cooking", "粥", "MelvorBase:Porridge", 1, true,
                ("MelvorBase:Grain", "谷物", 1)),
        };
        var result = RecipeExpand.Expand(book, "MelvorBase:Cooking>MelvorBase:Porridge", 1);
        Assert.True(result.Ok, result.Error);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId.Contains("Grain", StringComparison.Ordinal));
        Assert.Contains(result.Bring, item => item.Name == "谷物" && item.Quantity == 1);
    }

    [Fact]
    public void Book_SapphireBolts_SmithsNamedHeadlessBolts_ThenMinesTheIron()
    {
        var book = RecipeBook.Read(FindBook()).Recipes;
        var result = RecipeExpand.Expand(book, "MelvorBase:Fletching>MelvorBase:SapphireBolts", 3);
        Assert.True(result.Ok, result.Error);
        Assert.Equal(1, CountOf(result, "MelvorBase:Smithing>MelvorBase:HeadlessBolts"));
        Assert.Equal(1, CountOf(result, "MelvorBase:Smithing>MelvorBase:IronBar"));
        Assert.Equal(1, BankOf(result, "MelvorBase:Mining>MelvorBase:IronOre").Amount);
        Assert.DoesNotContain(result.Tasks, task => task.ActionId.EndsWith("HeadlessBoltPack", StringComparison.Ordinal));
        Assert.DoesNotContain(result.Bring, item => item.Name == "无头弩箭");
        Assert.True(IndexOf(result, "MelvorBase:Mining>MelvorBase:IronOre") < IndexOf(result, "MelvorBase:Smithing>MelvorBase:IronBar"));
        Assert.True(IndexOf(result, "MelvorBase:Smithing>MelvorBase:IronBar") < IndexOf(result, "MelvorBase:Smithing>MelvorBase:HeadlessBolts"));
        Assert.True(IndexOf(result, "MelvorBase:Smithing>MelvorBase:HeadlessBolts") < IndexOf(result, "MelvorBase:Fletching>MelvorBase:SapphireBolts"));
    }

    static string FindBook()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "MelvorQueueLauncher", "RecipeBook.json");
            if (File.Exists(candidate))
                return candidate;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("RecipeBook.json");
    }

    [Fact]
    public void SapphireVein_StillCannotBeExpandedByCount()
    {
        var book = GemBolts("Sapphire");
        var result = RecipeExpand.Expand(book, "MelvorBase:Mining>MelvorBase:Sapphire", 5);
        Assert.False(result.Ok);
        Assert.Equal("不能按个数排", result.Error);
        Assert.Empty(result.Tasks);
    }

    [Fact]
    public void BuiltinTree_HidesPlotRecipes_AndKeepsTheMill()
    {
        var book = new List<RecipeDef>
        {
            Plot("MelvorBase:Potato", "MelvorBase:Farming", "土豆", "MelvorBase:Potato", 50),
            Plot("MelvorBase:PenrilHerb", "MelvorBase:Farming", "草药", "MelvorBase:PenrilHerb", 100),
            Plot("MelvorBase:OakTree", "MelvorBase:Farming", "橡树", "MelvorBase:OakLog", 250),
            Addressed("MelvorBase:Flour", "MelvorBase:Farming", "面粉", "MelvorBase:Flour", 50, true),
            Addressed("MelvorBase:Sugar", "MelvorBase:Farming", "糖", "MelvorBase:Sugar", 50, true),
        };
        var catalog = new List<CatalogNode>
        {
            new()
            {
                Id = "MelvorBase:Farming",
                Name = "农务",
                Children = book.Select(recipe => CatalogNode.Leaf(recipe.ActionId, recipe.Name)).ToList(),
            },
        };
        var shown = BuiltinTree.Filter(catalog, book.Select(recipe => recipe.ActionId), book.Where(recipe => recipe.Plot).Select(recipe => recipe.ActionId));
        var names = shown.Single().Children.Select(node => node.Name).ToList();
        Assert.Equal(new[] { "糖", "面粉" }, names.OrderBy(name => name, StringComparer.Ordinal).ToArray());
        var added = PlanEditor.TryAdd(new QueuePlan(), shown, "MelvorBase:Farming>MelvorBase:Flour", new StopSpec { Kind = StopKind.CraftCount, Count = 1 });
        Assert.True(added.Ok, added.Error);
        Assert.Equal("MelvorBase:Farming>MelvorBase:Flour", added.Plan!.Items.Single().ActionId);
    }

    [Fact]
    public void BuiltinStop_TotalCountIsCompletions_NotARoundedBatch()
    {
        var count = BuiltinStop.TryBuild(BuiltinStopChoice.TotalCount, "25", "MelvorBase:Fletching");
        Assert.NotNull(count);
        Assert.Equal(StopKind.CraftCount, count!.Kind);
        Assert.Equal(25, count.Count);
        var level = BuiltinStop.TryBuild(BuiltinStopChoice.TotalLevel, "40", "MelvorBase:Fletching");
        Assert.Equal(StopKind.Level, level!.Kind);
        Assert.Equal("MelvorBase:Fletching", level.SkillId);
        Assert.Equal(40, level.Level);
        Assert.Equal(StopKind.Forever, BuiltinStop.TryBuild(BuiltinStopChoice.Forever, "", null)!.Kind);
        foreach (var text in new[] { "", "0", "-3", "1.5" })
        {
            Assert.Null(BuiltinStop.TryBuild(BuiltinStopChoice.TotalCount, text, "skill"));
            Assert.Null(BuiltinStop.TryBuild(BuiltinStopChoice.TotalLevel, text, "skill"));
        }
    }
}
