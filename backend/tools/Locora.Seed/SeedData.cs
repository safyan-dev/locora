using Bogus;
using Locora.Catalog.Domain.Entities;
using Locora.Merchant.Domain.Enums;
using Locora.SharedKernel.Abstractions.Time;
using DeliveryEntity = Locora.Delivery.Domain.Entities.Delivery;
using MerchantEntity = Locora.Merchant.Domain.Entities.Merchant;
using OrderEntity = Locora.Order.Domain.Entities.Order;
using StoreEntity = Locora.Merchant.Domain.Entities.Store;

namespace Locora.Seed;

/// <summary>
/// Creates a realistic development dataset with Bogus. Every record goes through the domain
/// factories, so the seeded data obeys the same rules as data created through the API.
/// </summary>
internal sealed class SeedData
{
    private const decimal DeliveryFee = 2.99m;

    /// <summary>Subject the seed assigns to its first merchant (matches the README sign-in).</summary>
    public const string DevelopmentMerchantOwner = "11111111-1111-1111-1111-111111111111";

    /// <summary>Subject the seed assigns to its first courier, so the dev courier account has a desk.</summary>
    public const string DevelopmentCourierUser = "22222222-2222-2222-2222-222222222222";

    private readonly Faker _faker = new("en_GB");
    private readonly DevelopmentClock _clock;
    private readonly SeedOptions _options;
    private readonly Randomizer _random;

    public SeedData(DevelopmentClock clock, SeedOptions options)
    {
        _clock = clock;
        _options = options;
        _random = _faker.Random;
    }

