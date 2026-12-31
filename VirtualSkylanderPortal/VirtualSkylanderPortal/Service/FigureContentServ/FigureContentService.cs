using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Service.FigureContentServ;

/// <inheritdoc cref="IFigureContentService"/>
/// <summary>Creates the service.</summary>
/// <param name="store">Provides the files of the figures.</param>
/// <param name="repository">Names the villains and the battle classes.</param>
/// <param name="assetService">Finds the pictures.</param>
/// <param name="logger">Records files that can't be read.</param>
public sealed class FigureContentService(
    IVirtualFigureStore store,
    ISkylanderRepository repository,
    ISkyAssetService assetService,
    ILogger<FigureContentService> logger) : IFigureContentService
{
    private readonly Dictionary<SkyObjectEntry, FigureContent?> _contents = [];

    /// <inheritdoc/>
    public event Action? Changed;

    /// <inheritdoc/>
    public FigureContent? Get(SkyObjectEntry entry)
    {
        if (CanHoldSomebody(entry) && !_contents.ContainsKey(entry))
            _contents[entry] = Read(entry);
        return _contents.GetValueOrDefault(entry);
    }

    /// <inheritdoc/>
    public void Refresh(IEnumerable<SkyObjectEntry> entries)
    {
        var hasChanged = false;
        foreach (var entry in entries.Where(_contents.ContainsKey).ToList())
        {
            var content = Read(entry);
            hasChanged |= content != _contents[entry];
            _contents[entry] = content;
        }

        if (hasChanged)
            Changed?.Invoke();
    }

    private static bool CanHoldSomebody(SkyObjectEntry entry) => entry is TrapEntry or CreationCrystalEntry;

    private FigureContent? Read(SkyObjectEntry entry)
    {
        try
        {
            return store.Read(entry) switch
            {
                TrapFile { ActiveVillain: { IsEmpty: false } villain } => Describe(villain),
                CreationCrystalFile { HasImaginator: true } crystal => Describe(crystal),
                _ => null,
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not look into {Name}", entry.DisplayName);
            return _contents.GetValueOrDefault(entry);
        }
    }

    private FigureContent Describe(TrappedVillain villain)
        => new(repository.GetVillains().FirstOrDefault(entry => entry.Id == villain.VillainId)?.DisplayName ?? $"Unknown villain (#{villain.VillainId})",
            assetService.GetVillainPicture(villain.VillainId));

    private FigureContent Describe(CreationCrystalFile crystal)
        => new(string.IsNullOrWhiteSpace(crystal.Nickname) ? GetBattleClass(crystal.Appearance.BattleClass) : crystal.Nickname,
            assetService.GetImaginatorPartPicture(CyosField.Head, crystal.Appearance[CyosField.Head]),
            string.Join(" · ", new[] { crystal.EffectiveElement?.ToString(), $"Level {crystal.Level}" }.OfType<string>()));

    private string GetBattleClass(int id)
        => repository.GetBattleClasses().FirstOrDefault(entry => entry.Id == id && id != 0)?.DisplayName ?? "Imaginator";
}
