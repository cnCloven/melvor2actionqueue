using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ActiveActionQueue;

var exePath = args.Length > 0
    ? args[0]
    : @"C:\SteamLibrary\steamapps\common\Melvor Idle 2\Melvor2.exe";
var outPath = args.Length > 1
    ? args[1]
    : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "MelvorQueueLauncher", "RecipeBook.json"));
var enclosurePath = args.Length > 2
    ? args[2]
    : Path.Combine(Path.GetDirectoryName(outPath)!, "Enclosures.json");

if (!File.Exists(exePath))
{
    Console.Error.WriteLine("没有游戏文件 " + exePath);
    return 1;
}

var bytes = File.ReadAllBytes(exePath);
var package = SlicePackage(bytes);
var zero = package.IndexOf('\0');
if (zero > 0)
    package = package[..zero];
using var document = JsonDocument.Parse(package);
var objects = document.RootElement.GetProperty("Objects");
var chinese = ChineseNames(bytes);
var items = ItemNames(objects, chinese);
var skills = SkillNames(objects, chinese);
var recipes = new List<RecipeDef>();
foreach (var section in new[]
{
    "ArtisanRecipe", "CookingRecipe", "WoodcuttingRecipe", "MiningRecipe", "FishingRecipe",
    "FiremakingRecipe", "FarmingRecipe", "HerbloreRecipe", "ThievingRecipe", "GrainMillRecipe",
})
{
    if (!objects.TryGetProperty(section, out var list))
        continue;
    foreach (var entry in list.EnumerateArray())
        recipes.Add(ReadRecipe(section, entry, items, skills, chinese));
}

recipes.Sort((left, right) => string.Compare(left.Id, right.Id, StringComparison.Ordinal));
var book = new RecipeBookFile { Build = "27079290", Recipes = recipes };
Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
File.WriteAllText(outPath, Serialize(book));
var enclosures = EnclosureBook.FromObjects(objects, english => Lookup(chinese, english, english), ItemLabels(objects, chinese));
enclosures.Build = book.Build;
Directory.CreateDirectory(Path.GetDirectoryName(enclosurePath)!);
File.WriteAllText(enclosurePath, Serialize(enclosures));
Console.WriteLine("写出 " + recipes.Count + " 条到 " + outPath);
Console.WriteLine("写出 " + enclosures.Tiers.Count + " 级围栏到 " + enclosurePath);
return 0;

static string Serialize(object value)
{
    var json = JsonSerializer.Serialize(value, JsonPlan.Options);
    return json.Replace("\\u003E", ">", StringComparison.Ordinal).Replace("\\u003C", "<", StringComparison.Ordinal);
}

static string SlicePackage(byte[] bytes)
{
    var marker = Encoding.UTF8.GetBytes("\"Namespace\": \"MelvorBase\"");
    var at = IndexOf(bytes, marker);
    if (at < 0)
        throw new InvalidDataException("没有 MelvorBase");
    var start = at;
    while (start > 0 && bytes[start] != (byte)'{')
        start--;
    var end = Math.Min(bytes.Length, start + 15281636);
    return Encoding.UTF8.GetString(bytes, start, end - start);
}

static Dictionary<string, string> ChineseNames(byte[] bytes)
{
    var needle = Encoding.UTF8.GetBytes("msgstr[0] \"箭杆\"");
    var at = IndexOf(bytes, needle);
    if (at < 0)
        return new Dictionary<string, string>();
    var from = Math.Max(0, at - 2_500_000);
    var to = Math.Min(bytes.Length, at + 2_500_000);
    var text = Encoding.UTF8.GetString(bytes, from, to - from);
    var map = new Dictionary<string, string>(StringComparer.Ordinal);
    var blocked = new HashSet<string>(StringComparer.Ordinal);
    foreach (Match match in Regex.Matches(text, "msgid \"((?:\\\\.|[^\"\\\\])*)\"\\s+(?:msgid_plural \"(?:\\\\.|[^\"\\\\])*\"\\s+)?msgstr(?:\\[0\\])? \"((?:\\\\.|[^\"\\\\])*)\""))
    {
        var english = Unquote(match.Groups[1].Value);
        var translated = Unquote(match.Groups[2].Value);
        if (!HasHan(translated))
            continue;
        if (map.TryGetValue(english, out var prior) && prior != translated)
        {
            blocked.Add(english);
            map.Remove(english);
            continue;
        }
        if (!blocked.Contains(english))
            map[english] = translated;
    }
    return map;
}

