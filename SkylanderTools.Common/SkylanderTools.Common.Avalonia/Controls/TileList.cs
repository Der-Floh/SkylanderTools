using System.Collections.Specialized;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Metadata;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Shows items as equally large tiles in as many columns as fit. Only the tiles near the visible part exist, and they take over
/// other items once they aren't needed anymore, so that a long list is as fast as a short one.</summary>
public sealed class TileList : Panel
{
    public static readonly StyledProperty<IReadOnlyList<object>?> ItemsSourceProperty = AvaloniaProperty.Register<TileList, IReadOnlyList<object>?>(nameof(ItemsSource));

    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty = AvaloniaProperty.Register<TileList, IDataTemplate?>(nameof(ItemTemplate));

    public static readonly StyledProperty<object?> CurrentItemProperty = AvaloniaProperty.Register<TileList, object?>(nameof(CurrentItem));

    public static readonly StyledProperty<double> MinTileWidthProperty = AvaloniaProperty.Register<TileList, double>(nameof(MinTileWidth), defaultValue: 100);

    public static readonly StyledProperty<double> TileHeightProperty = AvaloniaProperty.Register<TileList, double>(nameof(TileHeight), defaultValue: 100);

    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<TileList, double>(nameof(Spacing));

    public static readonly DirectProperty<TileList, int> ColumnCountProperty =
        AvaloniaProperty.RegisterDirect<TileList, int>(nameof(ColumnCount), list => list.ColumnCount, defaultBindingMode: BindingMode.OneWayToSource);

    // Rows that exist above and below the visible ones, so that the keyboard can reach them.
    private const int SpareRowCount = 1;

    private double _tileWidth;
    private Rect _viewport;

    static TileList() => AffectsMeasure<TileList>(ItemsSourceProperty, MinTileWidthProperty, TileHeightProperty, SpacingProperty);

    public TileList() => EffectiveViewportChanged += OnViewportChanged;

    /// <summary>The items, each of which may only be there once. A new list starts at its top, while one that only changes stays where it is.</summary>
    public IReadOnlyList<object>? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    [InheritDataTypeFromItems(nameof(ItemsSource))]
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    /// <summary>An item to scroll to whenever it changes.</summary>
    public object? CurrentItem
    {
        get => GetValue(CurrentItemProperty);
        set => SetValue(CurrentItemProperty, value);
    }

    /// <summary>The width that a tile needs at least. A list that is narrower still gets one column.</summary>
    public double MinTileWidth
    {
        get => GetValue(MinTileWidthProperty);
        set => SetValue(MinTileWidthProperty, value);
    }

    public double TileHeight
    {
        get => GetValue(TileHeightProperty);
        set => SetValue(TileHeightProperty, value);
    }

    /// <summary>The room between two tiles.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>How many columns there are right now.</summary>
    public int ColumnCount
    {
        get;
        private set => SetAndRaise(ColumnCountProperty, ref field, value);
    } = 1;

    private IReadOnlyList<object> Items => ItemsSource ?? [];

    private IEnumerable<Tile> Tiles => Children.OfType<Tile>();

    private double RowHeight => TileHeight + Spacing;

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : MinTileWidth;
        ColumnCount = Math.Max(1, (int)((width + Spacing) / (MinTileWidth + Spacing)));
        _tileWidth = Math.Max(0, (width - (Spacing * (ColumnCount - 1))) / ColumnCount);

        ShowVisibleItems();
        foreach (var tile in Tiles.Where(tile => tile.IsVisible))
            tile.Measure(new Size(_tileWidth, TileHeight));

