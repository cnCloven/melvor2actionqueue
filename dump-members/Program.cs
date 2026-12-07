using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

var path = args.Length > 0
    ? args[0]
    : @"C:\SteamLibrary\steamapps\common\Melvor Idle 2\data_GamesByMalcs.Melvor2_windows_x86_64\GamesByMalcs.Melvor2.dll";
var mode = args.Length > 1 ? args[1] : "trystart";
var recordPath = args.Length > 2 ? args[2] : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
                                                                              @"..\..\..\..\ActiveActionQueue\" + (mode == "stopoption" ? "stop-option-members.txt" : "try-start-members.txt")));

string Hash(string p)
{
    using var sha = SHA256.Create();
    using var stream = File.OpenRead(p);
    return Convert.ToHexString(sha.ComputeHash(stream));
}

var beforeHash = Hash(path);
var lines = new List<string> { "dll sha256（打开前）" + beforeHash };

using var stream = File.OpenRead(path);
using var pe = new PEReader(stream);
var reader = pe.GetMetadataReader();
var provider = new SignatureNames();
var decoder = new SignatureDecoder<string, object?>(provider, reader, null);

string FullName(TypeDefinition type)
{
    var space = reader.GetString(type.Namespace);
    var name = reader.GetString(type.Name).Replace('+', '.');
    return space.Length == 0 ? name : space + "." + name;
}

string RefName(TypeReference type)
{
    var space = reader.GetString(type.Namespace);
    var name = reader.GetString(type.Name).Replace('+', '.');
    return space.Length == 0 ? name : space + "." + name;
}

if (mode == "stopoption")
{
    ScanStopOption(reader, decoder, lines);
}
else if (mode == "save")
{
    ScanSave(reader, decoder, lines);
}
else if (mode == "save2")
{
    ScanSave2(reader, decoder, lines);
}
else if (mode == "save3")
{
    ScanSave3(reader, decoder, lines);
}
else if (mode == "save4")
{
    ScanSave4(reader, decoder, lines);
}
else if (mode == "recipe")
{
    ScanRecipe(reader, decoder, lines);
}
else
{
    ScanTryStart(reader, decoder, lines);
}

lines.Add("dll sha256（打开后）" + Hash(path));
lines.Add("哈希一致 " + string.Equals(beforeHash, Hash(path), StringComparison.OrdinalIgnoreCase));
File.WriteAllLines(recordPath, lines);
Console.WriteLine(string.Join("\n", lines));

void ScanSave(MetadataReader rdr, SignatureDecoder<string, object?> deco, List<string> outLines)
{
    outLines.Add("==== 类型名含 Save 或 Load ====");
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (!name.Contains("Save", StringComparison.Ordinal) && !name.Contains("Load", StringComparison.Ordinal))
            continue;
        outLines.Add("类型 " + FullName(type));
        foreach (var methodHandle in type.GetMethods())
        {
            var method = rdr.GetMethodDefinition(methodHandle);
            var mname = rdr.GetString(method.Name);
            if (mname.Contains("Save", StringComparison.Ordinal) || mname.Contains("Load", StringComparison.Ordinal) || mname == ".ctor")
                outLines.Add("  方法 " + Describe(rdr, deco, method));
        }
        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            outLines.Add("  属性 " + rdr.GetString(property.Name));
        }
    }

    outLines.Add("==== 方法名含 LoadSave / LoadGame / LoadFrom ====");
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        foreach (var methodHandle in type.GetMethods())
        {
            var method = rdr.GetMethodDefinition(methodHandle);
            var mname = rdr.GetString(method.Name);
            if (!mname.Contains("LoadSave", StringComparison.Ordinal) && !mname.Contains("LoadGame", StringComparison.Ordinal) && !mname.Contains("LoadFrom", StringComparison.Ordinal))
                continue;
            outLines.Add("声明 " + FullName(type) + "::" + Describe(rdr, deco, method));
        }
    }
}