static bool HasHan(string text) => text.Any(ch => ch >= 0x4E00 && ch <= 0x9FFF);

static string Unquote(string text) => text.Replace("\\\"", "\"", StringComparison.Ordinal).Replace("\\n", "\n", StringComparison.Ordinal);

static Func<string, string> ItemLabels(JsonElement objects, Dictionary<string, string> chinese)
{
    var names = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var section in new[] { "Item", "Currency" })
    {
        if (!objects.TryGetProperty(section, out var list) || list.ValueKind != JsonValueKind.Array)
            continue;
        foreach (var entry in list.EnumerateArray())
        {
            if (!entry.TryGetProperty("Id", out var idValue))
                continue;
            var id = FullId(idValue.GetString() ?? "");
            var english = Display(entry);
            names[id] = Lookup(chinese, english, english.Length > 0 ? english : id);
        }
    }
    return id => names.TryGetValue(id, out var name) ? name : id;
}

static Dictionary<string, string> ItemNames(JsonElement objects, Dictionary<string, string> chinese)
{
    var names = new Dictionary<string, string>(StringComparer.Ordinal);
    if (!objects.TryGetProperty("Item", out var items))
        return names;
    foreach (var item in items.EnumerateArray())
    {
        var id = FullId(item.GetProperty("Id").GetString() ?? "");
        var english = Display(item);
        names[id] = Lookup(chinese, english, id);
    }
    return names;
}

static Dictionary<string, (string English, string Chinese)> SkillNames(JsonElement objects, Dictionary<string, string> chinese)
{
    var skills = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
    if (!objects.TryGetProperty("SkillNavigationOption", out var list))
        return skills;
    foreach (var skill in list.EnumerateArray())
    {
        var entity = skill.TryGetProperty("Entity", out var entityId) ? entityId.GetString() ?? "" : "";
        var english = skill.GetProperty("DisplayName").GetString() ?? "";
        if (entity.Length > 0)
            skills[entity] = (english, Lookup(chinese, english, english));
    }
    return skills;
}

static RecipeDef ReadRecipe(
    string section,
    JsonElement entry,
    Dictionary<string, string> items,
    Dictionary<string, (string English, string Chinese)> skills,
    Dictionary<string, string> chinese)
{
    var localId = entry.GetProperty("Id").GetString() ?? "";
    var id = FullId(localId);
    var english = Display(entry);
    var (skillId, skillEnglish) = SkillOf(section, entry, skills);
    var skillName = skills.TryGetValue(skillId, out var named) ? named.Chinese : Lookup(chinese, skillEnglish, skillId);
    var (fixedYield, productId, batch) = Yield(entry);
    var productName = items.TryGetValue(productId, out var known) ? known : productId;
    return new RecipeDef
    {
        Id = id,
        ActionId = ActionAddress.Join(skillId, id),
        SkillId = skillId,
        SkillName = skillName,
        Name = Lookup(chinese, english, ""),
        SourceName = english,
        Fixed = fixedYield,
        ProductId = productId,
        ProductName = productName,
        Batch = batch,
        Inputs = Costs(entry, "Items", "Item", items),
        Currencies = Costs(entry, "Currencies", "Currency", items),
        Plot = section == "FarmingRecipe",
    };
}

