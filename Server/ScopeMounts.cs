using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Hawks.BlackenedOps;

[Injectable(TypePriority = int.MaxValue)]
public sealed class ScopeMounts(TemplateTable templates) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        BlackVariants.MatchSlots(templates);
        int mounts = 0;
        foreach (var item in templates.Items.Values)
            foreach (var slot in item.Properties?.Slots ?? [])
                foreach (var rule in slot.Properties?.Filters ?? [])
                    if (rule.Filter?.Contains(Ringless.Native) == true)
                    {
                        rule.Filter.Add(Ringless.Variant);
                        mounts++;
                    }
        Console.WriteLine($"[Blackened-Ops] TAC30 No Ring: {mounts} compatible slots");
        return Task.CompletedTask;
    }
}
