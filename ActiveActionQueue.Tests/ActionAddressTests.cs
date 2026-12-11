using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public class ActionAddressTests
{
    [Fact]
    public void Join_PutsSkillBeforeEntity_AndDoesNotPrefixTwice()
    {
        Assert.Equal(
            "MelvorBase:Crafting>MelvorBase:Sapphire",
            ActionAddress.Join("MelvorBase:Crafting", "MelvorBase:Sapphire"));
        Assert.Equal(
            "MelvorBase:Mining>MelvorBase:Sapphire",
            ActionAddress.Join("MelvorBase:Mining", "MelvorBase:Sapphire"));

        var entity = "MelvorBase:Sapphire";
        var once = ActionAddress.Join("MelvorBase:Crafting", entity);
        var again = ActionAddress.Join("MelvorBase:Crafting", entity);
        Assert.Equal(once, again);
        Assert.Equal(1, once.Count(ch => ch == '>'));
    }

    [Fact]
    public void Split_SeparatesSkill_AndKeepsBareIdsWhole()
    {
        var (skill, entity) = ActionAddress.Split("MelvorBase:Crafting>MelvorBase:Sapphire");
        Assert.Equal("MelvorBase:Crafting", skill);
        Assert.Equal("MelvorBase:Sapphire", entity);

        var bare = ActionAddress.Split("MelvorBase:IronOre");
        Assert.Equal("", bare.SkillId);
        Assert.Equal("MelvorBase:IronOre", bare.EntityId);
    }

    [Fact]
    public void First_SkipsTheOtherSkill_AndBareIdsTakeTheFirst()
    {
        var candidates = new ActionTarget.Candidate[]
        {
            new("MelvorBase:Mining", "MelvorBase:Sapphire"),
            new("MelvorBase:Crafting", "MelvorBase:Sapphire"),
        };
        var cut = ActionTarget.First(candidates, "MelvorBase:Crafting>MelvorBase:Sapphire");
        Assert.Equal("MelvorBase:Crafting", cut?.SkillId);
        var bare = ActionTarget.First(candidates, "MelvorBase:Sapphire");
        Assert.Equal("MelvorBase:Mining", bare?.SkillId);
    }
}
