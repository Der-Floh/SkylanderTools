namespace SkylanderTools.Common.Avalonia.Data;

/// <summary>An entry of a list to choose from.</summary>
public sealed record Choice<T>(string Name, T Value)
{
    public override string ToString() => Name;
}