void ScanSave2(MetadataReader rdr, SignatureDecoder<string, object?> deco, List<string> outLines)
{
    var wantedTypes = new[] { "SaveManager", "LocalSaveSource", "Game" };
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (!wantedTypes.Contains(name))
            continue;
        outLines.Add("==== 类型 " + FullName(type) + " ====");
        foreach (var fieldHandle in type.GetFields())
        {
            var field = rdr.GetFieldDefinition(fieldHandle);
            outLines.Add("  字段 " + rdr.GetString(field.Name) + " attrs=" + field.Attributes);
        }
        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            outLines.Add("  属性 " + rdr.GetString(property.Name));
        }
        foreach (var methodHandle in type.GetMethods())
        {
            var method = rdr.GetMethodDefinition(methodHandle);
            var mname = rdr.GetString(method.Name);
            if (mname == ".ctor" || mname.Contains("Save", StringComparison.Ordinal) || mname.Contains("Load", StringComparison.Ordinal) || mname.Contains("Instance", StringComparison.Ordinal) || mname.Contains("Source", StringComparison.Ordinal))
                outLines.Add("  方法 " + Describe(rdr, deco, method));
        }
    }
}

void ScanSave3(MetadataReader rdr, SignatureDecoder<string, object?> deco, List<string> outLines)
{
    var wantedTypes = new[] { "StoredSaves", "StoredLocalSave", "ISaveSource", "SaveSource", "SaveStore", "LocalSaveStore", "ISaveStore" };
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (!wantedTypes.Contains(name))
            continue;
        outLines.Add("==== 类型 " + FullName(type) + " ====");
        foreach (var fieldHandle in type.GetFields())
        {
            var field = rdr.GetFieldDefinition(fieldHandle);
            outLines.Add("  字段 " + rdr.GetString(field.Name) + " attrs=" + field.Attributes);
        }
        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            outLines.Add("  属性 " + rdr.GetString(property.Name));
        }
        foreach (var methodHandle in type.GetMethods())
        {
            var method = rdr.GetMethodDefinition(methodHandle);
            var mname = rdr.GetString(method.Name);
            if (mname == ".ctor" || mname.Contains("Source", StringComparison.Ordinal) || mname.Contains("Store", StringComparison.Ordinal))
                outLines.Add("  方法 " + Describe(rdr, deco, method));
        }
    }
}

void ScanSave4(MetadataReader rdr, SignatureDecoder<string, object?> deco, List<string> outLines)
{
    var wantedTypes = new[] { "SaveSelectPanel", "SaveSelectSlot", "SaveSelectEntry", "GameManager", "GameScene", "MainMenu" };
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (!wantedTypes.Contains(name))
            continue;
        outLines.Add("==== 类型 " + FullName(type) + " ====");
        foreach (var fieldHandle in type.GetFields())
        {
            var field = rdr.GetFieldDefinition(fieldHandle);
            outLines.Add("  字段 " + rdr.GetString(field.Name) + " attrs=" + field.Attributes);
        }
        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            outLines.Add("  属性 " + rdr.GetString(property.Name));
        }
        foreach (var methodHandle in type.GetMethods())
        {
            var method = rdr.GetMethodDefinition(methodHandle);
            var mname = rdr.GetString(method.Name);
            if (mname == ".ctor" || mname.Contains("Load", StringComparison.Ordinal) || mname.Contains("Save", StringComparison.Ordinal) || mname.Contains("Game", StringComparison.Ordinal) || mname.Contains("Click", StringComparison.Ordinal) || mname.Contains("Select", StringComparison.Ordinal))
                outLines.Add("  方法 " + Describe(rdr, deco, method));
        }
    }
}

void ScanTryStart(MetadataReader rdr, SignatureDecoder<string, object?> deco, List<string> outLines)
{
    TypeDefinitionHandle? rootHandle = null;
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        if (rdr.GetString(type.Name) == "ActionComponent")
        {
            rootHandle = handle;
            break;
        }
    }

    if (rootHandle == null)
    {
        outLines.Add("没找到 ActionComponent");
        return;
    }

    outLines.Add("根类型 " + FullName(rdr.GetTypeDefinition(rootHandle.Value)));
    var targets = new List<TypeDefinitionHandle> { rootHandle.Value };
    foreach (var handle in rdr.TypeDefinitions)
    {
        if (!handle.Equals(rootHandle.Value) && DerivesFrom(rdr, handle, rootHandle.Value))
            targets.Add(handle);
    }

    outLines.Add("类型数量（含子类）" + targets.Count);

    foreach (var handle in targets)
    {
        var type = rdr.GetTypeDefinition(handle);
        foreach (var methodHandle in type.GetMethods())
        {
            var method = rdr.GetMethodDefinition(methodHandle);
            if (rdr.GetString(method.Name) != "TryStart")
                continue;
            if ((method.Attributes & MethodAttributes.MemberAccessMask) != MethodAttributes.Public)
                continue;
            outLines.Add("候选 " + FullName(type) + "::" + Describe(rdr, deco, method));
        }
    }
}

