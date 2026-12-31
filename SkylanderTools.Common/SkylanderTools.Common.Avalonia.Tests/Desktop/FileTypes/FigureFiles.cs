using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Avalonia.Desktop.FileTypes;
using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace SkylanderTools.Common.Avalonia.Tests.Desktop.FileTypes;

/// <summary>Files of new figures, and the pictures for them.</summary>
internal static class FigureFiles
{
    public const ushort Whirlwind = 0;
    public const ushort Spyro = 16;
    public const ushort BoomJetBottom = 1000;
    public const ushort BoomJetTop = 2000;
    public const ushort Unknown = 60000;

    private static readonly SkyFileSerializer Serializer = new(new SkylanderRepository());

    public static FigurePictures Pictures { get; } = new(EmbeddedPictureStore.Figures, new SkyAssetService(EmbeddedPictureStore.Figures), Serializer);

    public static byte[] Create(ushort characterId, ushort variant = 0) => Serializer.Serialize(new SkyFileFactory(Serializer).Create(characterId, variant));
}
