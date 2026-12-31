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
    private readonly Dictionary<FigureChip, FigureProgress?> _progress = [];
    private Task _search = Task.CompletedTask;

    /// <inheritdoc/>
    public event Action? Changed;

    /// <inheritdoc/>
    public FigureProgress? Get(FigureChip chip)
    {
        if (!_progress.TryGetValue(chip, out var progress))
            _progress[chip] = progress = Read(chip);
        return progress;
    }

    /// <inheritdoc/>
    public void Refresh(IEnumerable<FigureChip> chips)
    {
        var hasChanged = false;
        foreach (var chip in chips.Where(_progress.ContainsKey).ToList())
        {
            var progress = Read(chip);
            hasChanged |= progress != _progress[chip];
            _progress[chip] = progress;
        }

        if (hasChanged)
            Changed?.Invoke();
    }

    /// <inheritdoc/>
    public Task RefreshAsync() => _search = SearchAfterAsync(_search);

    // The files can be anywhere, for example on a slow drive.
    private async Task SearchAfterAsync(Task previous)
    {
        // Whoever started the previous search deals with its failure.
        await Task.WhenAny(previous);
        try
        {
            var files = await Task.Run(store.Refresh);
            if (files.Count == 0)
                return;

            foreach (var chip in _progress.Keys.Where(chip => files.Contains(chip.File!)).ToList())
                _progress.Remove(chip);
            Changed?.Invoke();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not look for figures in {Folder}", store.Folder);
        }
    }

    private FigureProgress? Read(FigureChip chip)
    {
        try
        {
            return store.Read(chip) switch
            {
                null => null,
                TrapFile { ActiveVillain: { IsEmpty: false } villain } => new FigureProgress(Describe(villain)),
                CreationCrystalFile { HasImaginator: true } crystal => new FigureProgress(Describe(crystal)),
                SkylanderFile skylander when chip.Entry is not SkylanderEntry { Half: SwapForceHalf.Bottom } => new FigureProgress(Level: skylander.Level, Nickname: GetText(skylander.Nickname)),
                VehicleFile vehicle => new FigureProgress(Level: vehicle.Level),
                _ => new FigureProgress(),
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not look into {Path}", chip.File);
            return _progress.GetValueOrDefault(chip);
        }
    }

    private FigureContent Describe(TrappedVillain villain)
        => new(repository.GetVillains().FirstOrDefault(entry => entry.Id == villain.VillainId)?.DisplayName ?? $"Unknown villain (#{villain.VillainId})",
            assetService.GetVillainPicture(villain.VillainId));

    private FigureContent Describe(CreationCrystalFile crystal)
        => new(GetText(crystal.Nickname) ?? GetBattleClass(crystal.Appearance.BattleClass),
            assetService.GetImaginatorPartPicture(CyosField.Head, crystal.Appearance[CyosField.Head]),
            string.Join(" · ", new[] { crystal.EffectiveElement?.ToString(), $"Level {crystal.Level}" }.OfType<string>()));

    private static string? GetText(string? nickname) => string.IsNullOrWhiteSpace(nickname) ? null : nickname.Trim();

    private string GetBattleClass(int id)
        => repository.GetBattleClasses().FirstOrDefault(entry => entry.Id == id && id != 0)?.DisplayName ?? "Imaginator";
}
