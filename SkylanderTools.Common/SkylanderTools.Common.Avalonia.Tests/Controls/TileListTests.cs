using System.Collections.ObjectModel;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using SkylanderTools.Common.Avalonia.Controls;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Controls;

public sealed class TileListTests
{
    private static readonly IReadOnlyList<Item> Items = [.. Enumerable.Range(0, 500).Select(number => new Item(number))];

    private int _createdTiles;

    [AvaloniaFact]
    public void Tiles_AreInEqualColumnsAndOnlyNearTheVisiblePart()
    {
        var (window, list, scroller) = Show(Items);

        Assert.Equal(4, list.ColumnCount);
        Assert.Equal((125 * 60) - 10, scroller.Extent.Height);
        Assert.Equal(Enumerable.Range(0, 28), GetShownNumbers(window));
        AssertTilesAreInPlace(window, list);

        window.Width = 330;
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(3, list.ColumnCount);
        AssertTilesAreInPlace(window, list);
    }

    [AvaloniaFact]
    public void Scrolling_ReusesTheTiles()
    {
        var (window, list, scroller) = Show(Items);
        scroller.Offset = new Vector(0, 600);
        Dispatcher.UIThread.RunJobs();
        var created = _createdTiles;

        foreach (var offset in new[] { 3000, 3050, 7000, 1234, 0, double.MaxValue })
        {
            scroller.Offset = new Vector(0, offset);
            Dispatcher.UIThread.RunJobs();
            AssertTilesAreInPlace(window, list);
            var firstRow = (int)(scroller.Offset.Y / 60);
            Assert.Superset(Enumerable.Range(firstRow * 4, 20).ToHashSet(), GetShownNumbers(window).ToHashSet());
        }

        Assert.InRange(_createdTiles, created, created + 4);
        Assert.Contains(499, GetShownNumbers(window));
    }

    [AvaloniaFact]
    public void ANewList_KeepsTheTilesOfItsItemsAndStartsAtTheTop()
    {
        var (window, list, scroller) = Show(Items);
        scroller.Offset = new Vector(0, 300);
        Dispatcher.UIThread.RunJobs();
        var tile = GetButton(window, 30);

        list.ItemsSource = [.. Items.Where(item => item.Number % 10 == 0)];
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(0, scroller.Offset.Y);
        Assert.Same(tile, GetButton(window, 30));
        Assert.Equal(Enumerable.Range(0, 28).Select(index => index * 10), GetShownNumbers(window));
        AssertTilesAreInPlace(window, list);

        list.ItemsSource = [];
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(GetShownNumbers(window));
        Assert.Equal(0, list.DesiredSize.Height);
    }

    [AvaloniaFact]
    public void AListThatChanges_StaysWhereItIs()
    {
        var items = new ObservableCollection<Item>(Items);
        var (window, list, scroller) = Show(items);
        scroller.Offset = new Vector(0, 300);
        Dispatcher.UIThread.RunJobs();
        var tile = GetButton(window, 30);

        items.Insert(25, new Item(1000));
        items.RemoveAt(40);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(300, scroller.Offset.Y);
        Assert.Contains(1000, GetShownNumbers(window));
        Assert.Same(tile, GetButton(window, 30));
        AssertTilesAreInPlace(window, list);

        list.ItemsSource = Items;
        items.Clear();
        Dispatcher.UIThread.RunJobs();
        Assert.Contains(0, GetShownNumbers(window));
    }

    [AvaloniaFact]
    public void TheCurrentItem_IsScrolledTo()
    {
        var (window, list, scroller) = Show(Items);

        list.CurrentItem = Items[250];
        Dispatcher.UIThread.RunJobs();
        Assert.InRange(GetButton(window, 250).TranslatePoint(default, scroller)!.Value.Y, 0, scroller.Viewport.Height - 50);

        var offset = scroller.Offset;
        list.CurrentItem = Items[249];
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(offset, scroller.Offset);

        list.CurrentItem = new Item(-1);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(offset, scroller.Offset);
    }

