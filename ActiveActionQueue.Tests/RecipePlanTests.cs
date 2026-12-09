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

    static int CountOf(ExpandResult result, string actionId)
        => result.Tasks.Single(task => task.ActionId == actionId).Count;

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
    public void IronArrows5_BringsFeatherAndOre_AndKeepsTheCrafts()
    {
        var book = new List<RecipeDef>
        {
            Recipe("MelvorBase:NormalTree", "MelvorBase:Woodcutting", "普通树", "MelvorBase:NormalLog", 1),
            Recipe("MelvorBase:ArrowShaft", "MelvorBase:Fletching", "箭杆", "MelvorBase:ArrowShaft", 20, ("MelvorBase:NormalLog", "普通原木", 1)),
            Recipe("MelvorBase:HeadlessArrows", "MelvorBase:Fletching", "无头箭", "MelvorBase:HeadlessArrows", 10,
                ("MelvorBase:ArrowShaft", "箭杆", 10), ("MelvorBase:Feathers", "羽毛", 1)),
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
        Assert.DoesNotContain(result.Tasks, task => task.ActionId is "MelvorBase:Feathers" or "MelvorBase:IronOre");
        Assert.Contains(result.Bring, item => item.Name == "羽毛" && item.Quantity == 1);
        Assert.Contains(result.Bring, item => item.Name == "铁矿" && item.Quantity == 1);
        Assert.True(IndexOf(result, "MelvorBase:NormalTree") < IndexOf(result, "MelvorBase:ArrowShaft"));
        Assert.True(IndexOf(result, "MelvorBase:ArrowShaft") < IndexOf(result, "MelvorBase:HeadlessArrows"));
        Assert.True(IndexOf(result, "MelvorBase:IronBar") < IndexOf(result, "MelvorBase:IronArrowtips"));
        Assert.True(IndexOf(result, "MelvorBase:HeadlessArrows") < IndexOf(result, "MelvorBase:IronArrows"));
        Assert.True(IndexOf(result, "MelvorBase:IronArrowtips") < IndexOf(result, "MelvorBase:IronArrows"));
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
}
