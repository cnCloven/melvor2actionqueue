using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public class RecipeBookAddressTests
{
    static readonly string[] Gems = ["Sapphire", "Ruby", "Emerald", "Diamond", "Topaz", "Jadestone"];

    [Fact]
    public void CommittedBook_QualifiesSharedIds_AndLeavesEntityIdsAlone()
    {
        var book = RecipeBook.Read(FindBook());
        foreach (var recipe in book.Recipes)
        {
            Assert.Equal(ActionAddress.Join(recipe.SkillId, recipe.Id), recipe.ActionId);
            Assert.DoesNotContain('>', recipe.Id);
            Assert.DoesNotContain('>', recipe.ProductId);
        }

        foreach (var gem in Gems)
        {
            var entity = "MelvorBase:" + gem;
            var cut = book.Recipes.Single(recipe => recipe.Id == entity && recipe.SkillId == "MelvorBase:Crafting");
            var vein = book.Recipes.Single(recipe => recipe.Id == entity && recipe.SkillId == "MelvorBase:Mining");
            Assert.Equal("MelvorBase:Crafting>" + entity, cut.ActionId);
            Assert.Equal(entity, cut.ProductId);
            Assert.Equal("MelvorBase:Mining>" + entity, vein.ActionId);
            Assert.Equal("MelvorBase:Uncut" + gem, vein.ProductId);
        }

        var coal = book.Recipes.Single(recipe => recipe.Id == "MelvorBase:Coal");
        Assert.Equal("MelvorBase:Coal", coal.ProductId);

        Assert.True(book.Recipes.Single(recipe => recipe.SkillId == "MelvorBase:Farming" && recipe.Id == "MelvorBase:Potato").Plot);
        Assert.True(book.Recipes.Single(recipe => recipe.SkillId == "MelvorBase:Farming" && recipe.Id == "MelvorBase:PenrilHerb").Plot);
        Assert.True(book.Recipes.Single(recipe => recipe.SkillId == "MelvorBase:Farming" && recipe.Id == "MelvorBase:OakTree").Plot);
        Assert.False(book.Recipes.Single(recipe => recipe.Id == "MelvorBase:Flour").Plot);
        Assert.False(book.Recipes.Single(recipe => recipe.Id == "MelvorBase:Sugar").Plot);
        foreach (var grain in new[] { "BasicGrain", "QualityGrain", "HighQualityGrain", "FineGrain" })
            Assert.False(book.Recipes.Single(recipe => recipe.Id == "MelvorBase:" + grain).Plot);

        var oaks = book.Recipes.Where(recipe => recipe.Id == "MelvorBase:OakTree").ToList();
        Assert.Equal(2, oaks.Count);
        Assert.Equal(
            new[] { "MelvorBase:Farming>MelvorBase:OakTree", "MelvorBase:Woodcutting>MelvorBase:OakTree" },
            oaks.Select(recipe => recipe.ActionId).OrderBy(id => id, StringComparer.Ordinal).ToArray());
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
}
