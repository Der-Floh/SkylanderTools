using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.PortalServ;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>Requests for the first figure of a kind.</summary>
internal static class VirtualPortalServiceExtensions
{
    extension(IVirtualPortalService service)
    {
        public Task<PortalState> AddAsync(params IReadOnlyList<SkyObjectEntry> entries) => service.AddAsync(GetChips(entries));

        public Task<PortalState> PlaceAsync(int place, params IReadOnlyList<SkyObjectEntry> entries) => service.PlaceAsync(place, GetChips(entries));

        public Task<PortalState> ToggleAsync(params IReadOnlyList<SkyObjectEntry> entries) => service.ToggleAsync(GetChips(entries));

        public Task<PortalState> SwapAsync(int place, SkylanderEntry half) => service.SwapAsync(place, FakeFigureStore.GetChip(half));
    }

    private static IReadOnlyList<FigureChip> GetChips(IReadOnlyList<SkyObjectEntry> entries) => [.. entries.Select(entry => FakeFigureStore.GetChip(entry))];
}
