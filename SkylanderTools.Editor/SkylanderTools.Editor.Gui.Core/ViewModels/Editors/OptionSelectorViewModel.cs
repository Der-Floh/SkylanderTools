using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

/// <summary>A dropdown for a figure value that stands for a catalog entry.</summary>
public sealed partial class OptionSelectorViewModel : ObservableObject
{
    private readonly IReadOnlyList<FigureOption> _knownOptions;
    private readonly Func<int> _readId;
    private readonly Action<int> _writeId;

    /// <summary>The choices. A value that the catalog doesn't know gets a choice of its own, so it is
    /// neither hidden nor lost.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<FigureOption> Options { get; private set; }

    /// <summary>The choice that matches the figure's value.</summary>
    public FigureOption? Selected
    {
        get => Options.FirstOrDefault(option => option.Id == _readId());
        set
        {
            // The dropdown reports null while its choices are being replaced.
            if (value is null || value.Id == _readId())
                return;

            _writeId(value.Id);
            OnPropertyChanged();
        }
    }

    /// <summary>Creates the dropdown.</summary>
    /// <param name="options">The choices from the catalog.</param>
    /// <param name="readId">Reads the figure's value.</param>
    /// <param name="writeId">Changes the figure's value.</param>
    public OptionSelectorViewModel(IReadOnlyList<FigureOption> options, Func<int> readId, Action<int> writeId)
    {
        _knownOptions = options;
        _readId = readId;
        _writeId = writeId;
        Options = IncludeCurrentValue();
    }

    /// <summary>Shows the figure's value again after it was changed elsewhere.</summary>
    public void Refresh()
    {
        Options = IncludeCurrentValue();
        OnPropertyChanged(nameof(Selected));
    }

    private IReadOnlyList<FigureOption> IncludeCurrentValue()
    {
        var id = _readId();
        return _knownOptions.Any(option => option.Id == id)
            ? _knownOptions
            : [.. _knownOptions, new FigureOption(id, $"Unknown (#{id})")];
    }
}