void ScanStopOption(MetadataReader rdr, SignatureDecoder<string, object?> deco, List<string> outLines)
{
    TypeDefinitionHandle? ifaceHandle = null;
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        if (rdr.GetString(type.Name) == "IStopOption")
        {
            ifaceHandle = handle;
            break;
        }
    }

    if (ifaceHandle == null)
    {
        outLines.Add("没找到 IStopOption");
        return;
    }

    var iface = rdr.GetTypeDefinition(ifaceHandle.Value);
    outLines.Add("接口 " + FullName(iface));
    foreach (var methodHandle in iface.GetMethods())
    {
        var method = rdr.GetMethodDefinition(methodHandle);
        outLines.Add("  接口方法 " + rdr.GetString(method.Name) + " " + Describe(rdr, deco, method));
    }

    outLines.Add("==== IStopOption 公开实现 ====");
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var implements = false;
        foreach (var impl in type.GetInterfaceImplementations())
        {
            var implType = rdr.GetInterfaceImplementation(impl).Interface;
            if (implType.Kind == HandleKind.TypeDefinition && implType.Equals(ifaceHandle))
                implements = true;
            if (implType.Kind == HandleKind.TypeReference)
            {
                var reference = rdr.GetTypeReference((TypeReferenceHandle)implType);
                if (rdr.GetString(reference.Name) == "IStopOption")
                    implements = true;
            }
            if (implType.Kind == HandleKind.TypeSpecification)
            {
                var spec = rdr.GetTypeSpecification((TypeSpecificationHandle)implType);
                var signatureBlob = rdr.GetBlobReader(spec.Signature);
                var decoded = deco.DecodeType(ref signatureBlob, true);
                if (decoded.Contains("IStopOption", StringComparison.Ordinal))
                    implements = true;
            }
        }

        if (!implements)
            continue;
        outLines.Add("实现 " + FullName(type));
        foreach (var methodHandle in type.GetMethods())
        {
            var method = rdr.GetMethodDefinition(methodHandle);
            outLines.Add("  方法 " + rdr.GetString(method.Name) + " " + Describe(rdr, deco, method));
        }

        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            outLines.Add("  属性 " + rdr.GetString(property.Name));
        }
    }

    outLines.Add("==== 类型名含 StopOption ====");
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (!name.Contains("StopOption", StringComparison.Ordinal))
            continue;
        outLines.Add("类型 " + FullName(type) + " attrs=" + type.Attributes);
    }

    outLines.Add("==== 具体 StopOption 详情 ====");
    var wanted = new[] { "ItemCurrencyQuantityStopOption", "LevelStopOption", "BaseRecipeCreationsStopOption", "RecipeCreationsStopOption", "GainProductStopOption", "OwnProductStopOption", "SpendIngredientStopOption", "IngredientsRemainingStopOption" };
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (!wanted.Contains(name))
            continue;
        outLines.Add("类型 " + FullName(type));
        var baseRef = type.BaseType;
        if (!baseRef.IsNil)
        {
            if (baseRef.Kind == HandleKind.TypeDefinition)
                outLines.Add("  基类 " + FullName(rdr.GetTypeDefinition((TypeDefinitionHandle)baseRef)));
            if (baseRef.Kind == HandleKind.TypeReference)
                outLines.Add("  基类 " + RefName(rdr.GetTypeReference((TypeReferenceHandle)baseRef)));
        }

        foreach (var impl in type.GetInterfaceImplementations())
        {
            var implType = rdr.GetInterfaceImplementation(impl).Interface;
            if (implType.Kind == HandleKind.TypeDefinition)
                outLines.Add("  接口 " + FullName(rdr.GetTypeDefinition((TypeDefinitionHandle)implType)));
            if (implType.Kind == HandleKind.TypeReference)
                outLines.Add("  接口 " + RefName(rdr.GetTypeReference((TypeReferenceHandle)implType)));
        }

        foreach (var ctorHandle in type.GetMethods().Where(m => rdr.GetMethodDefinition(m).Attributes.HasFlag(MethodAttributes.SpecialName) && rdr.GetString(rdr.GetMethodDefinition(m).Name) == ".ctor"))
        {
            var ctor = rdr.GetMethodDefinition(ctorHandle);
            outLines.Add("  构造 " + Describe(rdr, deco, ctor));
        }

        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            outLines.Add("  属性 " + rdr.GetString(property.Name));
        }
    }

    outLines.Add("==== ActionUntilXComponent / ActionComponent / ArtisanActionComponent / HerbloreActionComponent 属性 ====");
    var componentNames = new[] { "ActionUntilXComponent", "ActionComponent", "ArtisanActionComponent", "HerbloreActionComponent", "CookingActionComponent" };
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (!componentNames.Contains(name))
            continue;
        outLines.Add("类型 " + FullName(type));
        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            outLines.Add("  属性 " + rdr.GetString(property.Name));
        }
    }

    outLines.Add("==== SetStopFromOption ====");
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        foreach (var methodHandle in type.GetMethods())
        {
            var method = rdr.GetMethodDefinition(methodHandle);
            if (rdr.GetString(method.Name) != "SetStopFromOption")
                continue;
            outLines.Add("声明 " + FullName(type) + "::" + Describe(rdr, deco, method));
        }
    }
}

