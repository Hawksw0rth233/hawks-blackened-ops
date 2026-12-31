using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace Hawks.BlackenedOps;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 25)]
public sealed class BlackVariants(CustomItemService custom, TemplateTable templates, GlobalTable globals,
    TradersTable traders, LocaleTable locales) : IOnLoad
{
    private static readonly string[] Native = [
        "6567e7681265c8a131069b0f", "61605d88ffa6e502ac5e7eeb", "5cadc190ae921500103bb3b6",
        "5cadc55cae921500103bb3be", "5cadc431ae921500113bb8d5", "5cadc1c6ae9215000f2775a4",
        "5cadc390ae921500126a77f1", "5cadc2e0ae9215051e1c21e7",
        "65290f395ae2ae97b80fdf2d", // SPEAR
        "5fc3f2d5900b1d5091531e57", // Vector 9x19
        "6275303a9f372d6ea97f9ec7", // M32A1
        "652911675ae2ae97b80fdf3c", // RAPG
        "65293c38fc460e50a509cb25", // L7AWM 20
        "6529119424cbe3c74a05e5bb", // SPEAR upper
        "6567e751a715f85433025998", // ALPHA4
        "652911e650dc782999054b9d", // SLX68
        "652910ef50dc782999054b97", // SPEAR handguard
        "6529366450dc782999054ba0", // LPT
        "6529370c405a5f51dd023db8", // SL-K
        "6529109524cbe3c74a05e5b7", // SPEAR charging handle
        "571659bb2459771fb2755a12", // ECS
        "627bce33f21bc425b06ab967", // M32A1 cylinder
        "5c488a752e221602b412af63",
        "627e14b21713922ded6f2c15",
        "588892092459774ac91d4b11",
        "628120fd5631d45211793c9f",
        "62811e2510e26c1f344e6554",
        "62811f828193841aca4a45c3",
        "6281204f308cb521f87a8f9b",
        "6281209662cba23f6c4d7a19",
        "628120c21d5df4475f46a337",
        "628120d309427b40ab14e76d",
        "628120dd308cb521f87a8fa1",
        "6281212a09427b40ab14e770",
        "62811fbf09427b40ab14e767",
        "62811cd7308cb521f87a8f99",
        "5888945a2459774bf43ba385",
        "58889c7324597754281f9439",
        "58889d0c2459775bc215d981",
        "628121434fa03b6b6c35dc6a",
        "5c0558060db834001b735271" // GPNVG-18
    ];
    private static MongoId Id(int n) => new($"686a0400000000000000{0x600 + n:x4}");
    private static MongoId Variant(int index) => Id(index < 8 ? index : 0x100 + index - 8);
    private static readonly Dictionary<MongoId, MongoId> Colors = Native
        .Select((key, index) => (Key: new MongoId(key), Value: Variant(index))).ToDictionary(p => p.Key, p => p.Value);

    private static readonly Dictionary<MongoId, MongoId> Furnished = new(Colors)
    {
        ["5c48a2c22e221602b313fb6c"] = "5dcbd6dddbd3d91b3e5468de",
        ["5c48a14f2e2216152006edd7"] = "5dcbd6b46ec07c0c4347a564",
        ["57c55f172459772d27602381"] = "57c55efc2459772d2c6271e7"
    };

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        for (int i = 0; i < Native.Length; i++) Register(i);
        AddBuild(2, "5d3f0bc986f7743cb332abdc", "M9A3", 0x10, 0x20);
        AddBuild(8, "657eb3773271d8578610fe28", "MCX-SPEAR", 0x180, 0x200);
        AddBuild(9, "5fd251c90d9c95034825edb5", "Vector 9x19", 0x181, 0x240);
        AddBuild(10, "629744d002667c48a467e9f9", "M32A1", 0x182, 0x280);
        AddBuild(22, "5c98bd7386f7740cfb15654e", "MDR 5.56x45", 0x183, 0x2c0);
        AddBuild(23, "62973e474bb5ab23071c2a70", "AXMC", 0x184, 0x300);
        AddBuild(24, "59e8d2b386f77445830dd299", "DVL-10 Saboteur", 0x185, 0x340);
        RegisterSales();
        Console.WriteLine($"[Blackened-Ops] {Colors.Count} black templates, 7 default builds");
        return Task.CompletedTask;
    }

    private void AddBuild(int index, string presetId, string name, int buildId, int firstPart)
    {
        var group = globals.Configuration.Mastering?.FirstOrDefault(g => g.Templates?.Contains(Native[index]) == true);
        if (group?.Templates != null && !group.Templates.Contains(Variant(index)))
            group.Templates = [.. group.Templates, Variant(index)];
        var preset = globals.ItemPresets[presetId];
        foreach (var locale in locales.Global.Values)
            locale.AddTransformer(data =>
            {
                if (data != null)
                    data[Id(buildId).ToString()] = data.GetValueOrDefault(presetId, name);
                return data;
            });
        var root = preset.Items.Single(i => i.Template == Native[index]);
        var ids = preset.Items.Select((i, n) => (i.Id, Copy: Id(firstPart + n))).ToDictionary(p => p.Id, p => p.Copy);
        var parts = preset.Items.Select(i => i with
        {
            Id = ids[i.Id],
            Template = (index is 22 or 24 ? Furnished : Colors).GetValueOrDefault(i.Template, i.Template),
            ParentId = i.Id == root.Id ? null : ids[new MongoId(i.ParentId!)].ToString()
        }).ToList();
        globals.ItemPresets.Add(Id(buildId), preset with
        {
            Id = Id(buildId),
            Parent = ids[root.Id],
            Encyclopedia = Variant(index),
            Name = $"{name} (Black) default",
            Items = parts
        });

    }

    private static string Label(string text, int index, string suffix)
    {
        if (index is 11 or 17 or 18 or 20)
            text = System.Text.RegularExpressions.Regex.Replace(text, @"( *[(（](Coyote Tan|コヨーテタン|黄褐色|FDE)[)）]| FDE)$", "");
        return text + suffix;
    }

    private void Register(int index)
    {
        var source = Native[index];
        var id = Variant(index);
        var entry = templates.Handbook.Items.First(i => i.Id == source);
        var price = entry.Price ?? throw new InvalidOperationException(source);
        var result = custom.CreateItemFromClone(new()
        {
            ItemTplToClone = source,
            NewId = id,
            NewItemName = templates.Items[source].Name + "_hawks_black",
            ParentId = templates.Items[source].Parent,
            HandbookParentId = entry.ParentId,
            HandbookPriceRoubles = price,
            FleaPriceRoubles = templates.Prices.GetValueOrDefault(source, price),
            AddToHandbook = true,
            AddToFleaPriceDb = true,
            Locales = new Dictionary<string, LocaleDetails>()
        });
        if (!result.Success) throw new InvalidOperationException(string.Join(", ", result.Errors));
        var props = templates.Items[id].Properties!;
        props.Prefab = props.Prefab! with { Path = $"hawks/finishes/black_{index}.bundle" };
        foreach (var (lang, suffix) in new[] { ("en", " (Black)"), ("ch", "（黑色）"), ("jp", "（ブラック）") })
            locales.Global[lang].AddTransformer(data =>
            {
                data![id + " Name"] = Label(data[source + " Name"], index, suffix);
                data[id + " ShortName"] = Label(data[source + " ShortName"], index, suffix);
                data[id + " Description"] = data[source + " Description"];
                return data;
            });
    }

    private const string Peacekeeper = "5935c25fb3acc3127c3d8cd9";
    private const string Mechanic = "5a7c2eca46aef81a7ca2145d";
    private const string Skier = "58330581ace78e27b8b10cee";
    private const string Ragman = "5ac3b934156ae10c4430e83c";
    private const string Jaeger = "5c0647fdd443bc2504c2d371";
    private const string RefTrader = "6617beeaa9cfa777ca915b7c";

    private void RegisterSales()
    {
        var variants = new Dictionary<MongoId, MongoId>(Colors)
        {
            ["60a283193cb70855c43a381d"] = "686a04000000000000000301",
            ["5e9db13186f7742f845ee9d3"] = "686a04000000000000000351"
        };
        foreach (var traderId in new[] { Peacekeeper, Skier, Jaeger, Ragman, RefTrader })
        {
            var trader = traders.GetTrader(traderId);
            if (trader?.Assort is not { } shop) continue;
            var children = shop.Items.ToLookup(i => i.ParentId);
            foreach (var root in children["hideout"].Where(i => variants.ContainsKey(i.Template)))
            {
                if (!shop.BarterScheme.TryGetValue(root.Id, out var payment) ||
                    !shop.LoyalLevelItems.TryGetValue(root.Id, out var level)) continue;
                var offer = root.Template.ToString() switch
                {
                    "5cadc190ae921500103bb3b6" => Id(0x32),
                    "5cadc2e0ae9215051e1c21e7" => Id(0x37),
                    "61605d88ffa6e502ac5e7eeb" => Id(0x31),
                    "60a283193cb70855c43a381d" => new MongoId("686a04000000000000000303"),
                    "5e9db13186f7742f845ee9d3" => new MongoId("686a04000000000000000352"),
                    _ => SaleId(root.Id, root.Id)
                };
                // Copy the actual trader build, including Ref's different SPEAR attachments.
                var tree = new List<Item> { root };
                for (int n = 0; n < tree.Count; n++)
                    tree.AddRange(children[tree[n].Id.ToString()]);
                if (root.Template == Native[24] && !tree.Any(i => i.Template == Native[36])) continue;
                AddTree(shop.Items, tree, root.Id, offer,
                    root.Template == Native[22] || root.Template == Native[24] ? Furnished : variants);
                shop.BarterScheme[offer] = payment.Select(row => row.Select(x => x with { }).ToList()).ToList();
                shop.LoyalLevelItems[offer] = level;
                if (trader.QuestAssort != null)
                    foreach (var gates in trader.QuestAssort.Values)
                        if (gates.TryGetValue(root.Id, out var quest)) gates[offer] = quest;
            }
        }

        Cash(Mechanic, 4, Variant(8), Id(0x180), mirrorUsd: true);
        Cash(Mechanic, 4, Variant(10), Id(0x182));
        Cash(Mechanic, 4, Variant(21));
        Cash(Mechanic, 4, Variant(0));
        Cash(Ragman, 3, "686a04000000000000000361", "686a04000000000000000362");
        for (int i = 3; i <= 6; i++) Cash(Mechanic, 1, Variant(i));
    }

    private static MongoId SaleId(MongoId offer, MongoId node)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes($"hawks.finishes/{offer}/{node}");
        return new MongoId("686a04" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(bytes))[..18]);
    }

    private static void AddTree(List<Item> target, IEnumerable<Item> tree, MongoId root,
        MongoId offer, Dictionary<MongoId, MongoId> variants)
    {
        foreach (var item in tree)
        {
            bool top = item.Id == root;
            var parent = top ? root : new MongoId(item.ParentId!);
            target.Add(item with
            {
                Id = top ? offer : SaleId(offer, item.Id),
                Template = variants.GetValueOrDefault(item.Template, item.Template),
                ParentId = top ? "hideout" : parent == root ? offer.ToString() : SaleId(offer, parent).ToString(),
                SlotId = top ? "hideout" : item.SlotId,
                Upd = item.Upd == null ? null : item.Upd with { }
            });
        }
    }

    private void Cash(string trader, int level, MongoId template, MongoId? presetId = null, bool mirrorUsd = false)
    {
        var shop = traders.GetTrader(trader)!.Assort;
        var offer = SaleId(template, template);
        List<Item> parts = presetId.HasValue ? globals.ItemPresets[presetId.Value].Items.ToList()
            : [new Item { Id = template, Template = template }];
        var root = parts.Single(i => i.Template == template);
        var price = parts.Sum(i => templates.Handbook.Items.First(x => x.Id == i.Template).Price
            ?? throw new InvalidOperationException(i.Template.ToString()));
        AddTree(shop.Items, parts, root.Id, offer, Colors);
        shop.Items.Single(i => i.Id == offer).Upd = (root.Upd ?? new()) with
        {
            StackObjectsCount = 5,
            BuyRestrictionCurrent = 0,
            BuyRestrictionMax = presetId.HasValue ? 1 : 5
        };
        shop.LoyalLevelItems[offer] = level;
        if (mirrorUsd)
        {
            var original = traders.GetTrader(Peacekeeper)!.Assort;
            var sale = original.Items.FirstOrDefault(i => i.ParentId == "hideout" &&
                i.Template == Native[8] && original.BarterScheme.TryGetValue(i.Id, out var terms) &&
                terms.Any(row => row.Count == 1 && row[0].Template == "5696686a4bdc2da3298b456a"));
            if (sale != null)
            {
                shop.BarterScheme[offer] = original.BarterScheme[sale.Id]
                    .Where(row => row.Count == 1 && row[0].Template == "5696686a4bdc2da3298b456a")
                    .Select(row => row.Select(x => x with { }).ToList()).ToList();
                return;
            }
        }
        shop.BarterScheme[offer] = [[new() { Template = "5449016a4bdc2d6f028b456f", Count = price }]];
    }


    internal static void MatchSlots(TemplateTable templates)
    {
        MongoId quad = "5c0558060db834001b735271";
        var black = Colors[quad];
        foreach (var item in templates.Items.Values)
        {
            if (item.Properties?.ConflictingItems is { } conflicts && conflicts.Contains(quad) && !conflicts.Contains(black))
                item.Properties.ConflictingItems = [.. conflicts, black];
            foreach (var slot in item.Properties?.Slots ?? [])
                foreach (var rule in slot.Properties?.Filters ?? [])
                    foreach (var (native, variant) in Colors)
                    {
                        if (rule.Filter?.Contains(native) == true && !rule.Filter.Contains(variant)) rule.Filter.Add(variant);
                    }
        }
    }
}
