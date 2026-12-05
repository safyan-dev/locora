using Locora.Merchant.Domain.Enums;

namespace Locora.Seed;

/// <summary>
/// Seed imagery is self-hosted: the frontend apps carry the files under /img/seed/, vendored by
/// scripts/vendor-seed-images.sh from curated Unsplash photos. That script owns the slug to
/// source-id manifest; this class only builds the local, provider-agnostic paths, so a dead
/// third-party image can never break the storefront again.
/// </summary>
internal static class ImageUrl
{
    private const string Base = "/img/seed/";

    /// <summary>Storefront cover for a merchant, rotating deterministically per position.</summary>
    public static string ForMerchant(MerchantType type, int index = 0) =>
        $"{Base}{type.ToString().ToLowerInvariant()}-cover-{(index % 4) + 1}.jpg";

    /// <summary>Product photo: the slug is the kebab-cased product name ("Margherita pizza" -> margherita-pizza).</summary>
    public static string For(MerchantType type, string section, string productName)
    {
        // Both parameters are part of the signature so callers can add art direction later
        // without changing the seed call sites.
        _ = type;
        _ = section;

        return $"{Base}{Slug(productName)}.jpg";
    }

    private static string Slug(string productName) => productName.ToLowerInvariant().Replace(' ', '-');
}
