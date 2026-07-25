using System.CommandLine;
using System.CommandLine.Parsing;
using System.Text.Json;
using System.Text.Json.Nodes;

using SkylanderTools.Editor.Core;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace SkylanderTools.Cli;

internal sealed class Program
{
    private static readonly Argument<string?> FileArgument = CreateFileArgument();
    private static readonly Option<string?> FileOption = new("--file", "-f") { Description = "Path to a .sky file to read from" };
    private static readonly Option<string[]> GetInfoOption = new("--getinfo", "-g")
    {
        Description = "Print an arbitrary property by dotted path (e.g. 'DisplayName', 'Entry.Game'). Repeatable.",
        AllowMultipleArgumentsPerToken = false,
    };
    private static readonly Option<bool> GetIconOption = new("--geticon", "-i") { Description = "Print the figure's icon as raw PNG bytes (to stdout, or --output/-o)" };
    private static readonly Option<string?> OutputOption = new("--output", "-o") { Description = "File path to write --geticon's bytes to, instead of stdout" };
    private static readonly Option<bool> JsonOption = new("--json", "-j") { Description = "Emit requested fields as a single JSON object instead of plain text" };

    // Every dedicated flag is sugar over PropertyPathResolver with a fixed path - --geticon is the
    // one exception, since an icon isn't a plain reflectable property.
    private static readonly (string Name, string Path, Option<bool> Flag)[] DedicatedFields =
    [
        ("DisplayName", "DisplayName", new Option<bool>("--displayname", "-d") { Description = "Print the figure's catalog display name" }),
        ("BaseName", "BaseName", new Option<bool>("--basename", "-b") { Description = "Print the figure's stable catalog base name" }),
        ("Variant", "Variant", new Option<bool>("--variant", "-r") { Description = "Print the figure's raw variant id" }),
        ("Series", "Entry.Game", new Option<bool>("--series", "-s") { Description = "Print the figure's game/series (raw enum name)" }),
        ("Element", "Element", new Option<bool>("--element", "-e") { Description = "Print the figure's element (raw enum name)" }),
        ("Nickname", "Nickname", new Option<bool>("--nickname", "-n") { Description = "Print the figure's nickname" }),
        ("WebCode", "WebCode", new Option<bool>("--webcode", "-w") { Description = "Print the figure's web code" }),
    ];

    public static int Main(string[] args)
    {
        var rootCommand = new RootCommand("SkylanderTools.Cli - read Skylander figure save data without the UI");
        rootCommand.Arguments.Add(FileArgument);
        rootCommand.Options.Add(FileOption);
        rootCommand.Options.Add(GetInfoOption);
        rootCommand.Options.Add(GetIconOption);
        rootCommand.Options.Add(OutputOption);
        rootCommand.Options.Add(JsonOption);
        foreach (var field in DedicatedFields)
        {
            rootCommand.Options.Add(field.Flag);
        }

        rootCommand.SetAction(Run);
        return rootCommand.Parse(args).Invoke();
    }

    private static int Run(ParseResult parseResult)
    {
        var filePath = parseResult.GetValue(FileOption) ?? parseResult.GetValue(FileArgument);
        if (filePath is null)
        {
            Console.Error.WriteLine("A file path is required (positional argument or --file/-f).");
            return 1;
        }

        if (!File.Exists(filePath))
        {
            Console.Error.WriteLine($"File not found: '{filePath}'");
            return 2;
        }

        var getIcon = parseResult.GetValue(GetIconOption);
        var json = parseResult.GetValue(JsonOption);
        var requestedFields = GetRequestedFields(parseResult);

        if (getIcon && requestedFields.Count > 0 && !json)
        {
            Console.Error.WriteLine("--geticon cannot be combined with other data flags unless --json is also given.");
            return 1;
        }

        SkylanderFile file;
        try
        {
            var bytes = File.ReadAllBytes(filePath);
            ISkylanderRepository repository = new SkylanderRepository();
            var serializer = new SkyFileSerializer(repository);

            if (serializer.Deserialize(bytes) is not SkylanderFile skylanderFile)
            {
                Console.Error.WriteLine("This file type has no editable stats (not a Skylander figure).");
                return 3;
            }

            file = skylanderFile;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Failed to read '{filePath}': {ex.Message}");
            return 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to parse '{filePath}': {ex.Message}");
            return 3;
        }

        var resolvedFields = new List<(string Name, string Value)>();
        foreach (var (name, path) in requestedFields)
        {
            var (success, value, error) = PropertyPathResolver.ResolvePath(file, path);
            if (!success)
            {
                Console.Error.WriteLine(error);
                return 4;
            }

            resolvedFields.Add((name, PropertyPathResolver.FormatValue(value)));
        }

        byte[]? iconBytes = null;
        if (getIcon)
        {
            var (success, bytes, error) = TryLoadIcon(file);
            if (!success)
            {
                Console.Error.WriteLine(error);
                return 5;
            }

            iconBytes = bytes;
        }

        return WriteOutput(resolvedFields, getIcon, iconBytes, json, parseResult.GetValue(OutputOption));
    }

