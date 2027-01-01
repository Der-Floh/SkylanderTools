using Avalonia.Controls;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>A menu that always shows its current items. The one of Avalonia keeps those that it had when it was opened for the first time, even if its button
/// belongs to something else by now.</summary>
public sealed class ItemsMenuFlyout : MenuFlyout
{
    protected override Control CreatePresenter()
    {
        var presenter = base.CreatePresenter();
        presenter[!ItemsControl.ItemsSourceProperty] = this[!ItemsSourceProperty];
        return presenter;
    }
}
