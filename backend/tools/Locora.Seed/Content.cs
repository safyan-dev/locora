using Locora.Merchant.Domain.Enums;

namespace Locora.Seed;

/// <summary>
/// Curated storefront copy. Faker produced buzzword catchphrases and invented cities
/// ("Visionary bifurcated service-desk", "Friesenfurt"), so every customer-visible string
/// comes from this file instead and is assigned deterministically by index.
/// </summary>
internal static class Content
{
    public sealed record MerchantSeed(string Name, string Neighborhood, string[] Streets);

    public static readonly MerchantSeed[] Restaurants =
    [
        new("Brixton Pizza Co.", "Brixton", ["Coldharbour Lane", "Brixton Road", "Electric Avenue"]),
        new("Camden Kitchen", "Camden", ["Camden High Street", "Parkway", "Chalk Farm Road"]),
        new("Islington Bistro", "Islington", ["Upper Street", "Essex Road", "Liverpool Road"]),
        new("Shoreditch Grill", "Shoreditch", ["Shoreditch High Street", "Redchurch Street", "Curtain Road"]),
        new("Soho Sandwich Co.", "Soho", ["Wardour Street", "Dean Street", "Old Compton Street"]),
        new("Hackney Curry House", "Hackney", ["Mare Street", "Well Street", "Amhurst Road"]),
        new("Marylebone Dining Room", "Marylebone", ["Marylebone High Street", "Paddington Street", "New Cavendish Street"]),
        new("Greenwich Smokehouse", "Greenwich", ["Greenwich Church Street", "Trafalgar Road", "Nelson Road"]),
        new("Fitzrovia Trattoria", "Fitzrovia", ["Charlotte Street", "Goodge Street", "Rathbone Place"]),
        new("Peckham Fryer", "Peckham", ["Rye Lane", "Peckham High Street", "Bellenden Road"]),
    ];

    public static readonly MerchantSeed[] Groceries =
    [
        new("Brixton Fruit Market", "Brixton", ["Electric Avenue", "Pope's Road", "Brixton Station Road"]),
        new("Camden Grocer", "Camden", ["Camden Lock Place", "Kentish Town Road", "Inverness Street"]),
        new("Islington Pantry", "Islington", ["Upper Street", "Cross Street", "Chapel Market"]),
        new("Shoreditch Provisions", "Shoreditch", ["Redchurch Street", "Bethnal Green Road", "Chance Street"]),
        new("Soho Deli", "Soho", ["Brewer Street", "Frith Street", "Berwick Street"]),
        new("Hackney Corner Shop", "Hackney", ["Mare Street", "Graham Road", "Wilton Way"]),
        new("Marylebone Greengrocer", "Marylebone", ["Marylebone High Street", "Moxon Street", "Blandford Street"]),
        new("Greenwich Wholefoods", "Greenwich", ["Greenwich Market", "College Approach", "King William Walk"]),
        new("Fitzrovia Food Hall", "Fitzrovia", ["Goodge Street", "Tottenham Court Road", "Newman Street"]),
        new("Peckham Market", "Peckham", ["Rye Lane", "Choumert Road", "Hanover Park"]),
    ];

    public static readonly MerchantSeed[] Pharmacies =
    [
        new("Brixton Pharmacy", "Brixton", ["Brixton Road", "Acre Lane", "Coldharbour Lane"]),
        new("Camden Chemist", "Camden", ["Camden High Street", "Bayham Street", "Crowndale Road"]),
        new("Islington Pharmacy", "Islington", ["Upper Street", "Holloway Road", "Thornhill Road"]),
        new("Shoreditch Dispensary", "Shoreditch", ["Shoreditch High Street", "Leonard Street", "Paul Street"]),
        new("Soho Apothecary", "Soho", ["Dean Street", "Greek Street", "Frith Street"]),
        new("Hackney Health Pharmacy", "Hackney", ["Mare Street", "Lower Clapton Road", "Chatsworth Road"]),
        new("Marylebone Pharmacy", "Marylebone", ["Marylebone High Street", "Wimpole Street", "Devonshire Street"]),
        new("Greenwich Chemist", "Greenwich", ["Trafalgar Road", "Powis Street", "Woolwich New Road"]),
        new("Fitzrovia Pharmacy", "Fitzrovia", ["Tottenham Court Road", "Warren Street", "Fitzroy Street"]),
        new("Peckham Pharmacy", "Peckham", ["Peckham High Street", "Rye Lane", "Old Kent Road"]),
    ];

