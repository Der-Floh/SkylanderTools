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
    private readonly Dictionary<SkyObjectEntry, FigureProgress?> _progress = [];

    /// <inheritdoc/>
    public event Action? Changed;

    /// <inheritdoc/>
    public FigureProgress? Get(SkyObjectEntry entry)
    {
        if (!_progress.TryGetValue(entry, out var progress))
            _progress[entry] = progress = Read(entry);
        return progress;
    }

    /// <inheritdoc/>
    public void Refresh(IEnumerable<SkyObjectEntry> entries)
    {
        var hasChanged = false;
        foreach (var entry in entries.Where(_progress.ContainsKey).ToList())
        {
            var progress = Read(entry);
            hasChanged |= progress != _progress[entry];
            _progress[entry] = progress;
        }

        if (hasChanged)
            Changed?.Invoke();
    }

    private FigureProgress? Read(SkyObjectEntry entry)
    {
        try
        {
            return store.Read(entry) switch
            {
                null => null,
                TrapFile { ActiveVillain: { IsEmpty: false } villain } => new FigureProgress(Describe(villain)),
                CreationCrystalFile { HasImaginator: true } crystal => new FigureProgress(Describe(crystal)),
                SkylanderFile skylander when entry is not SkylanderEntry { Half: SwapForceHalf.Bottom } => new FigureProgress(Level: skylander.Level),
                VehicleFile vehicle => new FigureProgress(Level: vehicle.Level),
                _ => new FigureProgress(),
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not look into {Name}", entry.DisplayName);
            return _progress.GetValueOrDefault(entry);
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
