using Avalonia.Logging;

namespace SkylanderTools.Editor.Tests.Fakes;

/// <summary>Collects what Avalonia warns about bindings while it exists.</summary>
internal sealed class BindingLog : ILogSink, IDisposable
{
    private readonly ILogSink? _previous = Logger.Sink;
    private readonly List<string> _warnings = [];

    public BindingLog() => Logger.Sink = this;

    public IReadOnlyList<string> Warnings => _warnings;

    public bool IsEnabled(LogEventLevel level, string area) => area == LogArea.Binding && level >= LogEventLevel.Warning;

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Log(level, area, source, messageTemplate, []);

    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (IsEnabled(level, area))
            _warnings.Add($"{source?.GetType().Name}: {string.Join(" | ", propertyValues)}");
    }

    public void Dispose() => Logger.Sink = _previous;
}
