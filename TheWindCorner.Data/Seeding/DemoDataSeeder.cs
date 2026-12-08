namespace TheWindCorner.Data.Seeding
{
    using Microsoft.AspNetCore.Identity;
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Models.Entities;
    using TheWindCorner.Data.Models.Enums;

    using static TheWindCorner.Common.RoleConstants;

    public static class DemoDataSeeder
    {
        public static async Task SeedAsync(
            ApplicationDbContext dbContext,
            UserManager<ApplicationUser> userManager,
            string password)
        {
            await SeedUsersAsync(userManager, password);
            await SeedItemsAsync(dbContext, userManager);
            await SeedImagesAsync(dbContext);
            await SeedWantedItemsAsync(dbContext, userManager);
            await SeedWantedItemImagesAsync(dbContext);
            await SeedEventsAsync(dbContext, userManager);
        }

        public static async Task SeedUsersAsync(
            UserManager<ApplicationUser> userManager,
            string password)
        {
            await CreateUserAsync(
                userManager,
                "demo_windsurfer",
                "windsurfer@example.com",
                password);

            await CreateUserAsync(
                userManager,
                "demo_kitesurfer",
                "kitesurfer@example.com",
                password);
        }

        private static async Task CreateUserAsync(
            UserManager<ApplicationUser> userManager,
            string userName,
            string email,
            string password)
        {
            if (await userManager.FindByNameAsync(userName) != null)
            {
                return;
            }

            ApplicationUser user = new ApplicationUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true
            };

            IdentityResult result =
                await userManager.CreateAsync(user, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to seed user '{userName}': " +
                    string.Join("; ", result.Errors.Select(e => e.Description)));
            }
        }

        public static async Task SeedItemsAsync(
            ApplicationDbContext dbContext,
            UserManager<ApplicationUser> userManager)
        {
            ApplicationUser windsurfer =
                await userManager.FindByNameAsync("demo_windsurfer")
                ?? throw new InvalidOperationException("Demo windsurfer not found.");

            ApplicationUser kitesurfer =
                await userManager.FindByNameAsync("demo_kitesurfer")
                ?? throw new InvalidOperationException("Demo kitesurfer not found.");

            IEnumerable<Item> items = GetDemoItems(
                windsurfer.Id, kitesurfer.Id);

            foreach (Item item in items)
            {
                bool exists = await dbContext.Items
                    .IgnoreQueryFilters()
                    .AnyAsync(i => i.Id == item.Id);

                if (!exists)
                {
                    await dbContext.Items.AddAsync(item);
                }
            }

            await dbContext.SaveChangesAsync();
        }

        public static async Task SeedWantedItemsAsync(
            ApplicationDbContext dbContext,
            UserManager<ApplicationUser> userManager)
        {
            ApplicationUser windsurfer =
                await userManager.FindByNameAsync("demo_windsurfer")
                ?? throw new InvalidOperationException("Demo windsurfer not found.");

            ApplicationUser kitesurfer =
                await userManager.FindByNameAsync("demo_kitesurfer")
                ?? throw new InvalidOperationException("Demo kitesurfer not found.");

            IEnumerable<WantedItem> wantedItems = GetDemoWantedItems(
                windsurfer.Id, kitesurfer.Id);

            foreach (WantedItem wantedItem in wantedItems)
            {
                bool exists = await dbContext.WantedItems
                    .IgnoreQueryFilters()
                    .AnyAsync(wi => wi.Id == wantedItem.Id);

                if (!exists)
                {
                    await dbContext.WantedItems.AddAsync(wantedItem);
                }
            }

            await dbContext.SaveChangesAsync();

        }

        public static async Task SeedImagesAsync(
            ApplicationDbContext dbContext)
        {
            for (int i = 1; i <= 15; i++)
            {
                Guid itemId = Guid.Parse(
                    $"10000000-0000-0000-0000-{i:D12}");

                Item? item = await dbContext.Items
                    .FirstOrDefaultAsync(i => i.Id == itemId);

                if (item == null)
                {
                    continue;
                }

                bool hasImages = await dbContext.Images
                    .AnyAsync(img =>
                        img.EntityType == ImageEntityType.Item &&
                        img.EntityId == itemId);

                if (hasImages)
                {
                    continue;
                }

                Image image = new Image
                {
                    EntityType = ImageEntityType.Item,
                    EntityId = itemId,
                    Path = $"/images/demo/{item.Category.ToString().ToLowerInvariant()}.png",
                    DisplayOrder = 0
                };

                await dbContext.Images.AddAsync(image);
            }

            await dbContext.SaveChangesAsync();
        }

        public static async Task SeedWantedItemImagesAsync(
            ApplicationDbContext dbContext)
        {
            int[] idsWithImages = { 1, 3, 4, 6, 7, 8 };

            foreach (int id in idsWithImages)
            {
                Guid wantedItemId = Guid.Parse(
                    $"20000000-0000-0000-0000-{id:D12}");

                WantedItem? wantedItem = await dbContext.WantedItems
                    .FirstOrDefaultAsync(wi => wi.Id == wantedItemId);

                if (wantedItem == null)
                {
                    continue;
                }

                bool hasImages = await dbContext.Images
                    .AnyAsync(img =>
                        img.EntityType == ImageEntityType.WantedItem &&
                        img.EntityId == wantedItemId);

                if (hasImages)
                {
                    continue;
                }

                Image image = new Image
                {
                    EntityType = ImageEntityType.WantedItem,
                    EntityId = wantedItemId,
                    Path = $"/images/demo/{wantedItem.Category.ToString().ToLowerInvariant()}.png",
                    DisplayOrder = 0
                };

                await dbContext.Images.AddAsync(image);
            }

            await dbContext.SaveChangesAsync();
        }

        private static IEnumerable<Item> GetDemoItems(
            Guid windsurferId,
            Guid kitesurferId)
        {
            return new List<Item>
            {
                CreateItem(1, Category.Windsurf, ItemType.Board,
                "Fanatic Gecko 120", "Fanatic", "Gecko", "120 L",
                2022, 850, "Freeride board in good condition.",
                3, windsurferId),

                CreateItem(3, Category.Windsurf, ItemType.Sail,
                    "NeilPryde Ryde 6.2", "NeilPryde", "Ryde", "6.2 m²",
                    2023, 390, "Lightweight freeride sail without repairs.",
                    5, windsurferId),

                CreateItem(4, Category.Windsurf, ItemType.Mast,
                    "Duotone Gold 430", "Duotone", "Gold", "430 cm",
                    2022, 250, "Well-maintained mast with protective bag.",
                    8, windsurferId),

                CreateItem(5, Category.Windsurf, ItemType.Boom,
                    "Severne Enigma 180-230", "Severne", "Enigma", "180-230 cm",
                    2021, 450, "Carbon boom with normal signs of use.",
                    12, windsurferId),
                
                CreateItem(2, Category.Kitesurf, ItemType.Kite,
                    "Duotone Evo 9m", "Duotone", "Evo", "9 m²",
                    2023, 1200, "Versatile freeride kite with minimal use.",
                    1, kitesurferId),

                CreateItem(6, Category.Kitesurf, ItemType.Kite,
                    "North Reach 12m", "North", "Reach", "12 m²",
                    2022, 950, "All-round kite in very good condition.",
                    4, kitesurferId),

                CreateItem(7, Category.Kitesurf, ItemType.Board,
                    "Cabrinha Spectrum 136", "Cabrinha", "Spectrum", "136 cm",
                    2021, 350, "Freeride twin-tip board with straps and fins.",
                    7, kitesurferId),

                CreateItem(8, Category.Kitesurf, ItemType.Bar,
                    "North Navigator Bar", "North", "Navigator", null,
                    2023, 280, "Control bar with lines in good condition.",
                    10, kitesurferId),
                
                CreateItem(9, Category.Wingfoil, ItemType.Wing,
                    "F-One Strike 5m", "F-One", "Strike", "5 m²",
                    2023, 650, "Lightweight wing without repairs.",
                    2, windsurferId),

                CreateItem(10, Category.Wingfoil, ItemType.Board,
                    "Duotone Sky Free 105L", "Duotone", "Sky Free", "105 L",
                    2024, 1100, "Wingfoil board suitable for progressing riders.",
                    6, kitesurferId),

                CreateItem(11, Category.Wingfoil, ItemType.Foil,
                    "Axis PNG 1150", "Axis", "PNG", "1150 mm",
                    2022, 780, "Front foil wing in good condition.",
                    9, windsurferId),

                CreateItem(12, Category.Wingfoil, ItemType.Wing,
                    "Ensis Spin 4.6m", "Ensis", "Spin", "4.6 m²",
                    2022, 420, "Compact wing with normal signs of use.",
                    14, kitesurferId),
                
                // Other
                CreateItem(13, Category.Other, ItemType.Harness,
                    "Mystic Warrior Harness", "Mystic", "Warrior", "L",
                    2022, 150, "Comfortable waist harness in good condition.",
                    11, kitesurferId),

                CreateItem(14, Category.Other, ItemType.Gearbag,
                    "ION Gearbag", "ION", null, "165 cm",
                    null, 90, "Padded equipment bag suitable for travelling.",
                    15, windsurferId),

                CreateItem(15, Category.Other, ItemType.Other,
                    "Dakine Roof Rack Pads", "Dakine", null, null,
                    null, 35, "Pair of roof rack pads for transporting boards.",
                    18, windsurferId)

            };
        }

        private static IEnumerable<WantedItem> GetDemoWantedItems(
            Guid windsurferId,
            Guid kitesurferId)
        {
            return new List<WantedItem>
            {
                CreateWantedItem(1, Category.Windsurf,
                    "Looking for a Duotone Super Hero 4.7",
                    "Looking for a 4.7 m² wave sail in good condition, preferably from 2022 or newer.",
                    1, windsurferId),
                
                CreateWantedItem(2, Category.Windsurf,
                    "Wanted: Freeride board 110-120L",
                    "Looking for a freeride board suitable for intermediate riders. Open to different                 brands.",
                    4, windsurferId),
                
                CreateWantedItem(3, Category.Windsurf,
                    "Looking for a 430 RDM mast",
                    "Preferably at least 75% carbon, without damage or previous repairs.",
                    2, windsurferId, true),
                
                CreateWantedItem(4, Category.Kitesurf,
                    "Wanted: Duotone Evo 9m",
                    "Looking for a used Evo kite in good condition. Ideally with a compatible control                 bar.",
                    3, kitesurferId),
                
                CreateWantedItem(5, Category.Kitesurf,
                    "Looking for a twin-tip board",
                    "Looking for a freeride twin-tip board around 136-140 cm with straps and fins.",
                    7, kitesurferId),
                
                CreateWantedItem(6, Category.Wingfoil,
                    "Wanted: Wingfoil board around 100L",
                    "Looking for a board between 95 and 110 litres suitable for a progressing rider.",
                    5, windsurferId),
                
                CreateWantedItem(7, Category.Wingfoil,
                    "Looking for a 5m wing",
                    "Interested in a lightweight wing in good condition without major repairs.",
                    6, kitesurferId, true),
                
                CreateWantedItem(8, Category.Other,
                    "Wanted: Roof rack pads",
                    "Looking for a pair of roof rack pads for transporting windsurfing equipment.",
                    9, windsurferId)
            };
        }

        private static Item CreateItem(
            int id,
            Category category,
            ItemType itemType,
            string title,
            string? brand,
            string? model,
            string? size,
            int? year,
            decimal price,
            string description,
            int daysAgo,
            Guid createdById)
        {
            return new Item
            {
                Id = Guid.Parse($"10000000-0000-0000-0000-{id:D12}"),
                Category = category,
                ItemType = itemType,
                Title = title,
                Brand = brand,
                Model = model,
                Size = size,
                Year = year,
                Price = price,
                Description = description,
                DateAdded = DateTime.UtcNow.AddDays(-daysAgo),
                CreatedById = createdById
            };
        }

        private static WantedItem CreateWantedItem(
            int id,
            Category category,
            string title,
            string description,
            int daysAgo,
            Guid createdById,
            bool isFulfilled = false)
        {
            return new WantedItem
            {
                Id = Guid.Parse($"20000000-0000-0000-0000-{id:D12}"),
                Category = category,
                Title = title,
                Description = description,
                DateAdded = DateTime.UtcNow.AddDays(-daysAgo),
                CreatedById = createdById,
                IsFulfilled = isFulfilled
            };
        }

        public static async Task SeedEventsAsync(
            ApplicationDbContext dbContext,
            UserManager<ApplicationUser> userManager)
        {
            IList<ApplicationUser> administrators =
                await userManager.GetUsersInRoleAsync(AdminRoleName);

            ApplicationUser? admin = administrators.FirstOrDefault(u => !u.IsDeleted);

            if (admin == null)
            {
                return;
            }

            foreach (Event windEvent in GetDemoEvents(admin.Id))
            {
                bool exists = await dbContext.Events
                    .IgnoreQueryFilters()
                    .AnyAsync(e => e.Id == windEvent.Id);

                if (!exists)
                {
                    await dbContext.Events.AddAsync(windEvent);

                    string? imagePath = windEvent.Id.ToString() switch
                    {
                        "30000000-0000-0000-0000-000000000001"
                            => "/images/demo/windsurf.png",

                        "30000000-0000-0000-0000-000000000002"
                            => "/images/demo/kitesurf.png",

                        "30000000-0000-0000-0000-000000000003"
                            => "/images/demo/wingfoil.png",

                        "30000000-0000-0000-0000-000000000004"
                            => "/images/demo/windsurf.png",

                        "30000000-0000-0000-0000-000000000006"
                            => "/images/demo/windsurf.png",

                        _ => null
                    };

                    if (imagePath != null)
                    {
                        await dbContext.Images.AddAsync(new Image
                        {
                            EntityType = ImageEntityType.Event,
                            EntityId = windEvent.Id,
                            Path = imagePath,
                            DisplayOrder = 0
                        });
                    }
                }

            }

            await dbContext.SaveChangesAsync();

        }

        private static IEnumerable<Event> GetDemoEvents(Guid adminId)
        {
            return new List<Event>
            {
                CreateEvent(
                    1,
                    "Black Sea Windsurf Weekend",
                    "Varna, Bulgaria",
                    "A weekend of windsurfing, equipment demonstrations and community activities.",
                    14, 16, adminId),

                CreateEvent(
                    2,
                    "Summer Kite Festival",
                    "Burgas, Bulgaria",
                    "Meet local kitesurfers and enjoy demonstrations and activities on the water.",
                    30, 32, adminId),
                
                CreateEvent(
                    3,
                    "Wingfoil Discovery Day",
                    "Pomorie, Bulgaria",
                    "Discover wingfoiling and meet experienced riders from the local community.",
                    45, 46, adminId),
                
                CreateEvent(
                    4,
                    "Winter Windsurf Gathering",
                    "Varna, Bulgaria",
                    "A community gathering for passionate windsurfers and water sports enthusiasts.",
                    -1, 1, adminId,
                    EventStatus.Ongoing),
                
                CreateEvent(
                    5,
                    "Autumn Surf Meeting",
                    "Sozopol, Bulgaria",
                    "A friendly meeting of wind sports enthusiasts along the southern Black Sea coast.",
                    -30, -28, adminId,
                    EventStatus.Finished),

                CreateEvent(
                    6,
                    "Black Sea Freestyle Challenge",
                    "Nessebar, Bulgaria",
                    "A freestyle windsurfing event bringing together riders of different experience                 levels.",
                    20, 22, adminId,
                    EventStatus.Cancelled)

            };
        }

        private static Event CreateEvent(
            int id,
            string title,
            string location,
            string description,
            int startDays,
            int endDays,
            Guid createdById,
            EventStatus status = EventStatus.Upcoming)
        {
            DateTime today = DateTime.UtcNow.Date;

            return new Event
            {
                Id = Guid.Parse($"30000000-0000-0000-0000-{id:D12}"),
                Title = title,
                Location = location,
                ShortDescription = description,
                FullDescription = description +
                    "\n\nThis is a demonstration event created for TheWindCorner.",
                Start = today.AddDays(startDays).AddHours(8),
                End = today.AddDays(endDays).AddHours(16),
                Status = status,
                CreatedById = createdById,
                DateAdded = DateTime.UtcNow
            };
        }

    }
}