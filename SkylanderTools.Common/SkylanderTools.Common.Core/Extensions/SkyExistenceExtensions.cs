using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Core.Extensions;

/// <summary>Helpers for <see cref="SkyExistence"/>.</summary>
public static class SkyExistenceExtensions
{
    extension(SkyExistence existence)
    {
        /// <summary>Whether an entry with this existence can be placed on a portal and played.</summary>
        public bool IsPlayable => existence is SkyExistence.Physical;
    }
}
