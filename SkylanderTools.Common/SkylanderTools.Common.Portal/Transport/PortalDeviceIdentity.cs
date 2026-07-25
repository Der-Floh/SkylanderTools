namespace SkylanderTools.Common.Portal.Transport;

/// <summary>The USB vendor/product id whitelist a portal device is matched against, regardless of driver.</summary>
public static class PortalDeviceIdentity
{
    /// <summary>Accepted vendor ids (matched as any-combination with <see cref="ProductIds"/>, not paired).</summary>
    public static readonly IReadOnlyList<int> VendorIds = [0x12ba, 0x054c, 0x1430];

    /// <summary>Accepted product ids (matched as any-combination with <see cref="VendorIds"/>, not paired).</summary>
    public static readonly IReadOnlyList<int> ProductIds = [0x0150, 0x0967, 0x1F17];

    /// <summary>Whether the given vendor/product id pair matches a known portal device, regardless of driver.</summary>
    public static bool Matches(int vendorId, int productId)
        => VendorIds.Contains(vendorId) && ProductIds.Contains(productId);
}
