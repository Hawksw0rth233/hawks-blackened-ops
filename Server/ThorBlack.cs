using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace Hawks.BlackenedOps;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 23)]
public sealed class ThorBlack(CustomItemService customItems, TemplateTable templates,
    GlobalTable globals, LocaleTable locales) : IOnLoad
{
    private const string Native = "60a283193cb70855c43a381d";
    private const string NativePreset = "65766b46303700411c0242f8";
    private const string Black = "686a04000000000000000301";
    private const string PresetId = "686a04000000000000000302";
    private const string PresetRoot = "686a04000000000000000304";
    private const string Bundle = "hawks/thor_black/thor_integrated_carrier_black.bundle";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var nativePreset = globals.ItemPresets[NativePreset];
        var handbook = templates.Handbook.Items.Single(entry => entry.Id == Native);
        var basePrice = handbook.Price ?? throw new InvalidOperationException("Missing THOR handbook price.");

        var result = customItems.CreateItemFromClone(new()
        {
            ItemTplToClone = Native,
            NewId = Black,
            NewItemName = "item_equipment_armor_thor_integrated_carrier_black",
            ParentId = templates.Items[Native].Parent,
            HandbookParentId = handbook.ParentId,
            HandbookPriceRoubles = basePrice,
            FleaPriceRoubles = templates.Prices.GetValueOrDefault(Native, basePrice),
            AddToHandbook = true,
            AddToFleaPriceDb = true,
            Locales = new Dictionary<string, LocaleDetails>()
        });
        if (!result.Success)
            throw new InvalidOperationException(string.Join(", ", result.Errors));
        templates.Items[Black].Properties!.Prefab = new Prefab { Path = Bundle, Rcid = "" };

        foreach (var (lang, suffix) in new[] { ("en", " (Black)"), ("ch", "（黑色）"), ("jp", "（ブラック）") })
        {
            locales.Global[lang].AddTransformer(data =>
            {
                data![Black + " Name"] = data[Native + " Name"] + suffix;
                data[Black + " ShortName"] = data[Native + " ShortName"] + suffix;
                data[Black + " Description"] = data[Native + " Description"];
                return data;
            });
        }

        globals.ItemPresets.Add(PresetId, CreatePreset(nativePreset));

        AddBlackRig();
        AddBlackA18();
        return Task.CompletedTask;
    }

    private void AddBlackRig()
    {
        const string native = "5e9db13186f7742f845ee9d3";
        const string black = "686a04000000000000000351";
        var handbook = templates.Handbook.Items.Single(entry => entry.Id == native);
        var price = handbook.Price ?? throw new InvalidOperationException("Missing LBT handbook price.");
        var result = customItems.CreateItemFromClone(new()
        {
            ItemTplToClone = native,
            NewId = black,
            NewItemName = "item_equipment_rig_lbt_1961a_black",
            ParentId = templates.Items[native].Parent,
            HandbookParentId = handbook.ParentId,
            HandbookPriceRoubles = price,
            FleaPriceRoubles = templates.Prices.GetValueOrDefault(native, price),
            AddToHandbook = true,
            AddToFleaPriceDb = true,
            Locales = new Dictionary<string, LocaleDetails>()
        });
        if (!result.Success)
            throw new InvalidOperationException(string.Join(", ", result.Errors));
        templates.Items[black].Properties!.Prefab = new Prefab
        {
            Path = "hawks/lbt_black/lbt_1961a_black.bundle",
            Rcid = ""
        };

        foreach (var (lang, oldColor, newColor) in new[]
        {
            ("en", " (MAS Grey)", " (Black)"),
            ("ch", "（MAS 灰色）", "（黑色）"),
            ("jp", " (MAS Grey)", "（ブラック）")
        })
        {
            locales.Global[lang].AddTransformer(data =>
            {
                var nativeName = data![native + " Name"];
                var baseName = nativeName.EndsWith(oldColor, StringComparison.Ordinal)
                    ? nativeName[..^oldColor.Length] : nativeName;
                data[black + " Name"] = baseName + newColor;
                data[black + " ShortName"] = data[native + " ShortName"] + newColor;
                data[black + " Description"] = data[native + " Description"];
                return data;
            });
        }

    }

    private void AddBlackA18()
    {
        const string native = "5d5d87f786f77427997cfaef";
        const string black = "686a04000000000000000361";
        const string preset = "686a04000000000000000362";
        const string root = "686a04000000000000000363";
        var entry = templates.Handbook.Items.Single(item => item.Id == native);
        var price = entry.Price ?? throw new InvalidOperationException("Missing A18 handbook price.");
        var result = customItems.CreateItemFromClone(new()
        {
            ItemTplToClone = native,
            NewId = black,
            NewItemName = "item_equipment_armor_ars_arma_a18_black",
            ParentId = templates.Items[native].Parent,
            HandbookParentId = entry.ParentId,
            HandbookPriceRoubles = price,
            FleaPriceRoubles = templates.Prices.GetValueOrDefault(native, price),
            AddToHandbook = true,
            AddToFleaPriceDb = true,
            Locales = new Dictionary<string, LocaleDetails>()
        });
        if (!result.Success)
            throw new InvalidOperationException(string.Join(", ", result.Errors));
        templates.Items[black].Properties!.Prefab = new Prefab
        {
            Path = "hawks/a18_black/a18_skanda_black.bundle",
            Rcid = ""
        };

        foreach (var (language, pattern, color) in new[]
        {
            ("en", " (MultiCam)", " (Black)"),
            ("ch", "（复合迷彩）", "（黑色）"),
            ("jp", " (マルチカム)", "（ブラック）")
        })
        {
            locales.Global[language].AddTransformer(data =>
            {
                data![black + " Name"] = data[native + " Name"].Replace(pattern, color);
                data[black + " ShortName"] = data[native + " ShortName"] + color;
                data[black + " Description"] = data[native + " Description"];
                return data;
            });
        }

        var original = globals.ItemPresets["6571960bacb85662e7024c23"];
        globals.ItemPresets.Add(preset, original with
        {
            Id = preset,
            Parent = root,
            Encyclopedia = black,
            Name = "Ars Arma A18 Skanda plate carrier (Black)",
            Items = CopyArmorTree(original.Items, root, 0x370, native, black)
        });
    }

    private static Preset CreatePreset(Preset original) => original with
    {
        Id = PresetId,
        Parent = PresetRoot,
        Encyclopedia = Black,
        Name = "NFM THOR Integrated Carrier body armor (Black)",
        Items = CopyArmorTree(original.Items, PresetRoot, 0x320)
    };

    private static List<Item> CopyArmorTree(List<Item> source, MongoId newRoot, int childPrefix, string native = Native, string black = Black)
    {
        var root = source.Single(item => item.Template == native);
        var ids = source.Where(item => item.Id != root.Id)
            .Select((item, index) => (item.Id, NewId: new MongoId($"686a0400000000000000{childPrefix + index:x4}")))
            .ToDictionary(pair => pair.Id, pair => pair.NewId);
        ids.Add(root.Id, newRoot);
        return source.Select(item => item with
        {
            Id = ids[item.Id],
            Template = item.Id == root.Id ? new MongoId(black) : item.Template,
            ParentId = item.ParentId != null && item.Id != root.Id
                ? ids[new MongoId(item.ParentId)].ToString()
                : item.ParentId
        }).ToList();
    }
}