    /// <summary>
    /// Returns every requested field in the order the user typed the corresponding flags, by
    /// walking <see cref="ParseResult.Tokens"/> rather than checking flags in a fixed order.
    /// </summary>
    private static IReadOnlyList<(string Name, string Path)> GetRequestedFields(ParseResult parseResult)
    {
        var getInfoPaths = new Queue<string>(parseResult.GetValue(GetInfoOption) ?? []);
        var requested = new List<(string Name, string Path)>();

        foreach (var token in parseResult.Tokens)
        {
            if (token.Type != TokenType.Option)
                continue;

            if (MatchesOption(GetInfoOption, token.Value))
            {
                if (getInfoPaths.Count > 0)
                {
                    var path = getInfoPaths.Dequeue();
                    requested.Add((path, path));
                }
                continue;
            }

            var field = DedicatedFields.FirstOrDefault(f => MatchesOption(f.Flag, token.Value));
            if (field.Flag is not null && !requested.Any(r => r.Name == field.Name))
                requested.Add((field.Name, field.Path));
        }

        return requested;
    }

    // Option.Aliases holds only the *secondary* names - the primary name passed to the
    // constructor lives on Option.Name instead, so both must be checked.
    private static bool MatchesOption(Option option, string tokenValue)
        => tokenValue == option.Name || option.Aliases.Contains(tokenValue);

    private static int WriteOutput(List<(string Name, string Value)> resolvedFields, bool getIcon, byte[]? iconBytes, bool json, string? outputPath)
    {
        if (json)
        {
            if (getIcon && iconBytes is not null)
            {
                if (outputPath is not null)
                {
                    File.WriteAllBytes(outputPath, iconBytes);
                    resolvedFields.Add(("IconPath", outputPath));
                }
                else
                {
                    resolvedFields.Add(("Icon", Convert.ToBase64String(iconBytes)));
                }
            }

            var jsonObject = new JsonObject();
            foreach (var (name, value) in resolvedFields)
            {
                jsonObject[name] = value;
            }
            Console.WriteLine(jsonObject.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }

        if (getIcon && iconBytes is not null)
        {
            if (outputPath is not null)
                File.WriteAllBytes(outputPath, iconBytes);
            else
                using (var stdout = Console.OpenStandardOutput())
                    stdout.Write(iconBytes, 0, iconBytes.Length);

            return 0;
        }

        if (resolvedFields.Count == 1)
        {
            Console.WriteLine(resolvedFields[0].Value);
        }
        else
        {
            foreach (var (name, value) in resolvedFields)
            {
                Console.WriteLine($"{name}: {value}");
            }
        }

        return 0;
    }

    private static (bool Success, byte[]? Bytes, string? Error) TryLoadIcon(SkylanderFile file)
    {
        var relativePath = SkyIconPathResolver.ResolveRelativePath(file.Entry);
        if (relativePath is null)
            return (false, null, "Cannot resolve an icon: the figure's catalog entry has no known id/variant.");

        using var stream = OpenSkyAssetStream($"SkyAssets/{relativePath}");
        if (stream is null)
            return (false, null, $"Icon asset not found: SkyAssets/{relativePath}");

        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return (true, memory.ToArray(), null);
    }

    // Embedded resource names come from MSBuild's %(RecursiveDir), whose directory separator follows
    // the BUILD machine ('\' on Windows, '/' on Linux). Match separator-insensitively so a figure's
    // icon resolves regardless of where the CLI was built or run.
    private static Stream? OpenSkyAssetStream(string relativePath)
    {
        var assembly = typeof(Program).Assembly;
        var target = Normalize(relativePath);
        foreach (var name in assembly.GetManifestResourceNames())
        {
            if (Normalize(name) == target)
                return assembly.GetManifestResourceStream(name);
        }
        return null;

        static string Normalize(string value) => value.Replace('\\', '/');
    }

    // System.CommandLine treats an unrecognized "--xxx" token as this argument's value rather than
    // a parse error, since a free positional slot is available - reject anything dash-prefixed.
    private static Argument<string?> CreateFileArgument()
    {
        var argument = new Argument<string?>("file")
        {
            Arity = ArgumentArity.ZeroOrOne,
            Description = "Path to a .sky file to read from",
        };

        argument.Validators.Add(result =>
        {
            if (result.GetValueOrDefault<string?>() is { } value && value.StartsWith("-", StringComparison.Ordinal))
                result.AddError($"Unrecognized option '{value}'.");
        });

        return argument;
    }
}
