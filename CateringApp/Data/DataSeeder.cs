using CateringApp.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CateringApp.Data
{
    public static class DataSeeder
    {
        private static readonly Random Rng = new(42);

        private static readonly (string District, double Lat, double Lng)[] AnkaraDistricts =
        {
            ("Çankaya", 39.9042, 32.8597),
            ("Kızılay", 39.9208, 32.8541),
            ("Bahçelievler", 39.9333, 32.8167),
            ("Keçiören", 39.9667, 32.8833),
            ("Etimesgut", 39.9500, 32.6833),
            ("Mamak", 39.9167, 32.9167),
            ("Altındağ", 39.9417, 32.8750),
            ("Sincan", 39.9667, 32.6167),
            ("Gölbaşı", 39.7833, 32.8167),
            ("Pursaklar", 40.0333, 32.9000),
        };

        private static readonly string[] TurkishComments =
        {
            "Lezzet harikaydı, kesinlikle tekrar sipariş vereceğim.",
            "Porsiyonlar doyurucuydu, servis de hızlıydı.",
            "Fiyat performans açısından çok iyi, tavsiye ederim.",
            "Özel günümüz için sipariş verdik, herkes çok beğendi.",
            "Malzemeler taze, sunum özenliydi.",
            "Beklediğimden daha lezzetli çıktı, elinize sağlık.",
            "Kurye biraz geç geldi ama yemek sıcacıktı.",
            "Kurumsal etkinliğimiz için mükemmel bir tercih oldu.",
            "Menü çeşitliliği bol, herkes için bir şey var.",
            "Geleneksel lezzeti modern sunumla buluşturmuşlar.",
            "Paketleme düzgündü, hiçbir şey dağılmamıştı.",
            "Yoğun saatte bile kaliteyi korumuşlar.",
            "Aile yemeğimiz için ideal porsiyonlar.",
            "Tatlıları özellikle çok beğendik.",
            "Salata ve ana yemek dengesi çok iyiydi.",
        };

        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var db = serviceProvider.GetRequiredService<AppDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            if (await db.Caterers.CountAsync() >= 105) return;

            await SeedCustomersAsync(userManager);

            if (await db.Caterers.CountAsync() < 10)
                await SeedBaseCaterersAsync(db, userManager);

            await SeedAdditionalDistrictCaterersAsync(db, userManager);
            await SeedCityCaterersAsync(db, userManager);
            await SeedOrdersAndRatingsAsync(db, userManager);
        }

        private static async Task SeedCustomersAsync(UserManager<ApplicationUser> userManager)
        {
            for (int i = 1; i <= 15; i++)
            {
                var email = $"customer{i}@yummyyey.com";
                if (await userManager.FindByEmailAsync(email) != null) continue;

                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = $"Müşteri {i}",
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                var result = await userManager.CreateAsync(user, "Customer123!");
                if (result.Succeeded)
                    await userManager.AddToRoleAsync(user, "User");
            }
        }

        private static async Task SeedBaseCaterersAsync(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            var catererData = GetBaseCatererDefinitions();
            int index = 1;
            foreach (var data in catererData)
            {
                await CreateCatererAsync(db, userManager, data, index++);
            }
        }

        private static async Task SeedAdditionalDistrictCaterersAsync(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            var categories = new[] { "Kebap", "Pizza", "Burger", "Sushi", "Turkish", "Salad", "Dessert", "Vegan", "Seafood" };
            var suffixes = new[]
            {
                "Lezzet Durağı", "Sofrası", "Mutfağı", "Evi", "Köşesi",
                "Bistro", "Lokantası", "Atölyesi", "Bahçesi"
            };

            int catererIndex = await db.Caterers.CountAsync() + 1;
            int emailIndex = catererIndex;

            foreach (var (district, baseLat, baseLng) in AnkaraDistricts)
            {
                var existingInDistrict = await db.Caterers
                    .CountAsync(c => c.Address != null && c.Address.Contains(district));
                int toAdd = Math.Max(0, 10 - existingInDistrict);

                for (int i = 0; i < toAdd; i++)
                {
                    var category = categories[i % categories.Length];
                    var suffix = suffixes[i % suffixes.Length];
                    var latOffset = (Rng.NextDouble() - 0.5) * 0.02;
                    var lngOffset = (Rng.NextDouble() - 0.5) * 0.02;

                    var def = new CatererSeedDefinition
                    {
                        Email = $"caterer{emailIndex}@yummyyey.com",
                        FullName = $"{district} İşletmeci {i + 2}",
                        BusinessName = $"{district} {category} {suffix}",
                        Description = $"{district} bölgesinde {category.ToLower()} lezzetleri sunan güvenilir catering partneri.",
                        Address = $"{district}, Ankara",
                        Latitude = baseLat + latOffset,
                        Longitude = baseLng + lngOffset,
                        Category = category,
                        ServiceRadiusKm = 12 + Rng.Next(0, 10),
                        MenuItems = GetMenuItemsForCategory(category)
                    };

                    await CreateCatererAsync(db, userManager, def, emailIndex);
                    emailIndex++;
                }
            }
        }

        private static async Task SeedCityCaterersAsync(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            var cityCaterers = new[]
            {
                new CatererSeedDefinition
                {
                    Email = "istanbul@yummyyey.com",
                    FullName = "Ahmet Kaya",
                    BusinessName = "İstanbul Mutfağı",
                    Description = "Kadıköy'de otantik İstanbul mutfağı lezzetleri.",
                    Address = "Kadıköy, İstanbul",
                    Latitude = 40.9909,
                    Longitude = 29.0249,
                    Category = "Turkish",
                    ServiceRadiusKm = 20,
                    MenuItems = GetMenuItemsForCategory("Turkish")
                },
                new CatererSeedDefinition
                {
                    Email = "izmir@yummyyey.com",
                    FullName = "Deniz Arslan",
                    BusinessName = "İzmir Tarihi Kumrucu",
                    Description = "Konak'ta efsanevi İzmir kumru ve sandviç lezzetleri.",
                    Address = "Konak, İzmir",
                    Latitude = 38.4189,
                    Longitude = 27.1287,
                    Category = "Sandwich",
                    ServiceRadiusKm = 15,
                    MenuItems = GetSandwichMenuItems()
                },
                new CatererSeedDefinition
                {
                    Email = "bursa@yummyyey.com",
                    FullName = "Murat Yıldız",
                    BusinessName = "Bursa İskender Evi",
                    Description = "Osmangazi'de gerçek Bursa İskender kebabı.",
                    Address = "Osmangazi, Bursa",
                    Latitude = 40.1956,
                    Longitude = 29.0601,
                    Category = "Kebap",
                    ServiceRadiusKm = 18,
                    MenuItems = GetMenuItemsForCategory("Kebap")
                },
                new CatererSeedDefinition
                {
                    Email = "antalya@yummyyey.com",
                    FullName = "Selin Demir",
                    BusinessName = "Antalya Balık Evi",
                    Description = "Muratpaşa'da günlük taze deniz ürünleri.",
                    Address = "Muratpaşa, Antalya",
                    Latitude = 36.8841,
                    Longitude = 30.7056,
                    Category = "Seafood",
                    ServiceRadiusKm = 16,
                    MenuItems = GetMenuItemsForCategory("Seafood")
                },
                new CatererSeedDefinition
                {
                    Email = "gaziantep@yummyyey.com",
                    FullName = "Fatih Özkan",
                    BusinessName = "Gaziantep Lahmacun",
                    Description = "Şahinbey'de fırından çıkan Antep lahmacun ve kebap.",
                    Address = "Şahinbey, Gaziantep",
                    Latitude = 37.0662,
                    Longitude = 37.3833,
                    Category = "Turkish",
                    ServiceRadiusKm = 14,
                    MenuItems = GetMenuItemsForCategory("Kebap")
                },
            };

            int idx = await db.Caterers.CountAsync() + 1;
            foreach (var def in cityCaterers)
            {
                if (await db.Caterers.AnyAsync(c => c.BusinessName == def.BusinessName)) continue;
                await CreateCatererAsync(db, userManager, def, idx++);
            }
        }

        private static async Task SeedOrdersAndRatingsAsync(AppDbContext db, UserManager<ApplicationUser> userManager)
        {
            var customers = new List<ApplicationUser>();
            for (int i = 1; i <= 15; i++)
            {
                var u = await userManager.FindByEmailAsync($"customer{i}@yummyyey.com");
                if (u != null) customers.Add(u);
            }
            if (!customers.Any()) return;

            var caterers = await db.Caterers
                .Include(c => c.MenuItems)
                .Where(c => c.IsApproved)
                .ToListAsync();

            foreach (var caterer in caterers)
            {
                var existingRatingCount = await db.Ratings
                    .CountAsync(r => r.CatererId == caterer.Id && r.MenuItemId == null);
                if (existingRatingCount >= 10) continue;

                var menuItem = caterer.MenuItems.FirstOrDefault();
                if (menuItem == null) continue;

                var usersForRatings = customers.OrderBy(_ => Rng.Next()).Take(10).ToList();
                int ratingIndex = 0;

                foreach (var customer in usersForRatings)
                {
                    if (ratingIndex >= 10) break;

                    var order = new Order
                    {
                        UserId = customer.Id,
                        CatererId = caterer.Id,
                        Status = OrderStatus.Delivered,
                        TotalAmount = menuItem.BasePrice,
                        DeliveryAddress = caterer.Address ?? "Teslimat adresi",
                        CreatedAt = DateTime.UtcNow.AddDays(-Rng.Next(5, 60)),
                        UpdatedAt = DateTime.UtcNow.AddDays(-Rng.Next(1, 5))
                    };
                    db.Orders.Add(order);
                    await db.SaveChangesAsync();

                    db.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.Id,
                        MenuItemId = menuItem.Id,
                        Quantity = 1,
                        UnitPrice = menuItem.BasePrice
                    });
                    await db.SaveChangesAsync();

                    var score = Rng.Next(3, 6);
                    db.Ratings.Add(new Rating
                    {
                        UserId = customer.Id,
                        OrderId = order.Id,
                        CatererId = caterer.Id,
                        MenuItemId = null,
                        Score = score,
                        Comment = TurkishComments[Rng.Next(TurkishComments.Length)],
                        CreatedAt = order.CreatedAt.AddHours(Rng.Next(2, 48))
                    });
                    await db.SaveChangesAsync();
                    ratingIndex++;
                }
            }
        }

        private static async Task CreateCatererAsync(
            AppDbContext db,
            UserManager<ApplicationUser> userManager,
            CatererSeedDefinition data,
            int index)
        {
            if (await userManager.FindByEmailAsync(data.Email) != null) return;
            if (await db.Caterers.AnyAsync(c => c.BusinessName == data.BusinessName)) return;

            var user = new ApplicationUser
            {
                UserName = data.Email,
                Email = data.Email,
                FullName = data.FullName,
                EmailConfirmed = true,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(user, "Caterer123!");
            if (!result.Succeeded) return;

            await userManager.AddToRoleAsync(user, "Caterer");

            var caterer = new Caterer
            {
                UserId = user.Id,
                BusinessName = data.BusinessName,
                Description = data.Description,
                Address = data.Address,
                Latitude = data.Latitude,
                Longitude = data.Longitude,
                ServiceRadiusKm = data.ServiceRadiusKm,
                Category = data.Category,
                IsApproved = true,
                CreatedAt = DateTime.UtcNow
            };

            db.Caterers.Add(caterer);
            await db.SaveChangesAsync();

            foreach (var (name, description, price) in data.MenuItems)
            {
                db.MenuItems.Add(new MenuItem
                {
                    CatererId = caterer.Id,
                    Name = name,
                    Description = description,
                    BasePrice = price,
                    IsAvailable = true,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await db.SaveChangesAsync();
        }

        private static (string, string, decimal)[] GetSandwichMenuItems() => new[]
        {
            ("Klasik Kumru", "Sosis, sucuk, kaşar, domates, turşu", 95m),
            ("Bol Malzemeli Kumru", "Ekstra sucuk ve kaşar ile", 115m),
            ("Tost Sandviç", "Kaşarlı karışık tost", 75m),
            ("Döner Sandviç", "Tavuk döner, sos, marul", 90m),
            ("Köfte Ekmek", "Izgara köfte, soğan, domates", 100m),
            ("Patso", "Patates kızartması, sosis, sos", 85m),
            ("Tavuklu Sandviç", "Izgara tavuk, marul, özel sos", 95m),
            ("Vejetaryen Sandviç", "Sebze, humus, roka", 80m),
            ("Menemen Tost", "Menemenli özel tost", 88m),
            ("Ayran + Kumru Menü", "Kumru ve ayran set menü", 110m),
        };

        private static (string, string, decimal)[] GetMenuItemsForCategory(string category) => category switch
        {
            "Kebap" => new[]
            {
                ("Adana Kebap", "Acılı kıyma kebap, lavaş ile", 145m),
                ("Urfa Kebap", "Acısız kıyma kebap", 140m),
                ("Kuzu Şiş", "Marine kuzu şiş", 185m),
                ("Tavuk Şiş", "Izgara tavuk şiş", 135m),
                ("Karışık Izgara", "Adana, şiş, köfte tabağı", 225m),
                ("Lahmacun (4 Adet)", "İnce hamur lahmacun", 95m),
                ("Pide Kuşbaşı", "Kuşbaşı etli pide", 165m),
                ("Köfte Ekmek", "Izgara köfte dürüm", 90m),
                ("Kebap Tabağı", "Özel kebap tabağı", 260m),
                ("Döner Porsiyon", "Döner, pilav, salata", 120m),
            },
            "Pizza" => new[]
            {
                ("Margherita", "Domates, mozzarella, fesleğen", 130m),
                ("Diavola", "Acı sucuk, mozzarella", 155m),
                ("Quattro Formaggi", "Dört peynirli pizza", 170m),
                ("Prosciutto e Rucola", "Jambon, roka, parmesan", 180m),
                ("Truffle Pizza", "Truffle yağı, mantar", 210m),
                ("BBQ Chicken Pizza", "Tavuk, BBQ sos", 165m),
                ("Calzone", "Kapalı pizza", 155m),
                ("Pasta Carbonara", "Kremalı makarna", 145m),
                ("Tiramisu", "İtalyan tatlısı", 95m),
                ("Garlic Bread", "Sarımsaklı ekmek", 70m),
            },
            "Burger" => new[]
            {
                ("Classic Burger", "180g dana köfte", 145m),
                ("BBQ Burger", "Smoky BBQ soslu", 165m),
                ("Mushroom Burger", "Mantar, İsviçre peyniri", 170m),
                ("Chicken Burger", "Çıtır tavuk burger", 140m),
                ("Double Smash", "Çift katlı smash", 195m),
                ("Veggie Burger", "Sebzeli köfte", 125m),
                ("Patates (Büyük)", "Çıtır patates", 65m),
                ("Soğan Halkası", "Çıtır soğan halkası", 75m),
                ("Combo Menü", "Burger + patates + içecek", 185m),
                ("Milkshake", "Çikolata veya vanilya", 95m),
            },
            "Sushi" => new[]
            {
                ("Salmon Nigiri (8)", "Taze somon nigiri", 185m),
                ("Tuna Maki (8)", "Ton balıklı maki", 165m),
                ("Dragon Roll", "Karides tempura roll", 220m),
                ("Rainbow Roll", "Karışık balık roll", 245m),
                ("Edamame", "Tuzlu edamame", 75m),
                ("Miso Çorba", "Geleneksel miso", 80m),
                ("California Roll (8)", "Yengeç roll", 155m),
                ("Sashimi Tabağı", "12 parça sashimi", 280m),
                ("Gyoza (6)", "Japon mantısı", 120m),
                ("Bento Kutusu", "Karma bento set", 295m),
            },
            "Salad" => new[]
            {
                ("Caesar Salata", "Marul, parmesan, kruton", 110m),
                ("Akdeniz Kasesi", "Bulgur, sebze, limon sos", 120m),
                ("Ton Salatası", "Ton, fasulye, sebze", 135m),
                ("Tavuk Kasesi", "Izgara tavuk, kinoa", 150m),
                ("Falafel Wrap", "Falafel dürüm", 125m),
                ("Ispanak Salatası", "Ispanak, feta, ceviz", 115m),
                ("Smoothie Bowl", "Acai, granola", 130m),
                ("Detox Çorbası", "Brokoli çorbası", 90m),
                ("Protein Kasesi", "Mercimek, nohut", 140m),
                ("Meyve Kasesi", "Mevsim meyveleri", 105m),
            },
            "Dessert" => new[]
            {
                ("Baklava (1 kg)", "Antep fıstıklı baklava", 280m),
                ("Sütlü Nuriye", "Fıstıklı nuriye", 180m),
                ("Künefe", "Tel kadayıf künefe", 120m),
                ("Kadayıf Dolması", "Cevizli kadayıf", 150m),
                ("Kazandibi", "Karamelize süt tatlısı", 130m),
                ("Muhallebi", "Gül suyu muhallebi", 85m),
                ("Profiterol", "Çikolatalı profiterol", 110m),
                ("Revani", "Şerbetli revani", 120m),
                ("Lokma (50 Adet)", "Şerbetli lokma", 95m),
                ("Özel Pasta (1 kg)", "Sipariş pasta", 350m),
            },
            "Vegan" => new[]
            {
                ("Jackfruit Burger", "BBQ jackfruit burger", 145m),
                ("Tofu Scramble", "Baharatlı tofu kahvaltı", 120m),
                ("Mercimek Köfte", "10 adet mercimek köfte", 100m),
                ("Buddha Bowl", "Kavrulmuş sebze kasesi", 140m),
                ("Vegan Lazanya", "Sebzeli lazanya", 155m),
                ("Nohut Köri", "Hindistan cevizi köri", 135m),
                ("Chia Puding", "Mango chia puding", 95m),
                ("Vegan Tart", "Çikolatalı vegan tart", 110m),
                ("Yeşil Smoothie", "Ispanak smoothie", 80m),
                ("Vegan Pizza", "Cashew peynirli pizza", 150m),
            },
            "Seafood" => new[]
            {
                ("Levrek Izgara", "Izgara levrek", 195m),
                ("Çipura Fırın", "Fırın çipura", 185m),
                ("Karides Güveç", "Karides güveç", 165m),
                ("Kalamar Tava", "Çıtır kalamar", 145m),
                ("Balık Çorbası", "Taze balık çorbası", 90m),
                ("Midye Dolma (10)", "Pirinçli midye", 110m),
                ("Hamsi Tava", "Karadeniz hamsisi", 120m),
                ("Deniz Ürünleri Tabağı", "Karışık deniz tabağı", 285m),
                ("Balık Ekmek", "Izgara balık ekmek", 95m),
                ("Ahtapot Salatası", "Zeytinyağlı ahtapot", 175m),
            },
            _ => new[]
            {
                ("Kayseri Mantısı", "El açması mantı", 130m),
                ("Su Böreği", "Peynirli börek", 90m),
                ("Tarhana Çorbası", "Ev yapımı tarhana", 80m),
                ("Yaprak Sarma", "10 adet sarma", 140m),
                ("İç Pilav", "Tereyağlı pilav", 95m),
                ("Karnıyarık", "Kıymalı patlıcan", 135m),
                ("Gözleme (2)", "Peynirli gözleme", 100m),
                ("Hünkar Beğendi", "Patlıcan püresi üstü et", 175m),
                ("Ayran (1 L)", "Ev yapımı ayran", 50m),
                ("Kadayıflı Muhallebi", "Tatlı", 95m),
            },
        };

        private static CatererSeedDefinition[] GetBaseCatererDefinitions() => new[]
        {
            new CatererSeedDefinition
            {
                Email = "caterer1@yummyyey.com", FullName = "Mehmet Yılmaz",
                BusinessName = "Kapadokya Kebap Evi",
                Description = "Ankara'nın kalbinde otantik Türk kebap lezzetleri. 20 yıllık deneyimle mangal ustası.",
                Address = "Çankaya, Ankara", Latitude = 39.9042, Longitude = 32.8597,
                Category = "Kebap", ServiceRadiusKm = 15,
                MenuItems = GetMenuItemsForCategory("Kebap")
            },
            new CatererSeedDefinition
            {
                Email = "caterer2@yummyyey.com", FullName = "Selin Tanaka",
                BusinessName = "Bosphorus Sushi",
                Description = "Japon mutfağının en seçkin lezzetleri Ankara'da.",
                Address = "Kızılay, Ankara", Latitude = 39.9208, Longitude = 32.8541,
                Category = "Sushi", ServiceRadiusKm = 10,
                MenuItems = GetMenuItemsForCategory("Sushi")
            },
            new CatererSeedDefinition
            {
                Email = "caterer3@yummyyey.com", FullName = "Can Öztürk",
                BusinessName = "Saray Burger Co.",
                Description = "El yapımı 180g dana burger, özel sos ve taze malzemelerle.",
                Address = "Bahçelievler, Ankara", Latitude = 39.9333, Longitude = 32.8167,
                Category = "Burger", ServiceRadiusKm = 12,
                MenuItems = GetMenuItemsForCategory("Burger")
            },
            new CatererSeedDefinition
            {
                Email = "caterer4@yummyyey.com", FullName = "Fatma Arslan",
                BusinessName = "Çırağan Pizza",
                Description = "Napolitana usulü odun fırınında pişirilen pizzalar.",
                Address = "Keçiören, Ankara", Latitude = 39.9667, Longitude = 32.8833,
                Category = "Pizza", ServiceRadiusKm = 18,
                MenuItems = GetMenuItemsForCategory("Pizza")
            },
            new CatererSeedDefinition
            {
                Email = "caterer5@yummyyey.com", FullName = "Ayşe Koç",
                BusinessName = "Yeşil Bahçe Salata",
                Description = "Organik sebzelerle sağlıklı salata kaseleri.",
                Address = "Etimesgut, Ankara", Latitude = 39.9500, Longitude = 32.6833,
                Category = "Salad", ServiceRadiusKm = 12,
                MenuItems = GetMenuItemsForCategory("Salad")
            },
            new CatererSeedDefinition
            {
                Email = "caterer6@yummyyey.com", FullName = "Hüseyin Demir",
                BusinessName = "Topkapı Tatlıcısı",
                Description = "Osmanlı geleneğinden el yapımı tatlılar.",
                Address = "Mamak, Ankara", Latitude = 39.9167, Longitude = 32.9167,
                Category = "Dessert", ServiceRadiusKm = 20,
                MenuItems = GetMenuItemsForCategory("Dessert")
            },
            new CatererSeedDefinition
            {
                Email = "caterer7@yummyyey.com", FullName = "Zeynep Kaya",
                BusinessName = "Ankara Mantı Evi",
                Description = "El açması geleneksel Kayseri mantısı.",
                Address = "Altındağ, Ankara", Latitude = 39.9417, Longitude = 32.8750,
                Category = "Turkish", ServiceRadiusKm = 14,
                MenuItems = GetMenuItemsForCategory("Turkish")
            },
            new CatererSeedDefinition
            {
                Email = "caterer8@yummyyey.com", FullName = "Burak Çelik",
                BusinessName = "Deniz Balık Restaurant",
                Description = "Karadeniz ve Ege'nin taze deniz ürünleri.",
                Address = "Sincan, Ankara", Latitude = 39.9667, Longitude = 32.6167,
                Category = "Seafood", ServiceRadiusKm = 16,
                MenuItems = GetMenuItemsForCategory("Seafood")
            },
            new CatererSeedDefinition
            {
                Email = "caterer9@yummyyey.com", FullName = "Elif Şahin",
                BusinessName = "Vegan Mutfak",
                Description = "Yüzde yüz bitkisel vegan mutfak.",
                Address = "Gölbaşı, Ankara", Latitude = 39.7833, Longitude = 32.8167,
                Category = "Vegan", ServiceRadiusKm = 20,
                MenuItems = GetMenuItemsForCategory("Vegan")
            },
            new CatererSeedDefinition
            {
                Email = "caterer10@yummyyey.com", FullName = "İbrahim Osmanoğlu",
                BusinessName = "Osmanlı Sofrası",
                Description = "Osmanlı saray mutfağından ilham alınan yemekler.",
                Address = "Pursaklar, Ankara", Latitude = 40.0333, Longitude = 32.9000,
                Category = "Turkish", ServiceRadiusKm = 25,
                MenuItems = GetMenuItemsForCategory("Turkish")
            },
        };

        private class CatererSeedDefinition
        {
            public string Email { get; set; } = "";
            public string FullName { get; set; } = "";
            public string BusinessName { get; set; } = "";
            public string Description { get; set; } = "";
            public string Address { get; set; } = "";
            public double Latitude { get; set; }
            public double Longitude { get; set; }
            public string Category { get; set; } = "";
            public double ServiceRadiusKm { get; set; }
            public (string, string, decimal)[] MenuItems { get; set; } = Array.Empty<(string, string, decimal)>();
        }
    }
}
