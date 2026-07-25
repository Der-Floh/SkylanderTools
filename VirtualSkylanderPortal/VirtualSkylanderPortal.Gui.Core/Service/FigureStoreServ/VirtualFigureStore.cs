using System.Globalization;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace VirtualSkylanderPortal.Gui.Core.Service.FigureStoreServ;

/// <inheritdoc cref="IVirtualFigureStore"/>
public sealed class VirtualFigureStore : IVirtualFigureStore
{
    private readonly ISkyFileFactory _factory;
    private readonly ISkyFileSerializer _serializer;
    private readonly ILogger<VirtualFigureStore> _logger;
    private readonly string _rootDirectory;

    /// <summary>Creates the store, writing figure files under the app's local data folder.</summary>
    public VirtualFigureStore(ISkyFileFactory factory, ISkyFileSerializer serializer, ILogger<VirtualFigureStore> logger)
    {
        _factory = factory;
        _serializer = serializer;
        _logger = logger;
        _rootDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VirtualSkylanderPortal",
            "Figures");
    }

    /// <inheritdoc/>
    public string GetOrCreateFile(SkyObjectEntry entry)
    {
        if (entry is null)
            throw new ArgumentNullException(nameof(entry));
        if (entry.Id is null || entry.VariantId is null)
            throw new InvalidOperationException($"Catalog entry '{entry.DisplayName}' is missing an id or variant, so no figure file can be generated.");

        var path = Path.Combine(_rootDirectory, entry.SkyFilePath);
        if (File.Exists(path))
            return path;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var characterId = (ushort)entry.Id.Value;
        var variant = ParseVariant(entry.VariantId);
        var file = CreateFile(entry, characterId, variant);
        File.WriteAllBytes(path, _serializer.SerializeUninitialized(file));

        _logger.LogDebug("Generated figure file for {DisplayName} at {Path}", entry.DisplayName, path);
        return path;
    }

    private SkyFile CreateFile(SkyObjectEntry entry, ushort characterId, ushort variant) => entry.Type switch
    {
        SkyObjectType.Skylander => _factory.CreateSkylander(characterId, variant),
        SkyObjectType.Vehicle => _factory.CreateVehicle(characterId, variant),
        SkyObjectType.Trap => _factory.CreateTrap(characterId, variant),
        SkyObjectType.Item => _factory.CreateItem(characterId, variant),
        _ => throw new NotSupportedException($"Generating a figure of type {entry.Type} is not supported."),
    };

    private static ushort ParseVariant(string variantId)
    {
        var hex = variantId.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? variantId.Substring(2) : variantId;
        return ushort.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }
}
