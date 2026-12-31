using System.Collections.ObjectModel;

namespace VirtualSkylanderPortal.Extensions;

/// <summary>Changes to whole collections.</summary>
public static class ObservableCollectionExtensions
{
    /// <summary>Gives a collection another content in as few steps as possible, so that views keep what stays.</summary>
    /// <param name="collection">The collection to change.</param>
    /// <param name="items">The items it has afterwards, each of which may only be there once.</param>
    public static void ChangeTo<T>(this ObservableCollection<T> collection, IReadOnlyList<T> items)
    {
        foreach (var item in collection.Except(items).ToList())
            collection.Remove(item);

        for (var index = 0; index < items.Count; index++)
        {
            var oldIndex = collection.IndexOf(items[index]);
            if (oldIndex < 0)
                collection.Insert(index, items[index]);
            else if (oldIndex != index)
                collection.Move(oldIndex, index);
        }
    }
}