void ScanRecipe(MetadataReader rdr, SignatureDecoder<string, object?> deco, List<string> outLines)
{
    outLines.Add("==== 类型名含 Recipe（排除 View/Form/UI）====");
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (!name.Contains("Recipe", StringComparison.Ordinal))
            continue;
        if (name.Contains("View", StringComparison.Ordinal) || name.Contains("Form", StringComparison.Ordinal) || name.Contains("UI", StringComparison.Ordinal))
            continue;
        outLines.Add("类型 " + FullName(type));
        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            var pname = rdr.GetString(property.Name);
            if (pname.Contains("Requirement", StringComparison.Ordinal) || pname.Contains("Input", StringComparison.Ordinal)
                || pname.Contains("Item", StringComparison.Ordinal) || pname.Contains("Ingredient", StringComparison.Ordinal)
                || pname.Contains("Resource", StringComparison.Ordinal) || pname.Contains("Cost", StringComparison.Ordinal)
                || pname.Contains("Consume", StringComparison.Ordinal))
                outLines.Add("  属性 " + pname);
        }
    }

    outLines.Add("==== 关键配方类型全部属性（含类型）====");
    var keyRecipes = new[] { "ArtisanRecipe", "CookingRecipe", "GrainMillRecipe", "ActiveCookingRecipe", "ActiveArtisanRecipe", "ActiveCraftingRecipe`2", "ActiveCategorizedRecipe`2", "CookingSelectedRecipeContainer", "ArtisanSelectedRecipeContainer", "WoodcuttingRecipe", "MiningRecipe", "FishingRecipe", "FiremakingRecipe" };
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (!keyRecipes.Contains(name))
            continue;
        outLines.Add("类型 " + FullName(type));
        var baseRef = type.BaseType;
        if (!baseRef.IsNil)
        {
            if (baseRef.Kind == HandleKind.TypeDefinition)
                outLines.Add("  基类 " + FullName(rdr.GetTypeDefinition((TypeDefinitionHandle)baseRef)));
            if (baseRef.Kind == HandleKind.TypeReference)
                outLines.Add("  基类 " + RefName(rdr.GetTypeReference((TypeReferenceHandle)baseRef)));
        }

        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            var pname = rdr.GetString(property.Name);
            var ptype = PropertyType(rdr, deco, property);
            outLines.Add("  属性 " + pname + " : " + ptype);
        }
    }

    outLines.Add("==== Hunting/Agility 命名空间全部类型 ====");
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var space = rdr.GetString(type.Namespace);
        if (!space.Contains("Hunting", StringComparison.Ordinal) && !space.Contains("Agility", StringComparison.Ordinal))
            continue;
        outLines.Add("类型 " + FullName(type));
    }

    outLines.Add("==== 各技能配方类型是否带 Ingredients ====");
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (!name.EndsWith("Recipe", StringComparison.Ordinal) || name.Contains("Json", StringComparison.Ordinal) || name.Contains("Model", StringComparison.Ordinal))
            continue;
        var hasIngredients = false;
        var hasProduct = false;
        foreach (var propertyHandle in type.GetProperties())
        {
            var pname = rdr.GetString(rdr.GetPropertyDefinition(propertyHandle).Name);
            if (pname == "Ingredients")
                hasIngredients = true;
            if (pname is "Product" or "Products")
                hasProduct = true;
        }

        outLines.Add(FullName(type) + " Ingredients=" + hasIngredients + " Product=" + hasProduct);
    }

    outLines.Add("==== CookingRecipe 全部成员 ====");
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        if (rdr.GetString(type.Name) != "CookingRecipe")
            continue;
        outLines.Add("类型 " + FullName(type));
        foreach (var methodHandle in type.GetMethods())
        {
            var method = rdr.GetMethodDefinition(methodHandle);
            outLines.Add("  方法 " + rdr.GetString(method.Name) + " " + Describe(rdr, deco, method));
        }

        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            outLines.Add("  属性 " + rdr.GetString(property.Name) + " : " + PropertyType(rdr, deco, property));
        }

        foreach (var fieldHandle in type.GetFields())
        {
            var field = rdr.GetFieldDefinition(fieldHandle);
            outLines.Add("  字段 " + rdr.GetString(field.Name));
        }
    }

    outLines.Add("==== ItemQuantity / RecipeIngredients.Items 元素类型 ====");
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        var name = rdr.GetString(type.Name);
        if (name is not ("ItemQuantity" or "RecipeIngredients" or "CurrencyQuantity"))
            continue;
        outLines.Add("类型 " + FullName(type));
        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            var pname = rdr.GetString(property.Name);
            var ptype = PropertyType(rdr, deco, property);
            outLines.Add("  属性 " + pname + " : " + ptype);
        }
    }

    outLines.Add("==== ActionComponent 及子类含 Requirement/Input/Ingredient 的属性 ====");
    TypeDefinitionHandle? rootHandle = null;
    foreach (var handle in rdr.TypeDefinitions)
    {
        var type = rdr.GetTypeDefinition(handle);
        if (rdr.GetString(type.Name) == "ActionComponent")
        {
            rootHandle = handle;
            break;
        }
    }

    if (rootHandle == null)
    {
        outLines.Add("没找到 ActionComponent");
        return;
    }

    var targets = new List<TypeDefinitionHandle> { rootHandle.Value };
    foreach (var handle in rdr.TypeDefinitions)
    {
        if (!handle.Equals(rootHandle.Value) && DerivesFrom(rdr, handle, rootHandle.Value))
            targets.Add(handle);
    }

    foreach (var handle in targets)
    {
        var type = rdr.GetTypeDefinition(handle);
        foreach (var propertyHandle in type.GetProperties())
        {
            var property = rdr.GetPropertyDefinition(propertyHandle);
            var pname = rdr.GetString(property.Name);
            if (pname.Contains("Requirement", StringComparison.Ordinal) || pname.Contains("Input", StringComparison.Ordinal)
                || pname.Contains("Ingredient", StringComparison.Ordinal) || pname.Contains("Resource", StringComparison.Ordinal)
                || pname.Contains("Consume", StringComparison.Ordinal))
                outLines.Add(FullName(type) + " 属性 " + pname);
        }
    }
}

