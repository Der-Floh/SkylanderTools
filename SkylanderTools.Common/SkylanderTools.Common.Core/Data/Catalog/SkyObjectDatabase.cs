using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

namespace SkylanderTools.Common.Core.Data.Catalog;

/// <summary>The deserialized root of database.jsonc - every game's catalog data, in release order.</summary>
public sealed partial class SkyObjectDatabase : ObservableObject
{
    /// <summary>Every game's catalog data, in the order it was released.</summary>
    [ObservableProperty]
    public partial ObservableCollection<SkyObjectGameData> Games { get; set; } = [];
}
