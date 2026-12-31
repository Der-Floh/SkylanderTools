using System.ComponentModel;
using System.Diagnostics;

using Microsoft.Extensions.Logging;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <inheritdoc cref="ISystemTools"/>
internal sealed class SystemTools(ILogger<SystemTools> logger) : ISystemTools
{
    public string? Run(string tool, params IReadOnlyList<string> arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(tool, arguments) { RedirectStandardOutput = true, RedirectStandardError = true })!;
            var errors = process.StandardError.ReadToEndAsync();
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode == 0)
                return output.Trim();

            logger.LogWarning("{Tool} ended with {ExitCode}: {Errors}", tool, process.ExitCode, errors.GetAwaiter().GetResult().Trim());
        }
        catch (Win32Exception ex)
        {
            logger.LogWarning(ex, "{Tool} can't be started", tool);
        }
        return null;
    }
}