bool DerivesFrom(MetadataReader rdr, TypeDefinitionHandle start, TypeDefinitionHandle target)
{
    var seen = new HashSet<TypeDefinitionHandle>();
    var current = start;
    while (!current.IsNil && seen.Add(current))
    {
        var baseRef = rdr.GetTypeDefinition(current).BaseType;
        if (baseRef.IsNil)
            return false;
        switch (baseRef.Kind)
        {
            case HandleKind.TypeDefinition:
                current = (TypeDefinitionHandle)baseRef;
                if (current.Equals(target))
                    return true;
                break;
            case HandleKind.TypeReference:
                return rdr.GetString(rdr.GetTypeReference((TypeReferenceHandle)baseRef).Name)
                    == rdr.GetString(rdr.GetTypeDefinition(target).Name);
            default:
                return false;
        }
    }

    return false;
}

string PropertyType(MetadataReader rdr, SignatureDecoder<string, object?> deco, PropertyDefinition property)
{
    try
    {
        var signature = property.DecodeSignature(new SignatureNames(), (object?)null);
        return signature.ReturnType;
    }
    catch (Exception)
    {
        return "签名未能读出";
    }
}

string Describe(MetadataReader rdr, SignatureDecoder<string, object?> deco, MethodDefinition method)
{
    try
    {
        var blob = rdr.GetBlobReader(method.Signature);
        var sig = deco.DecodeMethodSignature(ref blob);
        return sig.ReturnType + " " + rdr.GetString(method.Name) + "(" + string.Join(", ", sig.ParameterTypes.Select(t => t)) + ")";
    }
    catch (Exception)
    {
        return "签名未能读出";
    }
}

