namespace SkylanderTools.Editor.Gui.Core.Utilities;

/// <summary>
/// Splits a single nullable <see cref="DateTime"/> field into an independently bindable date and
/// time part (used by MainViewModel's FirstPlayed/LastPlayed properties). Setting the date to
/// <see langword="null"/> clears the whole value; setting the time never does, since a null time
/// just means "midnight," not "no date."
/// </summary>
internal static class DateTimeOffsetSplit
{
    public static DateTimeOffset? ExtractDate(DateTime? source) => source is { } dt ? new DateTimeOffset(dt.Date) : null;

    public static TimeSpan? ExtractTime(DateTime? source) => source?.TimeOfDay;

    public static DateTime? WithDate(DateTime? current, DateTimeOffset? newDate)
        => newDate is not { } date ? null : date.Date + (current?.TimeOfDay ?? TimeSpan.Zero);

    public static DateTime? WithTime(DateTime? current, TimeSpan? newTime)
        => (current?.Date ?? DateTime.Today) + (newTime ?? TimeSpan.Zero);
}