    [AvaloniaFact]
    public void ArrowKeys_MoveThroughTheWholeList()
    {
        var (window, _, scroller) = Show(Items);
        GetButton(window, 0).Focus();

        Press(PhysicalKey.ArrowRight, 1);
        Press(PhysicalKey.ArrowDown, 5);
        Press(PhysicalKey.ArrowLeft, 4);
        Press(PhysicalKey.ArrowUp, 0);
        Press(PhysicalKey.ArrowUp, 0);
        for (var row = 1; row < 125; row++)
            Press(PhysicalKey.ArrowDown, row * 4);
        Press(PhysicalKey.ArrowDown, 496);
        Assert.Equal(scroller.ScrollBarMaximum.Y, scroller.Offset.Y);

        void Press(PhysicalKey key, int expectedNumber)
        {
            window.KeyPressQwerty(key, RawInputModifiers.None);
            var focused = Assert.IsType<Button>(window.FocusManager!.GetFocusedElement());
            Assert.Equal(expectedNumber, ((Item)focused.DataContext!).Number);
            Assert.InRange(focused.TranslatePoint(default, scroller)!.Value.Y, 0, scroller.Viewport.Height - 50);
        }
    }

    [AvaloniaFact]
    public void Tab_FollowsTheOrderOfTheItems()
    {
        var (window, _, scroller) = Show(Items);
        foreach (var offset in new[] { 1000, 940, 1300, 1240 })
        {
            scroller.Offset = new Vector(0, offset);
            Dispatcher.UIThread.RunJobs();
        }

        GetButton(window, 84).Focus();
        for (var number = 85; number < 130; number++)
        {
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
            Assert.Equal(number, GetFocusedNumber(window));
        }
        for (var number = 128; number > 60; number--)
        {
            window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.Shift);
            Assert.Equal(number, GetFocusedNumber(window));
        }
    }

    [AvaloniaFact]
    public void TheFocusedTile_KeepsItsItemWhileItIsOutOfSight()
    {
        var (window, list, scroller) = Show(Items);
        var button = GetButton(window, 5);
        button.Focus();

        scroller.Offset = new Vector(0, 5000);
        Dispatcher.UIThread.RunJobs();
        Assert.True(button.IsFocused);
        Assert.Equal(Items[5], button.DataContext);
        AssertTilesAreInPlace(window, list);

        list.ItemsSource = [.. Items.Skip(100)];
        Dispatcher.UIThread.RunJobs();
        Assert.DoesNotContain(5, GetShownNumbers(window));
        AssertTilesAreInPlace(window, list);
    }

    [AvaloniaFact]
    public void ColumnCount_IsWrittenToItsBinding()
    {
        var target = new Border();
        var list = new TileList { ItemsSource = Items, MinTileWidth = 100, TileHeight = 50, Spacing = 10 };
        list.Bind(TileList.ColumnCountProperty, new Binding(nameof(Control.Tag)) { Source = target });

        list.Measure(new Size(540, 300));

        Assert.Equal(5, target.Tag);
    }

    private (Window Window, TileList List, ScrollViewer Scroller) Show(IReadOnlyList<Item> items)
    {
        var list = new TileList
        {
            ItemsSource = items,
            MinTileWidth = 100,
            TileHeight = 50,
            Spacing = 10,
            ItemTemplate = new FuncDataTemplate<Item>((_, _) =>
            {
                _createdTiles++;
                return new Button { [!ContentControl.ContentProperty] = new Binding(nameof(Item.Number)) };
            }, supportsRecycling: true),
        };
        var scroller = new ScrollViewer { Content = list };
        var window = new Window { Width = 440, Height = 330, Content = scroller };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, list, scroller);
    }

    private static IEnumerable<Button> GetButtons(Window window) => window.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible && button.DataContext is Item);

    private static Button GetButton(Window window, int number) => GetButtons(window).Single(button => ((Item)button.DataContext!).Number == number);

    private static IEnumerable<int> GetShownNumbers(Window window) => GetButtons(window).Select(button => ((Item)button.DataContext!).Number).Order();

    private static int GetFocusedNumber(Window window) => ((Item)Assert.IsType<Button>(window.FocusManager!.GetFocusedElement()).DataContext!).Number;

    private static void AssertTilesAreInPlace(Window window, TileList list)
    {
        var width = (list.Bounds.Width - (10 * (list.ColumnCount - 1))) / list.ColumnCount;
        var items = list.ItemsSource!.ToList();
        foreach (var button in GetButtons(window))
        {
            var tile = button.GetVisualParent<Control>()!;
            var index = items.IndexOf(button.DataContext!);
            Assert.Equal(index % list.ColumnCount * (width + 10), tile.Bounds.X, 0.6);
            Assert.Equal(index / list.ColumnCount * 60, tile.Bounds.Y);
            Assert.Equal(new Size(width, 50), tile.Bounds.Size, (expected, actual) => Math.Abs(expected.Width - actual.Width) < 1.1 && expected.Height == actual.Height);
        }
    }

    private sealed record Item(int Number);
}
