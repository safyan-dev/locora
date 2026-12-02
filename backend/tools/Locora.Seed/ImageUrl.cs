using Locora.Merchant.Domain.Enums;

namespace Locora.Seed;

/// <summary>
/// Product photography for the seeded catalogue. Random stock (Lorem Picsum) produced a laptop
/// for "Bagels", so each item maps to a curated food or product photo instead. Unsplash serves a
/// stable image per photo id, and every URL keeps its query limits so the payload stays small.
/// </summary>
internal static class ImageUrl
{
    private const string Base = "https://images.unsplash.com/photo-";
    private const string Suffix = "?auto=format&fit=crop&w=640&h=480&q=80";

    // Curated ids, grouped by what the item actually is.
    private static readonly Dictionary<string, string> PhotoById = new(StringComparer.OrdinalIgnoreCase)
    {
        // Restaurant — starters
        ["Garlic bread"] = "1573140247632-f8fd74997d5c",
        ["Tomato soup"] = "1547592180-85f173990554",
        ["Bruschetta"] = "1513558161293-cdaf765ed2fd",
        // Restaurant — mains
        ["Margherita pizza"] = "1574071318508-1cdbab80d002",
        ["Chicken burger"] = "1568901346375-23c9450c58cd",
        ["Mushroom risotto"] = "1476124369491-e7addf5db371",
        ["Grilled salmon"] = "1467003909585-2f8a72700288",
        // Restaurant — drinks and desserts
        ["Still water"] = "1523362628745-0c100150b504",
        ["Lemonade"] = "1551024709-8f23befc6f87",
        ["Chocolate brownie"] = "1606313564200-e75d5e30476c",

        // Grocery — produce
        ["Vine tomatoes"] = "1592924357228-91a4daadcfea",
        ["Baby spinach"] = "1576045057995-568f588f82fb",
        ["Avocados"] = "1523049673857-eb18f1d7b578",
        ["Bananas"] = "1571771894821-ce9b6c11b08e",
        // Grocery — bakery and dairy
        ["Sourdough loaf"] = "1509440159596-0249088772ff",
        ["Croissants"] = "1555507036-ab1f4038808a",
        ["Bagels"] = "1579888944880-d98341245702",
        ["Semi-skimmed milk"] = "1550583724-b2692b85b150",
        ["Greek yoghurt"] = "1488477181946-6428a0291777",
        ["Mature cheddar"] = "1486297678162-eb2a19b0a32d",

        // Pharmacy
        ["Paracetamol 500mg"] = "1584308666744-24d5c474f2ae",
        ["Ibuprofen 200mg"] = "1587854692152-cbe660dbde88",
        ["Vitamin C"] = "1550572017-edd951b55104",
        ["Antiseptic cream"] = "1585435557343-3b092031a831",
        ["Plasters"] = "1609840114035-3c981b782dfe",
        ["Hand sanitiser"] = "1576091160550-2173dba999ef",
        ["Digital thermometer"] = "1512069772995-ec65ed45afd6",
        ["Sleep aid"] = "1512069772995-ec65ed45afd6",
        ["Electrolyte sachets"] = "1628771065518-0d82f1938462",
        ["Eye drops"] = "1471864190281-a93a3070b6de",
    };

    // Category fallbacks when an item has no curated photo yet.
    private static readonly Dictionary<MerchantType, string> FallbackById = new()
    {
        [MerchantType.Restaurant] = "1517248135467-4c7edcad34c4",
        [MerchantType.Grocery] = "1542838132-92c53300491e",
        [MerchantType.Pharmacy] = "1587854692152-cbe660dbde88",
    };

    private static readonly Dictionary<MerchantType, string[]> MerchantCovers = new()
    {
        [MerchantType.Restaurant] =
        [
            "1517248135467-4c7edcad34c4",
            "1552566626-52f8b828add9",
            "1414235077428-338989a2e8c0",
            "1466978913421-dad2ebd01d17",
        ],
        [MerchantType.Grocery] =
        [
            "1542838132-92c53300491e",
            "1578916171728-46686eac8d58",
            "1604719312566-8912e9227c6a",
            "1583258292688-d0213dc5a3a8",
        ],
        [MerchantType.Pharmacy] =
        [
            "1587854692152-cbe660dbde88",
            "1576091160399-112ba8d25d1d",
            "1631549916768-4119b2e5f926",
            "1585435557343-3b092031a831",
        ],
    };

    /// <summary>Storefront cover for a merchant, rotating deterministically per merchant.</summary>
    public static string ForMerchant(MerchantType type, int index = 0)
    {
        string[] covers = MerchantCovers[type];
        return $"{Base}{covers[index % covers.Length]}{Suffix}";
    }

    public static string For(MerchantType type, string section, string productName)
    {
        // section is part of the signature so callers can add section-level art direction later
        // without changing the seed call sites.
        _ = section;

        string id = PhotoById.TryGetValue(productName, out string? photo) ? photo : FallbackById[type];

        return $"{Base}{id}{Suffix}";
    }
}