static (string SkillId, string English) SkillOf(
    string section,
    JsonElement entry,
    Dictionary<string, (string English, string Chinese)> skills)
{
    if (entry.TryGetProperty("Requirements", out var requirements) && requirements.ValueKind == JsonValueKind.Array)
    {
        foreach (var requirement in requirements.EnumerateArray())
        {
            if (!requirement.TryGetProperty("Data", out var data) || !data.TryGetProperty("Component", out var component))
                continue;
            if (!component.TryGetProperty("Entity", out var entity))
                continue;
            var skillId = entity.GetString() ?? "";
            if (skills.ContainsKey(skillId))
                return (skillId, skills[skillId].English);
        }
    }
    var fallback = section switch
    {
        "WoodcuttingRecipe" => ("MelvorBase:Woodcutting", "Woodcutting"),
        "MiningRecipe" => ("MelvorBase:Mining", "Mining"),
        "FishingRecipe" => ("MelvorBase:Fishing", "Fishing"),
        "FiremakingRecipe" => ("MelvorBase:Firemaking", "Firemaking"),
        "CookingRecipe" => ("MelvorBase:Cooking", "Cooking"),
        "FarmingRecipe" => ("MelvorBase:Farming", "Farming"),
        "HerbloreRecipe" => ("MelvorBase:Herblore", "Herblore"),
        "ThievingRecipe" => ("MelvorBase:Thieving", "Thieving"),
        "GrainMillRecipe" => ("MelvorBase:Farming", "Farming"),
        _ => ("MelvorBase:Crafting", "Crafting"),
    };
    return fallback;
}

static (bool Fixed, string ProductId, int Batch) Yield(JsonElement entry)
{
    if (entry.TryGetProperty("Products", out var products) && products.ValueKind == JsonValueKind.Array)
    {
        foreach (var product in products.EnumerateArray())
        {
            var chance = product.TryGetProperty("Chance", out var chanceValue) ? chanceValue.GetDouble() : 0;
            var quantity = product.TryGetProperty("Quantity", out var quantityValue) ? quantityValue.GetInt32() : 0;
            if (chance == 1 && quantity > 0)
                return (true, FullId(product.GetProperty("Item").GetString() ?? ""), quantity);
        }
        return (false, "", 0);
    }
    if (entry.TryGetProperty("Product", out var single) && single.ValueKind == JsonValueKind.Object)
    {
        var chance = entry.TryGetProperty("BaseProductChance", out var chanceValue) ? chanceValue.GetDouble() : 1;
        var quantity = single.TryGetProperty("Quantity", out var quantityValue) ? quantityValue.GetInt32() : 0;
        var id = single.TryGetProperty("Item", out var item) ? FullId(item.GetString() ?? "") : "";
        return (chance >= 0.999 && quantity > 0, id, quantity);
    }
    return (false, "", 0);
}

static List<RecipeCost> Costs(JsonElement entry, string listName, string field, Dictionary<string, string> items)
{
    var costs = new List<RecipeCost>();
    if (!entry.TryGetProperty("Ingredients", out var ingredients) || !ingredients.TryGetProperty(listName, out var list))
        return costs;
    if (list.ValueKind != JsonValueKind.Array)
        return costs;
    foreach (var cost in list.EnumerateArray())
    {
        var id = FullId(cost.GetProperty(field).GetString() ?? "");
        var quantity = cost.TryGetProperty("Quantity", out var quantityValue) ? quantityValue.GetInt32() : 0;
        costs.Add(new RecipeCost
        {
            ItemId = id,
            Name = items.TryGetValue(id, out var name) ? name : id,
            Quantity = quantity,
        });
    }
    return costs;
}

static string Display(JsonElement entry)
{
    if (!entry.TryGetProperty("DisplayName", out var name))
        return "";
    if (name.ValueKind == JsonValueKind.String)
        return name.GetString() ?? "";
    if (name.TryGetProperty("Singular", out var singular))
        return singular.GetString() ?? "";
    return "";
}

static string Lookup(Dictionary<string, string> chinese, string english, string fallback)
{
    if (english.Length > 0 && chinese.TryGetValue(english, out var translated) && translated.Length > 0)
        return translated;
    return fallback;
}

static string FullId(string id) => id.Contains(':') ? id : "MelvorBase:" + id;

static int IndexOf(byte[] bytes, byte[] needle)
{
    for (var i = 0; i <= bytes.Length - needle.Length; i++)
    {
        var matched = true;
        for (var j = 0; j < needle.Length; j++)
        {
            if (bytes[i + j] != needle[j])
            {
                matched = false;
                break;
            }
        }
        if (matched)
            return i;
    }
    return -1;
}