        var rowCount = (Items.Count + ColumnCount - 1) / ColumnCount;
        return new Size(width, Math.Max(0, (rowCount * RowHeight) - Spacing));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var tile in Tiles.Where(tile => tile.IsVisible))
            tile.Arrange(GetBounds(tile.Index));
        return finalSize;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemsSourceProperty)
        {
            Follow(change.OldValue as INotifyCollectionChanged, change.NewValue as INotifyCollectionChanged);
            ScrollToTop();
        }
        else if (change.Property == ItemTemplateProperty)
            Children.Clear();
        else if (change.Property == CurrentItemProperty && CurrentItem is not null)
            Dispatcher.UIThread.Post(ScrollToCurrentItem, DispatcherPriority.Loaded);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.KeyModifiers != KeyModifiers.None || Tiles.FirstOrDefault(tile => tile.IsKeyboardFocusWithin) is not { } focused)
            return;

        var offset = e.Key switch
        {
            Key.Left => -1,
            Key.Right => 1,
            Key.Up => -ColumnCount,
            Key.Down => ColumnCount,
            _ => 0,
        };
        if (offset == 0 || !ScrollTo(focused.Index + offset))
            return;

        UpdateLayout();
        var next = Tiles.First(tile => tile.IsVisible && tile.Index == focused.Index + offset);
        next.GetVisualDescendants().OfType<InputElement>().FirstOrDefault(element => element.Focusable)?.Focus(NavigationMethod.Directional);
        e.Handled = true;
    }

    private void Follow(INotifyCollectionChanged? oldItems, INotifyCollectionChanged? newItems)
    {
        if (oldItems is not null)
            oldItems.CollectionChanged -= OnItemsChanged;
        if (newItems is not null)
            newItems.CollectionChanged += OnItemsChanged;
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e) => InvalidateMeasure();

    private void OnViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        var shown = GetVisibleIndexes();
        _viewport = e.EffectiveViewport;
        if (shown != GetVisibleIndexes())
            InvalidateMeasure();
    }

    // A tile whose item is still visible keeps it, because everything else has to load its content anew.
    private void ShowVisibleItems()
    {
        var known = Tiles.ToDictionary(tile => tile.Content!);
        var missing = new Queue<int>();
        var (start, end) = GetVisibleIndexes();
        for (var index = start; index < end; index++)
        {
            if (known.Remove(Items[index], out var tile))
                tile.Show(index);
            else
                missing.Enqueue(index);
        }

        foreach (var tile in known.Values)
        {
            // The keyboard would lose its place if its tile took over another item.
            if (tile.IsKeyboardFocusWithin && FindIndex(tile.Content!) is >= 0 and var index)
                tile.Show(index);
            else if (missing.TryDequeue(out index))
                tile.Show(index, Items[index]);
            else
                tile.IsVisible = false;
        }

        foreach (var index in missing)
        {
            var tile = new Tile { ContentTemplate = ItemTemplate };
            tile.Show(index, Items[index]);
            Children.Add(tile);
        }
    }

    private (int Start, int End) GetVisibleIndexes()
    {
        var firstRow = Math.Max(0, (int)(_viewport.Top / RowHeight) - SpareRowCount);
        var lastRow = (int)(_viewport.Bottom / RowHeight) + SpareRowCount;
        return (Math.Min(Items.Count, firstRow * ColumnCount), Math.Clamp((lastRow + 1) * ColumnCount, 0, Items.Count));
    }

    private void ScrollToTop()
    {
        this.BringIntoView(new Rect(0, -Margin.Top, 0, 0));

        // The tiles are filled before the new place is reported, and would be filled twice.
        _viewport = _viewport.WithY(Math.Min(0, _viewport.Y));
    }

    // Has to wait for the next layout pass, as a list that was just filled has no size before.
    private void ScrollToCurrentItem()
    {
        if (CurrentItem is not null)
            ScrollTo(FindIndex(CurrentItem));
    }

    private bool ScrollTo(int index)
    {
        if (index < 0 || index >= Items.Count)
            return false;

        this.BringIntoView(GetBounds(index));
        return true;
    }

    private Rect GetBounds(int index)
        => new(index % ColumnCount * (_tileWidth + Spacing), index / ColumnCount * RowHeight, _tileWidth, TileHeight);

    private int FindIndex(object item)
    {
        for (var index = 0; index < Items.Count; index++)
        {
            if (Items[index].Equals(item))
                return index;
        }
        return -1;
    }

    private sealed class Tile : ContentPresenter
    {
        // Makes the Tab key go by the index, as reused tiles are in any order.
        public Tile() => KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Local);

        public int Index
        {
            get;
            private set
            {
                field = value;
                KeyboardNavigation.SetTabIndex(this, value);
            }
        }

        protected override Type StyleKeyOverride => typeof(ContentPresenter);

        public void Show(int index)
        {
            Index = index;
            IsVisible = true;
        }

        public void Show(int index, object item)
        {
            Classes.Clear();
            Content = item;
            Show(index);
        }
    }
}