    public DevelopmentDataset Build()
    {
        var merchants = new List<(MerchantEntity Merchant, List<StoreEntity> Stores)>();
        var orders = new List<(OrderEntity Order, StoreEntity Store, DeliveryEntity? Delivery)>();
        var allProducts = new List<Product>();
        var allCategories = new List<Category>();

        // Ten merchants per category, so every rail on the storefront has depth.
        MerchantType[] plan =
        [
            .. Enumerable.Repeat(MerchantType.Restaurant, SeedOptions.PerType),
            .. Enumerable.Repeat(MerchantType.Grocery, SeedOptions.PerType),
            .. Enumerable.Repeat(MerchantType.Pharmacy, SeedOptions.PerType),
        ];

        for (int index = 0; index < plan.Length; index++)
        {
            MerchantType type = plan[index];

            // The first merchant is owned by the documented development merchant subject, so
            // signing in with that token shows a populated dashboard.
            string ownerId = index == 0 ? DevelopmentMerchantOwner : _faker.Random.Guid().ToString();

            MerchantEntity merchant = MerchantEntity.Create(
                ownerId,
                MerchantName(type),
                _faker.Company.CatchPhrase(),
                type,
                _faker.Internet.Email().ToLowerInvariant(),
                _faker.Phone.PhoneNumber("01#########"),
                _clock);

            merchant.SetImageUrl(ImageUrl.ForMerchant(type, index % 4));
            merchant.Activate(_clock);

            var stores = new List<StoreEntity>();

            for (int storeIndex = 0; storeIndex < _options.StoresPerMerchant; storeIndex++)
            {
                StoreEntity store = StoreEntity.Create(
                    merchant,
                    _faker.Address.City() + " branch",
                    _faker.Address.FullAddress(),
                    51.3f + _faker.Random.Float(0f, 0.6f),
                    -0.4f + _faker.Random.Float(0f, 0.6f),
                    new TimeOnly(8, 0),
                    new TimeOnly(22, 0),
                    _clock);

                store.ChangeStatus(true, _clock);
                stores.Add(store);

                allProducts.AddRange(CreateCatalog(store.Id, type, allCategories));
            }

            merchants.Add((merchant, stores));
        }

        Guid[] customers = [.. Enumerable.Range(0, _options.Customers).Select(_ => _faker.Random.Guid())];

        // A small courier pool is reused across deliveries, as in a real dispatch roster.
        List<(Guid Id, Locora.Delivery.Domain.Entities.Courier Courier)> courierPool =
        [
            .. Enumerable.Range(0, _options.Couriers).Select(index =>
                {
                    // The first courier belongs to the documented development courier account.
                    Guid userId = index == 0
                        ? Guid.Parse(DevelopmentCourierUser)
                        : _faker.Random.Guid();

                    var courier = Locora.Delivery.Domain.Entities.Courier.Register(
                        userId, _faker.Name.FullName(), _faker.Phone.PhoneNumber(), _clock);
                    courier.SetAvailability(true);
                    return (courier.Id, courier);
                }),
        ];

        var courierLookup = courierPool.ToDictionary(entry => entry.Id, entry => entry.Courier);

        for (int index = 0; index < _options.Orders; index++)
        {
            var candidate = merchants[_random.Int(0, merchants.Count - 1)];
            StoreEntity store = candidate.Stores[_random.Int(0, candidate.Stores.Count - 1)];
            List<Product> available = [.. allProducts.Where(product => product.StoreId == store.Id && product.IsAvailable)];

            if (available.Count == 0)
            {
                continue;
            }

            var lines = new List<(Guid ProductId, string Name, decimal UnitPrice, int Quantity)>();

            for (int lineIndex = 0; lineIndex < _random.Int(1, 3); lineIndex++)
            {
                Product product = available[_random.Int(0, available.Count - 1)];
                lines.Add((product.Id, product.Name, product.Price, _random.Int(1, 3)));
            }

            _clock.UtcNow = DateTimeOffset.UtcNow.AddDays(-_faker.Random.Double(0, 6.9));

            OrderEntity order = OrderEntity.Place(
                customers[_random.Int(0, customers.Length - 1)],
                store.Id,
                $"LOC-{_clock.UtcNow:yyyyMMdd}-{_faker.Random.String2(8, "0123456789ABCDEF")}",
                _faker.Address.FullAddress(),
                _random.Bool(0.4f) ? _faker.Lorem.Sentence(3) : null,
                DeliveryFee,
                lines,
                _clock);

            DeliveryEntity? delivery = null;
            int stage = _random.Int(0, 5);

            if (stage >= 1)
            {
                order.Confirm(_clock);

                delivery = DeliveryEntity.Create(order.Id, store.Address, order.DeliveryAddress, _clock);

                Locora.Delivery.Domain.Entities.Courier courier = courierLookup[courierPool[_random.Int(0, courierPool.Count - 1)].Id];

                if (stage >= 2)
                {
                    // Assignment consumes availability; the roster frees up between jobs.
                    courier.SetAvailability(true);
                    delivery.Assign(courier, _clock);
                }

                if (stage >= 3)
                {
                    delivery.MarkReadyForPickup(_clock);
                    order.MarkPreparing(_clock);
                }

                if (stage >= 4)
                {
                    delivery.MarkPickedUp(_clock);
                    delivery.MarkInTransit(_clock);
                    order.MarkReady(_clock);
                }

                if (stage >= 5)
                {
                    delivery.MarkDelivered(_clock);
                }
            }

            orders.Add((order, store, delivery));
        }

        _clock.Reset();

        List<Locora.Delivery.Domain.Entities.Courier> couriers = [.. courierPool.Select(entry => entry.Courier)];

        return new DevelopmentDataset(merchants, allCategories, allProducts, couriers, orders);
    }