    public static readonly string[] RestaurantDescriptions =
    [
        "Neapolitan dough, 48-hour proof, fired in a wood oven.",
        "Seasonal British plates from a small open kitchen.",
        "Slow-cooked classics and generous portions, no shortcuts.",
        "Modern bistro cooking with a short, changing menu.",
        "Street-food favourites, made fresh to order.",
        "Family recipes, cooked low and slow since 1998.",
        "Coastal seafood, day boats, and a tight wine list.",
        "Grill-focused cooking built on local suppliers.",
    ];

    public static readonly string[] GroceryDescriptions =
    [
        "Daily deliveries from growers within fifty miles.",
        "A corner shop that takes produce seriously.",
        "Everything for the week, from bread to fresh herbs.",
        "Independent grocers with an eye for seasonal stock.",
        "Small-batch bakery goods and everyday essentials.",
        "Local cheese, fresh fish and a proper fruit counter.",
        "Packed shelves, fair prices, no supermarket queues.",
        "The essentials, picked up from the markets each morning.",
    ];

    public static readonly string[] PharmacyDescriptions =
    [
        "Registered pharmacy with a licensed dispensing team.",
        "Everyday health essentials and prescription services.",
        "Independent chemist with a knowledgeable counter team.",
        "Health, wellbeing and travel essentials under one roof.",
        "A high-street pharmacy that delivers across the neighbourhood.",
        "A registered pharmacist is always on duty.",
        "Carefully sourced medicines and wellness products.",
        "From plasters to prescriptions, handled with care.",
    ];

    /// <summary>One-liners per catalogue section; rotated by the item's position.</summary>
    public static readonly Dictionary<MerchantType, Dictionary<string, string[]>> ProductCopy = new()
    {
        [MerchantType.Restaurant] = new()
        {
            ["Starters"] = ["Baked to order and served warm.", "Made fresh each morning.", "A house favourite to start."],
            ["Mains"] = ["Fired in the wood oven.", "Cooked low and slow.", "Plated to order in the kitchen."],
            ["Drinks"] = ["Chilled and ready to go.", "Served over ice.", "Bottled and canned, never flat."],
            ["Desserts"] = ["Baked daily in-house.", "Rich, dark, and made for sharing."],
        },
        [MerchantType.Grocery] = new()
        {
            ["Fresh produce"] = ["Picked this week, delivered fresh.", "From growers within fifty miles.", "Hand-selected each morning."],
            ["Bakery"] = ["Baked on site before dawn.", "Proper flour and a long proof.", "Gone by noon most days."],
            ["Dairy"] = ["From a local dairy, delivered daily.", "Creamy and straight from the churn."],
        },
        [MerchantType.Pharmacy] = new()
        {
            ["Everyday"] = ["Pharmacy-strength, sealed per pack.", "Stocked and checked by our pharmacist."],
            ["Care"] = ["Sealed and pharmacy-checked.", "A staple of the first-aid drawer."],
            ["Wellbeing"] = ["Gentle support for everyday balance.", "A pharmacist-approved wellness pick."],
        },
    };

    public static string[] DescriptionsFor(MerchantType type) => type switch
    {
        MerchantType.Restaurant => RestaurantDescriptions,
        MerchantType.Grocery => GroceryDescriptions,
        _ => PharmacyDescriptions,
    };

    public static string CopyFor(MerchantType type, string section, int itemPosition) =>
        ProductCopy[type][section][itemPosition % ProductCopy[type][section].Length];
}
