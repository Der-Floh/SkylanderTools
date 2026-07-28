using System.Globalization;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace VirtualSkylanderPortal.Gui.Core.Service.FigureStoreServ;

/// <inheritdoc cref="IVirtualFigureStore"/>
/// <summary>Creates the store, writing figure files under the app's local data folder.</summary>
public sealed class VirtualFigureStore(ISkyFileFactory factory, ISkyFileSerializer serializer, ILogger<VirtualFigureStore> logger) : IVirtualFigureStore
{
    private readonly string _rootDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VirtualSkylanderPortal",
            "Figures");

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
        File.WriteAllBytes(path, serializer.SerializeUninitialized(file));

        logger.LogDebug("Generated figure file for {DisplayName} at {Path}", entry.DisplayName, path);
        return path;
    }

    private SkyFile CreateFile(SkyObjectEntry entry, ushort characterId, ushort variant) => entry.Type switch
    {
        SkyObjectType.Skylander => factory.CreateSkylander(characterId, variant),
        SkyObjectType.Vehicle => factory.CreateVehicle(characterId, variant),
        SkyObjectType.Trap => factory.CreateTrap(characterId, variant),
        SkyObjectType.Item => factory.CreateItem(characterId, variant),
        SkyObjectType.CreationCrystal => factory.CreateCreationCrystal(characterId, variant),
        _ => throw new NotSupportedException($"Generating a figure of type {entry.Type} is not supported."),
    };

    private static ushort ParseVariant(string variantId)
    {
        var hex = variantId.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? variantId[2..] : variantId;
        return ushort.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }
}