    /// <summary>
    /// Each store gets exactly ten products, spread over four sections that make sense for its
    /// category, each with a stable image URL so the storefront cards are never empty.
    /// </summary>
    private List<Product> CreateCatalog(Guid storeId, MerchantType type, List<Category> categories)
    {
        (string Section, string[] Items, decimal Min, decimal Max)[] sections = type switch
        {
            MerchantType.Restaurant =>
            [
                ("Starters", ["Garlic bread", "Tomato soup", "Bruschetta"], 3m, 7m),
                ("Mains", ["Margherita pizza", "Chicken burger", "Mushroom risotto", "Grilled salmon"], 10m, 22m),
                ("Drinks", ["Still water", "Lemonade"], 2m, 5m),
                ("Desserts", ["Chocolate brownie"], 4m, 8m),
            ],
            MerchantType.Grocery =>
            [
                ("Fresh produce", ["Vine tomatoes", "Baby spinach", "Avocados", "Bananas"], 1m, 6m),
                ("Bakery", ["Sourdough loaf", "Croissants", "Bagels"], 2m, 7m),
                ("Dairy", ["Semi-skimmed milk", "Greek yoghurt", "Mature cheddar"], 2m, 8m),
            ],
            _ =>
            [
                ("Everyday", ["Paracetamol 500mg", "Ibuprofen 200mg", "Vitamin C"], 3m, 9m),
                ("Care", ["Antiseptic cream", "Plasters", "Hand sanitiser", "Digital thermometer"], 3m, 14m),
                ("Wellbeing", ["Sleep aid", "Electrolyte sachets", "Eye drops"], 5m, 12m),
            ],
        };

        var products = new List<Product>();
        int produced = 0;

        foreach (var (section, items, min, max) in sections)
        {
            Category category = Category.Create(storeId, section, null, _clock);
            categories.Add(category);

            foreach (string item in items)
            {
                decimal price = Math.Round(_faker.Random.Decimal(min, max), 2);

                Product product = Product.Create(
                    storeId,
                    category.Id,
                    item,
                    Describe(type, item),
                    price,
                    ImageUrl.For(type, section, item),
                    _clock);

                if (_random.Bool(0.1f))
                {
                    product.ChangeAvailability(false, _clock);
                }

                products.Add(product);
                produced++;

                if (produced >= SeedOptions.ProductsPerStore)
                {
                    return products;
                }
            }
        }

        return products;
    }

    /// <summary>Short, category-appropriate copy. Faker's commerce lorem reads as filler.</summary>
    private static string Describe(MerchantType type, string item) => type switch
    {
        MerchantType.Restaurant => $"{item}, prepared to order in the kitchen.",
        MerchantType.Grocery => $"{item}, delivered fresh from the store.",
        _ => $"{item}, supplied by a registered pharmacy.",
    };

    private string MerchantName(MerchantType type) => type switch
    {
        MerchantType.Restaurant => _random.Bool(0.5f)
            ? $"{_faker.Name.FirstName()}'s Kitchen"
            : $"{_faker.Address.City()} Bistro",
        MerchantType.Grocery => $"{_faker.Address.City()} Fresh Market",
        _ => $"{_faker.Address.City()} Pharmacy",
    };
}

internal sealed record DevelopmentDataset(
    List<(MerchantEntity Merchant, List<StoreEntity> Stores)> Merchants,
    List<Category> Categories,
    List<Product> Products,
    List<Locora.Delivery.Domain.Entities.Courier> Couriers,
    List<(OrderEntity Order, StoreEntity Store, DeliveryEntity? Delivery)> Orders);

internal sealed class SeedOptions
{
    /// <summary>Merchants generated for each of restaurant, grocery and pharmacy.</summary>
    public const int PerType = 10;

    /// <summary>Products every store is given.</summary>
    public const int ProductsPerStore = 10;

    public int StoresPerMerchant { get; init; } = 1;

    public int Customers { get; init; } = 40;

    public int Orders { get; init; } = 240;

    public int Couriers { get; init; } = 6;
}

/// <summary>The clock the seeder drives so timestamps spread across the past week.</summary>
internal sealed class DevelopmentClock : IDateTimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;

    public void Reset() => UtcNow = DateTimeOffset.UtcNow;
}