sealed class SignatureNames : ISignatureTypeProvider<string, object?>
{
    public string GetPrimitiveType(PrimitiveTypeCode typeCode) => typeCode switch
    {
        PrimitiveTypeCode.Boolean => "System.Boolean",
        PrimitiveTypeCode.Byte => "System.Byte",
        PrimitiveTypeCode.SByte => "System.SByte",
        PrimitiveTypeCode.Char => "System.Char",
        PrimitiveTypeCode.Int16 => "System.Int16",
        PrimitiveTypeCode.UInt16 => "System.UInt16",
        PrimitiveTypeCode.Int32 => "System.Int32",
        PrimitiveTypeCode.UInt32 => "System.UInt32",
        PrimitiveTypeCode.Int64 => "System.Int64",
        PrimitiveTypeCode.UInt64 => "System.UInt64",
        PrimitiveTypeCode.Single => "System.Single",
        PrimitiveTypeCode.Double => "System.Double",
        PrimitiveTypeCode.IntPtr => "System.IntPtr",
        PrimitiveTypeCode.UIntPtr => "System.UIntPtr",
        PrimitiveTypeCode.Object => "System.Object",
        PrimitiveTypeCode.String => "System.String",
        PrimitiveTypeCode.Void => "System.Void",
        PrimitiveTypeCode.TypedReference => "System.TypedReference",
        _ => typeCode.ToString() ?? "未知",
    };

    public string GetTypeFromDefinition(MetadataReader reader, TypeDefinitionHandle handle, byte rawTypeKind)
    {
        var type = reader.GetTypeDefinition(handle);
        return Join(reader, type.Namespace, type.Name);
    }

    public string GetTypeFromReference(MetadataReader reader, TypeReferenceHandle handle, byte rawTypeKind)
    {
        var type = reader.GetTypeReference(handle);
        return Join(reader, type.Namespace, type.Name);
    }

    public string GetSZArrayType(string elementType) => elementType + "[]";

    public string GetArrayType(string elementType, ArrayShape shape)
        => elementType + "[" + new string(',', Math.Max(0, shape.Rank - 1)) + "]";

    public string GetByReferenceType(string elementType) => elementType + "&";

    public string GetPointerType(string elementType) => elementType + "*";

    public string GetGenericInstantiation(string genericType, ImmutableArray<string> typeArguments)
    {
        var tick = genericType.IndexOf('`');
        var name = tick >= 0 ? genericType[..tick] : genericType;
        return name + "<" + string.Join(", ", typeArguments) + ">";
    }

    public string GetGenericMethodParameter(object? genericContext, int index) => "!!" + index;

    public string GetGenericTypeParameter(object? genericContext, int index) => "!" + index;

    public string GetFunctionPointerType(MethodSignature<string> signature) => "函数指针";

    public string GetModifiedType(string modifier, string unmodifiedType, bool isRequired) => unmodifiedType;

    public string GetPinnedType(string elementType) => elementType;

    public string GetTypeFromSpecification(MetadataReader reader, object? genericContext, TypeSpecificationHandle handle, byte rawTypeKind)
    {
        var spec = reader.GetTypeSpecification(handle);
        var decoder = new SignatureDecoder<string, object?>(this, reader, genericContext);
        var blob = reader.GetBlobReader(spec.Signature);
        return decoder.DecodeType(ref blob, true);
    }

    static string Join(MetadataReader reader, StringHandle space, StringHandle name)
    {
        var typeName = reader.GetString(name).Replace('+', '.');
        var ns = reader.GetString(space);
        return ns.Length == 0 ? typeName : ns + "." + typeName;
    }
}
