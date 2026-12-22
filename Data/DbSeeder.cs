using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MHMart.Models;
using MHMart.Models.Enums;

namespace MHMart.Data;

public static class DbSeeder
{
    private static readonly TimeSpan BdOffset = TimeSpan.FromHours(6);

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var config = serviceProvider.GetRequiredService<IConfiguration>();
        var db = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        var adminEmail = GetRequiredSecret(config, "Seed:AdminEmail");
        var adminPassword = GetRequiredSecret(config, "Seed:AdminPassword");
        var customerPassword = GetRequiredSecret(config, "Seed:CustomerPassword");

        var insideDhakaFee = config.GetValue<decimal>("DeliveryFees:InsideDhaka", 60m);
        var outsideDhakaFee = config.GetValue<decimal>("DeliveryFees:OutsideDhaka", 120m);

        var rng = new Random(4340);
        var nowUtc = DateTimeOffset.UtcNow;

        // Stage 1: Roles
        string[] roles = ["Admin", "Customer"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(role));
                EnsureIdentitySuccess(roleResult, $"create role '{role}'");
            }
        }

        // Stage 2: Users (1 Admin + 3 Customers)
        await EnsureUserAsync(userManager, new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "MHMART Admin",
            PhoneNumber = "01700000000",
            DefaultShippingAddress = null,
            EmailConfirmed = true,
            CreatedAt = nowUtc.AddDays(-65)
        }, adminPassword, "Admin");

        var customerSpecs = new[]
        {
            new { FullName = "Rahim Uddin",  Email = "rahim@example.com",  Phone = "01712345678", Address = "House 12, Road 5, Dhanmondi, Dhaka 1205" },
            new { FullName = "Nusrat Jahan", Email = "nusrat@example.com", Phone = "01819876543", Address = "Flat 4B, 27 Mirpur Road, Mirpur-10, Dhaka 1216" },
            new { FullName = "Tanvir Ahmed", Email = "tanvir@example.com", Phone = "01915554321", Address = "House 8, Sector 7, Uttara, Dhaka 1230" }
        };

        var customers = new List<ApplicationUser>();
        for (int i = 0; i < customerSpecs.Length; i++)
        {
            var spec = customerSpecs[i];
            var user = await EnsureUserAsync(userManager, new ApplicationUser
            {
                UserName = spec.Email,
                Email = spec.Email,
                FullName = spec.FullName,
                PhoneNumber = spec.Phone,
                DefaultShippingAddress = spec.Address,
                EmailConfirmed = true,
                CreatedAt = nowUtc.AddDays(-(62 - i))
            }, customerPassword, "Customer");
            customers.Add(user);
        }

        // Stage 3: Categories
        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(
                new Category { Name = "Groceries" },
                new Category { Name = "Household" },
                new Category { Name = "Personal Care" },
                new Category { Name = "Beverages" },
                new Category { Name = "Snacks" }
            );
            await db.SaveChangesAsync();
        }

        // Stage 4: Products (14 total: 13 active + 1 inactive)
        if (!await db.Products.AnyAsync())
        {
            var catMap = await db.Categories.ToDictionaryAsync(c => c.Name, c => c.Id);

            db.Products.AddRange(
                new Product { Name = "Miniket Rice 5 kg", Description = "Premium polished Miniket rice for daily family meals.", Price = 420.00m, StockQuantity = 120, CategoryId = catMap["Groceries"], ImageUrl = "/images/products/seed/miniket-rice-5-kg.jpg", IsFeatured = true, IsActive = true, CreatedAt = nowUtc.AddDays(-59) },
                new Product { Name = "Soybean Oil 5 L", Description = "Fortified refined soybean cooking oil in a 5-liter jar.", Price = 870.00m, StockQuantity = 60, CategoryId = catMap["Groceries"], ImageUrl = "/images/products/seed/soybean-oil-5-l.jpg", IsFeatured = true, IsActive = true, CreatedAt = nowUtc.AddDays(-58) },
                new Product { Name = "Red Lentil (Masur Dal) 1 kg", Description = "Cleaned fine-grain red lentil (masur dal) pack.", Price = 130.00m, StockQuantity = 90, CategoryId = catMap["Groceries"], ImageUrl = "/images/products/seed/red-lentil-masur-dal-1-kg.jpg", IsFeatured = false, IsActive = true, CreatedAt = nowUtc.AddDays(-57) },
                new Product { Name = "Laundry Detergent Powder 1 kg", Description = "Deep-clean stain removal detergent powder for hand and machine wash.", Price = 185.00m, StockQuantity = 85, CategoryId = catMap["Household"], ImageUrl = "/images/products/seed/laundry-detergent-powder-1-kg.jpg", IsFeatured = true, IsActive = true, CreatedAt = nowUtc.AddDays(-56) },
                new Product { Name = "Dishwashing Liquid 750 ml", Description = "Lemon-scented grease-cutting liquid dish soap refill.", Price = 145.00m, StockQuantity = 5, CategoryId = catMap["Household"], ImageUrl = "/images/products/seed/dishwashing-liquid-750-ml.jpg", IsFeatured = false, IsActive = true, CreatedAt = nowUtc.AddDays(-55) },
                new Product { Name = "Tissue Paper Box (200 pcs)", Description = "Soft 2-ply facial tissue box for home and office use.", Price = 90.00m, StockQuantity = 150, CategoryId = catMap["Household"], ImageUrl = null, IsFeatured = false, IsActive = true, CreatedAt = nowUtc.AddDays(-54) },
                new Product { Name = "Herbal Shampoo 340 ml", Description = "Nourishing herbal hair shampoo for smooth daily care.", Price = 320.00m, StockQuantity = 45, CategoryId = catMap["Personal Care"], ImageUrl = "/images/products/seed/herbal-shampoo-340-ml.jpg", IsFeatured = true, IsActive = true, CreatedAt = nowUtc.AddDays(-53) },
                new Product { Name = "Bath Soap (Pack of 3)", Description = "Moisturizing family bath soap value pack of three bars.", Price = 165.00m, StockQuantity = 0, CategoryId = catMap["Personal Care"], ImageUrl = "/images/products/seed/bath-soap-pack-of-3.jpg", IsFeatured = false, IsActive = true, CreatedAt = nowUtc.AddDays(-52) },
                new Product { Name = "Toothpaste 200 g", Description = "Fluoride cavity-protection mint toothpaste tube.", Price = 175.00m, StockQuantity = 70, CategoryId = catMap["Personal Care"], ImageUrl = "/images/products/seed/toothpaste-200-g.jpg", IsFeatured = false, IsActive = true, CreatedAt = nowUtc.AddDays(-51) },
                new Product { Name = "Black Tea Leaf 400 g", Description = "Strong aromatic Sylhet black tea leaves for rich brew.", Price = 260.00m, StockQuantity = 3, CategoryId = catMap["Beverages"], ImageUrl = "/images/products/seed/black-tea-leaf-400-g.jpg", IsFeatured = false, IsActive = true, CreatedAt = nowUtc.AddDays(-50) },
                new Product { Name = "Instant Coffee Jar 100 g", Description = "Rich roasted soluble instant coffee granules in glass jar.", Price = 410.00m, StockQuantity = 40, CategoryId = catMap["Beverages"], ImageUrl = "/images/products/seed/instant-coffee-jar-100-g.jpg", IsFeatured = true, IsActive = true, CreatedAt = nowUtc.AddDays(-49) },
                new Product { Name = "Mineral Water 1.5 L (Pack of 6)", Description = "Pure bottled drinking water family pack of six 1.5L bottles.", Price = 150.00m, StockQuantity = 200, CategoryId = catMap["Beverages"], ImageUrl = "/images/products/seed/mineral-water-1-5-l-pack-of-6.jpg", IsFeatured = false, IsActive = true, CreatedAt = nowUtc.AddDays(-48) },
                new Product { Name = "Salted Potato Chips 100 g", Description = "Crispy classic salted potato chips party snack pack.", Price = 55.00m, StockQuantity = 180, CategoryId = catMap["Snacks"], ImageUrl = "/images/products/seed/salted-potato-chips-100-g.jpg", IsFeatured = true, IsActive = true, CreatedAt = nowUtc.AddDays(-47) },
                new Product { Name = "Chocolate Cookies 300 g", Description = "Crunchy chocolate chip cookies tin pack (discontinued item).", Price = 120.00m, StockQuantity = 90, CategoryId = catMap["Snacks"], ImageUrl = "/images/products/seed/chocolate-cookies-300-g.jpg", IsFeatured = false, IsActive = false, CreatedAt = nowUtc.AddDays(-46) }
            );
            await db.SaveChangesAsync();
        }

        // Stage 5: 130 Historical Orders + OrderItems (atomic transaction)
        if (!await db.Orders.AnyAsync())
        {
            await using var tx = await db.Database.BeginTransactionAsync();

            var allProducts = await db.Products.OrderBy(p => p.Id).ToListAsync();
            var inactiveProduct = allProducts.First(p => !p.IsActive);

            var nowLocal = nowUtc.ToOffset(BdOffset);
            int daysSinceMonday = ((int)nowLocal.DayOfWeek + 6) % 7;
            var currentWeekMondayLocal = new DateTimeOffset(nowLocal.Date.AddDays(-daysSinceMonday), BdOffset);
            var weekStart0Local = currentWeekMondayLocal.AddDays(-49);

            var currentMonthStartLocal = new DateTimeOffset(nowLocal.Year, nowLocal.Month, 1, 0, 0, 0, BdOffset);
            var monthStart0Local = currentMonthStartLocal.AddMonths(-11);

            var timestamps = new List<(DateTimeOffset OrderDateUtc, char Band, int Year)>();

            // Band A: 54 orders across 8 Monday-start weeks [weekStart0, now]
            int[] weeklyCounts = [5, 6, 6, 7, 8, 7, 9, 6];
            for (int w = 0; w < 8; w++)
            {
                var wStart = weekStart0Local.AddDays(w * 7);
                var wEnd = wStart.AddDays(7);
                if (wEnd > nowLocal) wEnd = nowLocal;

                for (int k = 0; k < weeklyCounts[w]; k++)
                {
                    var dtLocal = RandomLocalTimestamp(rng, wStart, wEnd);
                    timestamps.Add((dtLocal.ToUniversalTime(), 'A', dtLocal.Year));
                }
            }

            // Band B: 36 orders spread round-robin across calendar months before weekStart0
            var bandBMonths = new List<(DateTimeOffset Start, DateTimeOffset End)>();
            var cursor = monthStart0Local;
            while (cursor < weekStart0Local)
            {
                var nextMonth = cursor.AddMonths(1);
                var end = nextMonth < weekStart0Local ? nextMonth : weekStart0Local;
                bandBMonths.Add((cursor, end));
                cursor = nextMonth;
            }

            for (int i = 0; i < 36; i++)
            {
                var bucket = bandBMonths[i % bandBMonths.Count];
                var dtLocal = RandomLocalTimestamp(rng, bucket.Start, bucket.End);
                timestamps.Add((dtLocal.ToUniversalTime(), 'B', dtLocal.Year));
            }

            // Band C: 40 orders across currentYear - 1 (20), currentYear - 2 (12), currentYear - 3 (8)
            var yearlySpecs = new[]
            {
                new { Year = nowLocal.Year - 1, Count = 20 },
                new { Year = nowLocal.Year - 2, Count = 12 },
                new { Year = nowLocal.Year - 3, Count = 8 }
            };

            foreach (var ySpec in yearlySpecs)
            {
                var yStart = new DateTimeOffset(ySpec.Year, 1, 1, 0, 0, 0, BdOffset);
                var yEnd = new DateTimeOffset(ySpec.Year, 12, 31, 23, 59, 0, BdOffset);
                var maxAllowed = monthStart0Local.AddDays(-1);
                if (yEnd > maxAllowed) yEnd = maxAllowed;

                for (int i = 0; i < ySpec.Count; i++)
                {
                    var dtLocal = RandomLocalTimestamp(rng, yStart, yEnd);
                    timestamps.Add((dtLocal.ToUniversalTime(), 'C', ySpec.Year));
                }
            }

            timestamps = timestamps.OrderBy(t => t.OrderDateUtc).ToList();

            var statuses = Enumerable.Repeat(OrderStatus.Delivered, timestamps.Count).ToArray();

            // 8 Cancelled: 2 in Band A (outside newest 10), 3 in Band B, 3 in Band C (1 per year)
            var bandAEligible = Enumerable.Range(0, timestamps.Count - 10)
                .Where(i => timestamps[i].Band == 'A').ToList();
            foreach (var idx in PickRandomIndices(rng, bandAEligible, 2))
                statuses[idx] = OrderStatus.Cancelled;

            var bandBEligible = Enumerable.Range(0, timestamps.Count)
                .Where(i => timestamps[i].Band == 'B').ToList();
            foreach (var idx in PickRandomIndices(rng, bandBEligible, 3))
                statuses[idx] = OrderStatus.Cancelled;

            foreach (var ySpec in yearlySpecs)
            {
                var yearEligible = Enumerable.Range(0, timestamps.Count)
                    .Where(i => timestamps[i].Band == 'C' && timestamps[i].Year == ySpec.Year).ToList();
                foreach (var idx in PickRandomIndices(rng, yearEligible, 1))
                    statuses[idx] = OrderStatus.Cancelled;
            }

            // Newest 10 orders in Band A: 3 Shipped, 3 Processing, 4 Pending
            int newestStart = timestamps.Count - 10;
            statuses[newestStart + 0] = OrderStatus.Shipped;
            statuses[newestStart + 1] = OrderStatus.Shipped;
            statuses[newestStart + 2] = OrderStatus.Shipped;
            statuses[newestStart + 3] = OrderStatus.Processing;
            statuses[newestStart + 4] = OrderStatus.Processing;
            statuses[newestStart + 5] = OrderStatus.Processing;
            statuses[newestStart + 6] = OrderStatus.Pending;
            statuses[newestStart + 7] = OrderStatus.Pending;
            statuses[newestStart + 8] = OrderStatus.Pending;
            statuses[newestStart + 9] = OrderStatus.Pending;

            string[] outsideDhakaAddresses =
            [
                "Plot 21, Agrabad Commercial Area, Chattogram 4100",
                "House 9, Zindabazar, Sylhet 3100",
                "Holding 45, Shaheb Bazar, Rajshahi 6100"
            ];

            var forcedInactiveOrders = new HashSet<int>(
                PickRandomIndices(rng, Enumerable.Range(0, 100).ToList(), 4));

            var orders = new List<Order>(timestamps.Count);
            for (int i = 0; i < timestamps.Count; i++)
            {
                var (orderDateUtc, _, _) = timestamps[i];
                var status = statuses[i];

                int custRoll = rng.Next(100);
                var customer = custRoll < 45 ? customers[0] : (custRoll < 80 ? customers[1] : customers[2]);

                bool isInside = rng.Next(100) < 70;
                var zone = isInside ? DeliveryZone.InsideDhaka : DeliveryZone.OutsideDhaka;
                var deliveryFee = isInside ? insideDhakaFee : outsideDhakaFee;
                var shippingAddress = isInside
                    ? customer.DefaultShippingAddress!
                    : outsideDhakaAddresses[rng.Next(outsideDhakaAddresses.Length)];

                int itemRoll = rng.Next(100);
                int lineCount = itemRoll < 40 ? 1 : (itemRoll < 70 ? 2 : (itemRoll < 90 ? 3 : 4));

                var selectedProducts = allProducts
                    .OrderBy(_ => rng.Next())
                    .Take(lineCount)
                    .ToList();

                if (forcedInactiveOrders.Contains(i) && !selectedProducts.Any(p => p.Id == inactiveProduct.Id))
                {
                    selectedProducts[0] = inactiveProduct;
                }

                var orderItems = new List<OrderItem>(selectedProducts.Count);
                decimal subTotal = 0m;

                foreach (var prod in selectedProducts)
                {
                    int qty = rng.Next(1, 5);
                    subTotal += prod.Price * qty;
                    orderItems.Add(new OrderItem
                    {
                        ProductId = prod.Id,
                        ProductName = prod.Name,
                        UnitPrice = prod.Price,
                        Quantity = qty
                    });
                }

                DateTimeOffset? updatedAt = status == OrderStatus.Pending
                    ? null
                    : ClampUpdatedAt(nowUtc, orderDateUtc, status, rng);

                orders.Add(new Order
                {
                    UserId = customer.Id,
                    OrderDate = orderDateUtc,
                    Status = status,
                    ShippingName = customer.FullName,
                    ShippingPhone = customer.PhoneNumber ?? "01700000000",
                    ShippingAddress = shippingAddress,
                    DeliveryZone = zone,
                    DeliveryFee = deliveryFee,
                    SubTotal = subTotal,
                    GrandTotal = subTotal + deliveryFee,
                    PaymentMethod = "CashOnDelivery",
                    PaymentStatus = status == OrderStatus.Delivered ? PaymentStatus.Paid : PaymentStatus.Unpaid,
                    TransactionId = null,
                    GatewayReference = null,
                    PaidAt = status == OrderStatus.Delivered ? updatedAt : null,
                    UpdatedAt = updatedAt,
                    OrderItems = orderItems
                });
            }

            db.Orders.AddRange(orders);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
    }

    private static string GetRequiredSecret(IConfiguration config, string key)
    {
        var value = config[key];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Missing required configuration secret '{key}'. " +
                $"Set it via User Secrets: dotnet user-secrets set \"{key}\" \"<value>\"");
        }
        return value;
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationUser candidate,
        string password,
        string role)
    {
        var existing = await userManager.FindByEmailAsync(candidate.Email!);
        if (existing is not null) return existing;

        var createResult = await userManager.CreateAsync(candidate, password);
        EnsureIdentitySuccess(createResult, $"create user '{candidate.Email}'");

        var roleResult = await userManager.AddToRoleAsync(candidate, role);
        EnsureIdentitySuccess(roleResult, $"assign role '{role}' to '{candidate.Email}'");

        return candidate;
    }

    private static void EnsureIdentitySuccess(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Failed to {action}: {errors}");
        }
    }

    private static DateTimeOffset RandomLocalTimestamp(Random rng, DateTimeOffset startLocal, DateTimeOffset endLocal)
    {
        if (endLocal <= startLocal) return startLocal;

        int totalDays = Math.Max(1, (int)(endLocal.Date - startLocal.Date).TotalDays);
        var chosenDate = startLocal.Date.AddDays(rng.Next(totalDays));
        int hour = rng.Next(8, 23); // 08:00..22:59 local
        int minute = rng.Next(0, 60);
        int second = rng.Next(0, 60);

        var candidate = new DateTimeOffset(chosenDate.Year, chosenDate.Month, chosenDate.Day, hour, minute, second, BdOffset);
        if (candidate < startLocal) return startLocal;
        if (candidate >= endLocal) return endLocal.AddMinutes(-1);
        return candidate;
    }

    private static List<int> PickRandomIndices(Random rng, List<int> pool, int count)
    {
        return pool.OrderBy(_ => rng.Next()).Take(Math.Min(count, pool.Count)).ToList();
    }

    private static DateTimeOffset ClampUpdatedAt(DateTimeOffset nowUtc, DateTimeOffset orderDateUtc, OrderStatus status, Random rng)
    {
        TimeSpan offset = status switch
        {
            OrderStatus.Processing => TimeSpan.FromHours(rng.Next(2, 13)),
            OrderStatus.Shipped => TimeSpan.FromHours(rng.Next(12, 37)),
            OrderStatus.Delivered => TimeSpan.FromHours(rng.Next(48, 121)),
            OrderStatus.Cancelled => TimeSpan.FromHours(rng.Next(1, 49)),
            _ => TimeSpan.Zero
        };

        var candidate = orderDateUtc.Add(offset);
        return candidate > nowUtc ? nowUtc : candidate;
    }
}