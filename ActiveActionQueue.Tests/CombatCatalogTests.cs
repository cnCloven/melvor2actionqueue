using ActiveActionQueue;
using Xunit;

namespace ActiveActionQueue.Tests;

public sealed class CombatCatalogTests
{
    [Fact]
    public void File_DropsLockedLoadouts_SortsMonsters_AndKeepsAnEmptyStyle()
    {
        var file = CombatFiles.Build(
            [
                new CombatLoadoutFile { Id = "locked", Name = "未解锁", Style = CombatStyle.Melee, Unlocked = false },
                new CombatLoadoutFile { Id = "bare", Name = "空手", Style = null },
                new CombatLoadoutFile { Id = "bow", Name = "弓", Style = CombatStyle.Ranged },
            ],
            [
                new CombatAreaFile
                {
                    Id = "area",
                    Name = "农场",
                    Monsters =
                    {
                        new CombatMonsterFile { Id = "high", Name = "高", CombatLevel = 8, Style = CombatStyle.Magic },
                        new CombatMonsterFile { Id = "low", Name = "低", CombatLevel = 2, Style = CombatStyle.Melee },
                    },
                },
            ]);
        var root = Directory.CreateTempSubdirectory("melvor-combat-catalog");
        try
        {
            var path = Path.Combine(root.FullName, "combat-catalog.json");
            CombatFiles.Write(path, file);
            var read = CombatFiles.Read(path)!;
            Assert.DoesNotContain(read.Loadouts, loadout => loadout.Id == "locked");
            Assert.Null(read.Loadouts.Single(loadout => loadout.Id == "bare").Style);
            Assert.Equal(new[] { "low", "high" }, read.Areas[0].Monsters.Select(monster => monster.Id).ToArray());
        }
        finally
        {
            root.Delete(true);
        }
    }

    [Fact]
    public void ActionCatalog_OmitsCombat()
    {
        var skills = ActionCatalog.WithoutCombat(
        [
            new CatalogNode { Id = CombatCatalog.SkillId, Name = "战斗" },
            new CatalogNode { Id = "MelvorBase:Woodcutting", Name = "伐木" },
        ]);
        Assert.DoesNotContain(skills, skill => skill.Id == CombatCatalog.SkillId || skill.Name == "战斗");
        Assert.Equal("伐木", skills.Single().Name);
    }

    [Fact]
    public void Style_ReadsWeaponNestedInsideEquippedItem()
    {
        var style = new FakeStyle("MelvorBase:Melee");
        var stance = new FakeStance(style);
        var weaponType = new FakeWeaponType(new object[] { stance });
        var weapon = new FakeWeapon(weaponType);
        var item = new FakeItem(weapon);
        var equipped = new FakeEquipped(item);
        var slot = new FakeSlot(equipped);
        var slots = new Dictionary<object, object>();
        slots.Add(new object(), slot);
        var loadout = new FakeLoadout(slots);

        Assert.Equal("MelvorBase:Melee", CombatFiles.StyleOf(loadout));
        Assert.Null(CombatFiles.StyleOf(new FakeLoadout(new Dictionary<object, object>())));

        var saved = new Dictionary<object, object>();
        saved.Add(new PageKey("MelvorBase:Loadout1"), loadout);
        var found = CombatFiles.StylesOn(new SavedGear(saved));
        Assert.Equal("MelvorBase:Melee", found["MelvorBase:Loadout1"]);
    }

    [Fact]
    public void Write_LeavesTheFileAloneWhenNothingChanged()
    {
        var file = CombatFiles.Build(
            [new CombatLoadoutFile { Id = "a", Name = "甲", Style = CombatStyle.Melee }],
            []);
        var root = Directory.CreateTempSubdirectory("melvor-combat-same");
        try
        {
            var path = Path.Combine(root.FullName, "combat-catalog.json");
            Assert.True(CombatFiles.WriteIfChanged(path, file));
            var stamp = File.GetLastWriteTimeUtc(path);
            Assert.False(CombatFiles.WriteIfChanged(path, file));
            Assert.Equal(stamp, File.GetLastWriteTimeUtc(path));
        }
        finally
        {
            root.Delete(true);
        }
    }

    sealed class PageKey(string id)
    {
        public string Id => id;
    }

    sealed class SavedGear
    {
        public SavedGear(Dictionary<object, object> loadouts) => Loadouts = loadouts;

        private Dictionary<object, object> Loadouts { get; }
    }

    sealed class FakeStyle(string id)
    {
        public string Id => id;
    }

    sealed class FakeStance(FakeStyle style)
    {
        public FakeStyle CombatStyle => style;
    }

    sealed class FakeWeaponType(object[] stances)
    {
        public object[] Stances => stances;
    }

    sealed class FakeWeapon(FakeWeaponType type)
    {
        public FakeWeaponType Type => type;
    }

    sealed class FakeItem(FakeWeapon weapon)
    {
        public FakeWeapon Weapon => weapon;
    }

    sealed class FakeEquipped(FakeItem item)
    {
        public FakeItem Item => item;
    }

    sealed class FakeSlot(FakeEquipped equipped)
    {
        public FakeEquipped Equipped => equipped;
    }

    sealed class FakeLoadout(Dictionary<object, object> slots)
    {
        public Dictionary<object, object> Slots => slots;
    }
}
