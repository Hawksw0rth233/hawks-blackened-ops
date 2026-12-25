using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace Hawks.BlackenedOps;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 24)]
public sealed class Ringless(CustomItemService custom, TemplateTable templates, TradersTable traders) : IOnLoad
{
    public const string Native = "5b2388675acfc4771e1be0be";
    public const string Variant = "686a04000000000000000401";
    private const string Offer = "686a04000000000000000402";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var entry = templates.Handbook.Items.Single(e => e.Id == Native);
        var price = entry.Price ?? throw new InvalidOperationException("Missing TAC30 price");
        var result = custom.CreateItemFromClone(new()
        {
            ItemTplToClone = Native,
            NewId = Variant,
            NewItemName = "hawks_burris_tac30_no_ring",
            ParentId = templates.Items[Native].Parent,
            HandbookParentId = entry.ParentId,
            HandbookPriceRoubles = price,
            FleaPriceRoubles = templates.Prices.GetValueOrDefault(Native, price),
            AddToHandbook = true,
            AddToFleaPriceDb = true,
            Locales = new Dictionary<string, LocaleDetails>
            {
                ["en"] = new() { Name = "Burris FullField TAC30 1-4x24 30mm riflescope (No Ring)", ShortName = "TAC30 NR", Description = "A TAC30 with the outer red ring removed. The central aiming dot and holdover marks are unchanged." },
                ["ch"] = new() { Name = "Burris FullField TAC30 1-4x24 30毫米瞄准镜（无环版）", ShortName = "TAC30 无环", Description = "去掉了外圈的 TAC30，保留原有的中心红点和分划刻度。" },
                ["jp"] = new() { Name = "Burris FullField TAC30 1-4x24 30mm スコープ（リングなし）", ShortName = "TAC30 NR", Description = "外周の赤いリングを取り除いたTAC30。中央のドットと目盛りはそのまま残してある。" }
            }
        });
        if (!result.Success) throw new InvalidOperationException(string.Join(", ", result.Errors));
        var props = templates.Items[Variant].Properties!;
        props.Prefab = props.Prefab! with { Path = "hawks_rebalance_tac30_no_ring.bundle" };
        var shop = traders.GetTrader("5c0647fdd443bc2504c2d371")!.Assort;
        var stock = shop.Items.First(i => i.Template == Native && i.ParentId == "hideout");
        shop.Items.Add(stock with { Id = Offer, Template = Variant, Upd = stock.Upd is null ? null : stock.Upd with { } });
        shop.BarterScheme[Offer] = shop.BarterScheme[stock.Id];
        shop.LoyalLevelItems[Offer] = shop.LoyalLevelItems[stock.Id];
        Console.WriteLine($"[Blackened-Ops] TAC30 No Ring: Jaeger LL{shop.LoyalLevelItems[Offer]}, stock={templates.Items[Native].Properties!.Prefab!.Path}");
        return Task.CompletedTask;
    }
}
