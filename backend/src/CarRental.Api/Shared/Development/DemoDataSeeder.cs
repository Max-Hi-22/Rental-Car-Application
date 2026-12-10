using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CarRental.Api.Modules.Account.Application;
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Modules.Promotion.Domain;
using CarRental.Api.Modules.Vehicle.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using CarRental.Api.Shared.Security;
using CarRental.Api.Shared.Time;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Shared.Development;

// Local test fixtures, never a public endpoint or a production data migration.
public sealed class DemoDataSeeder(AppDbContext db, UserManager<ApplicationUser> users,
    AccountStateWriter writer, IDataProtectionProvider protection, IUnitOfWork uow,
    ISharedLock locks, IClock clock, IWebHostEnvironment env, IServiceProvider services)
{
    public const string DatabaseName = "CarRental_Demo";
    private static readonly Guid Marker = Guid.Parse("d0000000-0000-4000-8000-000000000001");
    private static readonly Guid CatalogueMarker = Guid.Parse("d0000000-0000-4000-8000-000000000002");
    private const int BaseCarCount = 10;
    private const string BaseDescription = "Xe dữ liệu mẫu để kiểm thử. Ảnh minh họa, không phải xe cho thuê thật.";
    private readonly IDataProtector protector = protection.CreateProtector("CarRental.Account.Identity.v1");
    private static Guid Key(int n) => Guid.Parse($"d0000000-0000-4000-8000-{n:000000000000}");
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly (string Brand, string Model, int Year, VehicleType Type, TransmissionType Gear, FuelType Fuel, int Seats, long Hour, long Day, string District)[] Cars =
    [
        ("Toyota", "Vios", 2023, VehicleType.Sedan, TransmissionType.Automatic, FuelType.Gasoline, 5, 110000, 650000, "Quận 7"),
        ("Honda", "City", 2024, VehicleType.Sedan, TransmissionType.Automatic, FuelType.Gasoline, 5, 120000, 720000, "Quận 7"),
        ("Hyundai", "Accent", 2023, VehicleType.Sedan, TransmissionType.Manual, FuelType.Gasoline, 5, 100000, 580000, "Quận 4"),
        ("Kia", "Morning", 2022, VehicleType.Hatchback, TransmissionType.Automatic, FuelType.Gasoline, 5, 90000, 500000, "Quận 8"),
        ("Mazda", "CX-5", 2024, VehicleType.Suv, TransmissionType.Automatic, FuelType.Gasoline, 5, 170000, 1100000, "Bình Thạnh"),
        ("Mitsubishi", "Xpander", 2024, VehicleType.Mpv, TransmissionType.Automatic, FuelType.Gasoline, 7, 140000, 850000, "Thủ Đức"),
        ("Toyota", "Innova", 2023, VehicleType.Mpv, TransmissionType.Manual, FuelType.Gasoline, 7, 150000, 900000, "Tân Bình"),
        ("Ford", "Ranger", 2024, VehicleType.Pickup, TransmissionType.Automatic, FuelType.Diesel, 5, 190000, 1200000, "Bình Tân"),
        ("VinFast", "VF 5", 2024, VehicleType.Suv, TransmissionType.Automatic, FuelType.Electric, 5, 115000, 690000, "Phú Nhuận"),
        ("Hyundai", "Grand i10", 2023, VehicleType.Hatchback, TransmissionType.Manual, FuelType.Gasoline, 5, 85000, 480000, "Quận 12"),
        ("Mercedes-Benz", "G-Class", 2023, VehicleType.Suv, TransmissionType.Automatic, FuelType.Gasoline, 5, 650000, 4500000, "Cầu Giấy"),
        ("VinFast", "VF 8", 2024, VehicleType.Suv, TransmissionType.Automatic, FuelType.Electric, 5, 180000, 1200000, "Hải Châu"),
        ("Kia", "Carnival", 2024, VehicleType.Mpv, TransmissionType.Automatic, FuelType.Diesel, 7, 240000, 1600000, "Nam Từ Liêm"),
        ("Hyundai", "Santa Fe", 2024, VehicleType.Suv, TransmissionType.Automatic, FuelType.Gasoline, 7, 180000, 1200000, "Biên Hòa"),
        ("Toyota", "Fortuner", 2023, VehicleType.Suv, TransmissionType.Automatic, FuelType.Diesel, 7, 170000, 1100000, "Nha Trang"),
        ("Toyota", "Corolla Cross", 2024, VehicleType.Suv, TransmissionType.Automatic, FuelType.Hybrid, 5, 135000, 850000, "Đà Lạt"),
        ("Ford", "Everest", 2023, VehicleType.Suv, TransmissionType.Automatic, FuelType.Diesel, 7, 210000, 1350000, "Ninh Kiều"),
        ("Suzuki", "XL7", 2023, VehicleType.Mpv, TransmissionType.Automatic, FuelType.Gasoline, 7, 115000, 700000, "Tây Ninh"),
        ("Toyota", "Camry", 2024, VehicleType.Sedan, TransmissionType.Automatic, FuelType.Hybrid, 5, 170000, 1100000, "Lê Chân"),
        ("Honda", "CR-V", 2024, VehicleType.Suv, TransmissionType.Automatic, FuelType.Gasoline, 7, 160000, 1050000, "Hạ Long")
    ];

    private static readonly (string Code, string City)[] CatalogueLocations =
    [
        ("01", "Hà Nội"), ("48", "Đà Nẵng"), ("01", "Hà Nội"), ("75", "Đồng Nai"),
        ("56", "Khánh Hòa"), ("68", "Lâm Đồng"), ("92", "Cần Thơ"), ("72", "Tây Ninh"),
        ("31", "Hải Phòng"), ("22", "Quảng Ninh")
    ];

    public async Task SeedAsync(string password, CancellationToken ct)
    {
        if (!env.IsDevelopment() || !string.Equals(db.Database.GetDbConnection().Database, DatabaseName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Demo seed is restricted to Development and CarRental_Demo.");
        if (string.IsNullOrWhiteSpace(password)) throw new InvalidOperationException("Configure Demo:Password.");
        var assets = JsonSerializer.Deserialize<Dictionary<string,string>>(await File.ReadAllTextAsync(
            Path.Combine(env.ContentRootPath, "Shared", "Development", "DemoAssets.json"), ct))!;
        var upgradeCatalogue = string.Equals(Environment.GetEnvironmentVariable("Demo__CatalogueV2"), "true", StringComparison.OrdinalIgnoreCase);
        var photoCredits = await LoadCataloguePhotos(assets, upgradeCatalogue, ct);
        var now = clock.UtcNow;
        var created = await uow.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync("demo-seed:v1", token);
            if (await db.AuditLogs.AnyAsync(x => x.Id == Marker, token)) return false;
            // Refuse to insert into a nonempty database; never take over real accounts or data.
            if (await db.Users.AnyAsync(token) || await db.Set<VehicleListing>().AnyAsync(token) || await db.Set<RentalBooking>().AnyAsync(token))
                throw new InvalidOperationException("Demo seed requires a fresh database (or its own existing seed marker).");
            var admin = await Account(10, "admin", "Demo Admin", password, true, false, false, false, null, now, assets, token);
            var owner1 = await Account(11, "owner01", "Chủ xe Demo 01", password, true, true, true, false, admin.Id, now, assets, token);
            var owner2 = await Account(12, "owner02", "Chủ xe Demo 02", password, true, true, true, false, admin.Id, now, assets, token);
            var renter1 = await Account(13, "renter01", "Khách thuê Demo 01", password, true, true, false, false, admin.Id, now, assets, token);
            var renter2 = await Account(14, "renter02", "Khách thuê Demo 02", password, true, true, false, false, admin.Id, now, assets, token);
            var applicant = await Account(15, "applicant", "Khách xin làm chủ xe", password, true, true, false, false, admin.Id, now, assets, token);
            await Account(16, "guest", "Guest chưa xác minh email", password, false, false, false, false, admin.Id, now, assets, token);
            var pending = await Account(17, "pending", "Guest chờ duyệt giấy tờ", password, true, false, false, false, admin.Id, now, assets, token);
            await Account(18, "locked", "Tài khoản bị khóa", password, true, false, false, true, admin.Id, now, assets, token);
            db.Add(new OwnerApplication { AccountId = applicant.Id, Reason = "DEMO: yêu cầu trở thành chủ xe", CreatedAt = now });
            await Documents(pending, admin.Id, false, now, assets, token);
            await writer.RecordAsync(pending, admin.Id, "DEMO_DOCUMENTS_PENDING", token, false);
            var listings = new List<VehicleListing>();
            for (var i = 0; i < BaseCarCount; i++)
                listings.Add(await Vehicle(i, i < 5 ? owner1.Id : owner2.Id, admin.Id, now, assets, token));
            Promo("DEMO50", admin.Id, null, 50000, now.AddDays(-1), now.AddYears(1), now);
            Promo("OWNER100", owner1.Id, owner1.Id, 100000, now.AddDays(-1), now.AddYears(1), now);
            Promo("OWNER80", owner2.Id, owner2.Id, 80000, now.AddDays(-1), now.AddYears(1), now);
            Promo("EXPIRED50", admin.Id, null, 50000, now.AddDays(-10), now.AddDays(-1), now);
            // A blocked period on vehicle 10, deliberately separate from the sample bookings.
            db.Add(new VehicleUnavailablePeriod { VehicleId = listings[9].Id, StartAt = Minute(now).AddDays(5), EndAt = Minute(now).AddDays(6), Reason = "DEMO: bảo dưỡng" });
            await db.SaveChangesAsync(token);
            // Historical simulated fixtures; no calls to VNPAY, no real payment claims.
            History(listings[0], renter1.Id, now, 12, true, 5);
            History(listings[5], renter2.Id, now, 8, true, 4);
            History(listings[1], renter1.Id, now, 4, false, null);
            db.AuditLogs.Add(new AuditLog { Id = Marker, Module = "DEMO", Action = "DEMO_SEED_V1", EntityType = "DATASET", OccurredAt = now, RecordedAt = now });
            await db.SaveChangesAsync(token);
            return true;
        }, ct);
        db.ChangeTracker.Clear();
        if (upgradeCatalogue)
        {
            await UpgradeCatalogue(assets, photoCredits, now, ct);
            db.ChangeTracker.Clear();
            await RepairCatalogue(assets, photoCredits, ct);
            db.ChangeTracker.Clear();
        }
        await RestoreDemoFiles(assets, ct);
        // Use actual booking commands for live cases. Existing scenarios are not reset on repeated runs.
        await LiveBooking(1, Key(13), Key(103), null, null, ct);
        await LiveBooking(2, Key(14), Key(106), "DEMO50", true, ct);
        await LiveBooking(3, Key(13), Key(107), null, false, ct);
        Console.WriteLine(created ? "Demo dataset created." : "Demo dataset already exists; no base rows overwritten.");
        var catalogueExists = await db.AuditLogs.AnyAsync(x => x.Id == CatalogueMarker, ct);
        Console.WriteLine(catalogueExists ? "Catalogue V2 seeded (20 fixture IDs)." : "Base catalogue seeded (10 fixture IDs).");
        Console.WriteLine("Demo accounts use @carrental.test; 4 promotions; historical and live booking scenarios.");
    }

    // Local photo cache is separate from tracked assets and never replaces document fixtures.
    private static async Task<Dictionary<string,string>> LoadCataloguePhotos(Dictionary<string,string> assets, bool required, CancellationToken ct)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".car-rental", "demo-catalogue-v2");
        var creditsPath = Path.Combine(root, "credits.json");
        if (!File.Exists(creditsPath))
        {
            if (required) throw new InvalidOperationException("Catalogue photos missing. Run setup-demo-catalogue.ps1 first.");
            return new();
        }
        var credits = JsonSerializer.Deserialize<Dictionary<string,string>>(await File.ReadAllTextAsync(creditsPath, ct))
            ?? throw new InvalidOperationException("Invalid catalogue photo credits.");
        for (var i = 1; i <= Cars.Length; i++)
        {
            if (!credits.TryGetValue(i.ToString(), out var credit) || string.IsNullOrWhiteSpace(credit) || credit.Length > 1700)
                throw new InvalidOperationException($"Invalid catalogue photo credits for car {i}.");
            for (var j = 1; j <= 3; j++)
            {
                var name = $"catalogue-car-{i}-{j}";
                var path = Path.Combine(root, name + ".png");
                if (!File.Exists(path)) throw new InvalidOperationException($"Missing catalogue photo: {name}.");
                var bytes = await File.ReadAllBytesAsync(path, ct);
                if (bytes.Length < 8 || bytes.Length > 5 * 1024 * 1024 ||
                    !bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
                    throw new InvalidOperationException($"Invalid catalogue PNG: {name}.");
                assets.Add(name, Convert.ToBase64String(bytes));
            }
        }
        return credits;
    }

    private async Task UpgradeCatalogue(Dictionary<string,string> assets, Dictionary<string,string> credits, DateTimeOffset now, CancellationToken ct)
    {
        var changed = await uow.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync("demo-seed:v1", token);
            if (await db.AuditLogs.AnyAsync(x => x.Id == CatalogueMarker, token)) return false;
            if (!await db.AuditLogs.AnyAsync(x => x.Id == Marker, token))
                throw new InvalidOperationException("The original demo dataset is required.");
            var demoIds = new[] { Key(10), Key(11), Key(12) };
            if (await db.Users.CountAsync(x => demoIds.Contains(x.Id) && x.IsDemo, token) != demoIds.Length)
                throw new InvalidOperationException("Expected demo accounts are missing.");
            for (var i = BaseCarCount; i < Cars.Length; i++)
            {
                if (await db.Set<VehicleListing>().AnyAsync(x => x.Id == Key(100+i), token))
                    throw new InvalidOperationException("Catalogue vehicle ID already exists; inspect before retrying.");
                await Vehicle(i, i % 2 == 0 ? Key(11) : Key(12), Key(10), now, assets, token, credits[(i+1).ToString()]);
            }
            for (var i = 0; i < BaseCarCount; i++)
            {
                var vehicle = await db.Set<VehicleListing>().SingleOrDefaultAsync(x => x.Id == Key(100+i), token);
                var expectedOwner = i < 5 ? Key(11) : Key(12);
                if (vehicle is null || vehicle.DeletedAt != null || vehicle.OwnerId != expectedOwner ||
                    vehicle.VehicleIdentityId != Key(200+i) || vehicle.Brand != Cars[i].Brand ||
                    vehicle.Model != Cars[i].Model || vehicle.Description != BaseDescription)
                {
                    Console.WriteLine($"Skipping modified or missing base vehicle {i+1}.");
                    continue;
                }
                var images = await db.Set<VehicleImage>().Where(x => x.VehicleId == vehicle.Id && x.DeletedAt == null)
                    .OrderBy(x => x.SortOrder).ToListAsync(token);
                if (images.Count != 3 || images.Where((image,j) => image.SortOrder != j || image.IsPrimary != (j == 0)).Any())
                {
                    Console.WriteLine($"Skipping modified image set for base vehicle {i+1}.");
                    continue;
                }
                var originalIds = images.Select(x => x.FileId).ToArray();
                var originals = await db.Files.AsNoTracking().Where(x => originalIds.Contains(x.Id)).ToListAsync(token);
                var untouched = true;
                for (var j = 0; j < 3; j++)
                {
                    var original = originals.SingleOrDefault(x => x.Id == images[j].FileId);
                    var assetName = $"car-{i+1}-{j+1}";
                    if (original is null || original.OwnerAccountId != expectedOwner || original.Category != "VEHICLE_IMAGE" ||
                        original.DeletedAt != null || original.OriginalName != $"demo-fixture-{assetName}.png" ||
                        !SHA256.HashData(Convert.FromBase64String(assets[assetName])).SequenceEqual(original.Sha256))
                    {
                        untouched = false;
                        break;
                    }
                }
                if (!untouched)
                {
                    Console.WriteLine($"Skipping non-fixture photos for base vehicle {i+1}.");
                    continue;
                }
                for (var j = 0; j < 3; j++)
                {
                    var name = $"catalogue-car-{i+1}-{j+1}";
                    images[j].FileId = await Store(expectedOwner, "VEHICLE_IMAGE", true, name, assets[name], token);
                }
                vehicle.Description = CatalogueDescription(credits[(i+1).ToString()]);
            }
            db.AuditLogs.Add(new AuditLog { Id = CatalogueMarker, Module = "DEMO", Action = "DEMO_CATALOGUE_V2",
                EntityType = "DATASET", OccurredAt = now, RecordedAt = now });
            await db.SaveChangesAsync(token);
            return true;
        }, ct);
        Console.WriteLine(changed ? "Catalogue V2 upgrade completed." : "Catalogue V2 already exists; no rows overwritten.");
    }

    // Repair only known fixture photos and generated descriptions, including previously upgraded databases.
    private async Task RepairCatalogue(Dictionary<string,string> assets, Dictionary<string,string> credits, CancellationToken ct)
    {
        var repaired = await uow.ExecuteAsync(async token =>
        {
            await locks.AcquireAsync("demo-seed:v1", token);
            var count = 0;
            for (var i = 0; i < Cars.Length; i++)
            {
                var vehicle = await db.Set<VehicleListing>().SingleOrDefaultAsync(x => x.Id == Key(100+i), token);
                var expectedOwner = i < BaseCarCount ? (i < 5 ? Key(11) : Key(12)) : (i % 2 == 0 ? Key(11) : Key(12));
                if (vehicle is null || vehicle.DeletedAt != null || vehicle.OwnerId != expectedOwner ||
                    vehicle.VehicleIdentityId != Key(200+i) || vehicle.Brand != Cars[i].Brand || vehicle.Model != Cars[i].Model)
                    continue;
                var images = await db.Set<VehicleImage>().Where(x => x.VehicleId == vehicle.Id && x.DeletedAt == null).ToListAsync(token);
                var ids = images.Select(x => x.FileId).ToArray();
                var files = await db.Files.AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync(token);
                foreach (var image in images)
                {
                    var original = files.SingleOrDefault(x => x.Id == image.FileId);
                    if (original is null || original.OwnerAccountId != expectedOwner || original.Category != "VEHICLE_IMAGE" || original.DeletedAt != null)
                        continue;
                    for (var j = 1; j <= 3; j++)
                    {
                        var oldName = $"car-{i+1}-{j}";
                        if (original.OriginalName != $"demo-fixture-{oldName}.png" || !assets.TryGetValue(oldName, out var oldAsset) ||
                            !SHA256.HashData(Convert.FromBase64String(oldAsset)).SequenceEqual(original.Sha256)) continue;
                        var newName = $"catalogue-car-{i+1}-{j}";
                        image.FileId = await Store(expectedOwner, "VEHICLE_IMAGE", true, newName, assets[newName], token);
                        count++;
                        break;
                    }
                }
                if (vehicle.Description == BaseDescription || vehicle.Description == CatalogueDescription(credits[(i+1).ToString()]))
                    vehicle.Description = $"{vehicle.Brand} {vehicle.Model} {vehicle.ManufactureYear}, {vehicle.SeatingCapacity} chỗ. Ảnh tham khảo dòng xe.";
            }
            await db.SaveChangesAsync(token);
            return count;
        }, ct);
        Console.WriteLine($"Catalogue photo repair: {repaired} fixture image links updated.");
    }

    private static string CatalogueDescription(string credit) =>
        "Ảnh tham khảo dòng xe, không phải xe cho thuê thật. Ảnh đã được thu nhỏ và chuyển định dạng PNG. Nguồn ảnh: " + credit;

    private async Task<ApplicationUser> Account(int n, string login, string name, string password,
        bool emailConfirmed, bool verified, bool owner, bool locked, Guid? admin, DateTimeOffset now,
        Dictionary<string,string> assets, CancellationToken ct)
    {
        var email = $"{login}@carrental.test";
        var u = new ApplicationUser { Id = Key(n), Email = email, UserName = email, DisplayName = name,
            EmailConfirmed = emailConfirmed, IsDemo = true, LockoutEnabled = true,
            AccountStatus = locked ? AccountStatus.Locked : AccountStatus.Active, CreatedAt = now.AddDays(-45), UpdatedAt = now,
            DateOfBirth = verified ? new DateOnly(1995, 6, 15) : null,
            LegalNameEncrypted = verified ? Encrypt(name) : null };
        Check(await users.CreateAsync(u, password));
        if (admin == null) Check(await users.AddToRoleAsync(u, RoleNames.Admin));
        else if (verified)
        {
            await Documents(u, admin.Value, true, now, assets, ct);
            Check(await users.AddToRoleAsync(u, RoleNames.Renter));
            if (owner)
            {
                Check(await users.AddToRoleAsync(u, RoleNames.VehicleOwner));
                db.Add(new OwnerApplication { AccountId = u.Id, ApplicationStatus = OwnerApplicationStatus.Approved,
                    Reason = "DEMO", ReviewReason = "DEMO", ReviewedById = admin, ReviewedAt = now.AddDays(-30), CreatedAt = now.AddDays(-31) });
            }
        }
        else Check(await users.AddToRoleAsync(u, RoleNames.Guest));
        await writer.RecordAsync(u, admin, "DEMO_ACCOUNT_CREATED", ct, false);
        return u;
    }

    private static void Check(IdentityResult r)
    {
        if (!r.Succeeded) throw new InvalidOperationException("Demo account failed: " + string.Join(", ", r.Errors.Select(x => x.Code)));
    }
    private byte[] Encrypt(string text) => protector.Protect(Encoding.UTF8.GetBytes(text));
    private static DateTimeOffset Minute(DateTimeOffset value) => new(value.UtcTicks - value.UtcTicks % TimeSpan.TicksPerMinute, TimeSpan.Zero);
    private async Task Documents(ApplicationUser u, Guid admin, bool approved, DateTimeOffset now, Dictionary<string,string> assets, CancellationToken ct)
    {
        foreach (var type in new[] { IdentityDocumentType.NationalId, IdentityDocumentType.DriverLicense })
        {
            var file = await Store(u.Id, "IDENTITY_DOCUMENT", false, "document", assets["document"], ct);
            db.Add(new IdentityDocument { AccountId = u.Id, DocumentType = type, DocumentVersion = 1, FileId = file,
                DocumentStatus = approved ? DocumentStatus.Approved : DocumentStatus.Pending,
                DocumentNumberEncrypted = approved ? Encrypt($"DEMO-{u.Id:N}-{type}") : null,
                LegalNameEncrypted = approved ? Encrypt(u.DisplayName) : null, BirthDate = approved ? u.DateOfBirth : null,
                LicenseCategory = approved && type == IdentityDocumentType.DriverLicense ? "B" : null,
                ExpiresOn = approved ? AccountPolicy.LocalDate(now).AddYears(3) : null,
                ReviewedById = approved ? admin : null, ReviewedAt = approved ? now.AddDays(-35) : null, UploadedAt = now.AddDays(-40) });
        }
    }
    private async Task<Guid> Store(Guid owner, string category, bool publiclyVisible, string assetName, string base64, CancellationToken ct)
    {
        var bytes = Convert.FromBase64String(base64);
        var key = Guid.NewGuid().ToString("N");
        var root = FileRoot(category);
        Directory.CreateDirectory(root);
        await using (var stream = new FileStream(Path.Combine(root, key), FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await stream.WriteAsync(bytes, ct);
        var file = new StoredFile { OwnerAccountId = owner, StorageKey = key, AccessLevel = publiclyVisible ? "PUBLIC" : "PRIVATE",
            Category = category, ContentType = "image/png", SizeBytes = bytes.LongLength, Sha256 = SHA256.HashData(bytes),
            OriginalName = $"demo-fixture-{assetName}.png", CreatedAt = clock.UtcNow };
        db.Files.Add(file);
        return file.Id;
    }
    private string FileRoot(string category) => category == "IDENTITY_DOCUMENT"
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".car-rental", "identity-files")
        : Path.GetFullPath(Path.Combine(env.ContentRootPath, "..", "..", "data", "vehicle-files"));

    // A worktree has its own vehicle-files directory. Restore only exact, hashed seed assets;
    // do not overwrite any user upload or repair an unrelated record.
    private async Task RestoreDemoFiles(Dictionary<string,string> assets, CancellationToken ct)
    {
        const string prefix = "demo-fixture-";
        var files = await db.Files.AsNoTracking().Where(f => f.DeletedAt == null && f.OriginalName.StartsWith(prefix) &&
            f.OwnerAccountId.HasValue && db.Users.Any(u => u.Id == f.OwnerAccountId.Value && u.IsDemo)).ToListAsync(ct);
        foreach (var f in files)
        {
            if (!f.OriginalName.EndsWith(".png", StringComparison.Ordinal) || !Guid.TryParseExact(f.StorageKey, "N", out _)) continue;
            var name = f.OriginalName[prefix.Length..^4];
            if (!assets.TryGetValue(name, out var base64)) continue;
            var bytes = Convert.FromBase64String(base64);
            if (!SHA256.HashData(bytes).SequenceEqual(f.Sha256)) continue;
            var root = FileRoot(f.Category);
            Directory.CreateDirectory(root);
            var path = Path.Combine(root, f.StorageKey);
            if (File.Exists(path)) continue;
            await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await stream.WriteAsync(bytes, ct);
        }
    }
    private async Task<VehicleListing> Vehicle(int i, Guid owner, Guid admin, DateTimeOffset now, Dictionary<string,string> assets, CancellationToken ct, string? photoCredit = null)
    {
        var c = Cars[i];
        var location = i < BaseCarCount ? (Code: "79", City: "TP.HCM") : CatalogueLocations[i-BaseCarCount];
        var identity = new VehicleIdentity { Id = Key(200+i), PhysicalIdentityReference = $"DEMO-VEHICLE-{i+1:00}", CreatedAt = now.AddDays(-30) };
        var v = new VehicleListing { Id = Key(100+i), VehicleIdentityId = identity.Id, OwnerId = owner,
            LicensePlate = $"DEMO-{i+1:0000}", NormalizedLicensePlate = $"DEMO{i+1:0000}", Brand = c.Brand, Model = c.Model,
            ManufactureYear = c.Year, VehicleType = c.Type, TransmissionType = c.Gear, FuelType = c.Fuel, SeatingCapacity = c.Seats,
            HourlyRate = c.Hour, DailyRate = c.Day, ProvinceCode = location.Code, DistrictName = c.District,
            PickupAddress = $"Điểm nhận xe DEMO {i+1:00}, {c.District}, {location.City}", Description = photoCredit is null ? BaseDescription : CatalogueDescription(photoCredit),
            ApprovalStatus = ApprovalStatus.Approved, ListingStatus = ListingStatus.Active, InspectionRequired = true, PublishOnApproval = true,
            ApprovalReason = "DEMO", CreatedAt = now.AddDays(-30) };
        db.AddRange(identity, v);
        for (var j=0; j<3; j++)
        {
            var name = photoCredit is null ? $"car-{i+1}-{j+1}" : $"catalogue-car-{i+1}-{j+1}";
            db.Add(new VehicleImage { VehicleId = v.Id, FileId = await Store(owner, "VEHICLE_IMAGE", true, name, assets[name], ct), IsPrimary = j==0, SortOrder = j });
        }
        foreach (var type in new[] { VehicleDocumentType.Registration, VehicleDocumentType.Inspection, VehicleDocumentType.CompulsoryInsurance })
            db.Add(new VehicleDocument { VehicleId = v.Id, FileId = await Store(owner, "VEHICLE_DOCUMENT", false, "document", assets["document"], ct),
                DocumentType = type, DocumentVersion = 1, DocumentStatus = DocumentStatus.Approved, ExpiresOn = AccountPolicy.LocalDate(now).AddYears(2),
                ReviewedById = admin, ReviewedAt = now.AddDays(-29), UploadedAt = now.AddDays(-30) });
        db.Add(new VehicleListingHistory { VehicleId = v.Id, ApprovalStatus = v.ApprovalStatus, ListingStatus = v.ListingStatus,
            IsDocumentEligible = true, ReasonCode = "DEMO_APPROVED", ActorId = admin, EffectiveAt = now.AddDays(-29), RecordedAt = now.AddDays(-29) });
        db.Add(new VehicleOwnershipHistory { VehicleIdentityId = identity.Id, VehicleId = v.Id, OwnerId = owner, StartAt = now.AddDays(-30), RecordedAt = now.AddDays(-30) });
        return v;
    }
    private void Promo(string code, Guid creator, Guid? owner, long amount, DateTimeOffset start, DateTimeOffset end, DateTimeOffset now)
    {
        db.Add(new PromotionDefinition { CreatorId = creator, OwnerId = owner, Code = code, NormalizedCode = code,
            Name = $"Khuyến mãi DEMO {code}", Description = "Dữ liệu mẫu", DiscountAmount = amount,
            FundingSource = owner == null ? FundingSource.Admin : FundingSource.Owner,
            Scope = owner == null ? PromotionScope.AllPlatform : PromotionScope.AllOwnerVehicles,
            Status = PromotionStatus.Active, StartsAt = start, EndsAt = end, MaxRedemptions = 100, PerAccountLimit = 5,
            MaximumFundingExposure = amount * 100, CreatedAt = start, UpdatedAt = now });
    }
    private void History(VehicleListing v, Guid renter, DateTimeOffset now, int daysAgo, bool fullyPaid, int? rating)
    {
        var start = Minute(now).AddDays(-daysAgo); var end = start.AddDays(1); var created = start.AddHours(-10);
        var money = RentalPricingPolicy.CalculateQuoteMoney(v.DailyRate, 0, FundingSource.None);
        var q = new RentalQuote { Id = Guid.NewGuid(), RenterId = renter, OwnerId = v.OwnerId, VehicleId = v.Id,
            ScheduledStartAt = start, ScheduledEndAt = end, PricingMode = PricingMode.Daily, DurationMinutes = 1440, BillableUnits = 1,
            UnitRate = v.DailyRate, PriceVersion = v.PriceVersion, BaseRentalFee = money.BaseRentalFee, TotalRentalFee = money.TotalRentalFee,
            AdvancePaymentAmount = money.AdvancePaymentAmount, RemainingRentalFee = money.RemainingRentalFee, OwnerRentalEntitlement = money.OwnerRentalEntitlement,
            FundingSource = FundingSource.None, CreatedAt = created, ExpiresAt = created.AddMinutes(10) };
        db.Add(q);
        var b = new RentalBooking { Id = Guid.NewGuid(), RenterId = renter, OwnerId = v.OwnerId, VehicleId = v.Id, VehicleIdentityId = v.VehicleIdentityId, QuoteId = q.Id,
            ScheduledStartAt = start, ScheduledEndAt = end, PricingMode = q.PricingMode, DurationMinutes = q.DurationMinutes, BillableUnits = 1, UnitRate = q.UnitRate,
            BaseRentalFee = q.BaseRentalFee, TotalRentalFee = q.TotalRentalFee, AdvancePaymentAmount = q.AdvancePaymentAmount, RemainingRentalFee = q.RemainingRentalFee,
            OwnerRentalEntitlement = q.OwnerRentalEntitlement, FundingSource = FundingSource.None, Currency = q.Currency, BillingPolicyVersion = q.BillingPolicyVersion,
            CancellationPolicyVersion = q.CancellationPolicyVersion, CollateralPolicyVersion = q.CollateralPolicyVersion, CollateralType = CollateralType.Cash15M,
            CollateralAcknowledged = true, VehicleSnapshotJson = JsonSerializer.Serialize(new { VehicleId = v.Id, v.VehicleIdentityId, v.Brand, v.Model, v.LicensePlate, v.VehicleType, v.ProvinceCode, v.DistrictName }, Json),
            PickupAddressSnapshot = v.PickupAddress, CreatedAt = created, ResponseDeadlineAt = BookingRules.ResponseDeadline(created,start),
            AcceptedAt = created.AddMinutes(3), HoldExpiresAt = created.AddMinutes(63), ConfirmedAt = created.AddMinutes(8), StartedAt = start, CompletedAt = end,
            BookingStatus = BookingStatus.Completed, StateVersion = 5, TransitionSource = TransitionSource.SystemSchedule };
        db.Add(b);
        var states = new[] { BookingStatus.Pending, BookingStatus.Accepted, BookingStatus.Confirmed, BookingStatus.InProgress, BookingStatus.Completed };
        var sources = new[] { TransitionSource.Renter, TransitionSource.Owner, TransitionSource.SystemPayment, TransitionSource.SystemSchedule, TransitionSource.SystemSchedule };
        var times = new[] { created, b.AcceptedAt!.Value, b.ConfirmedAt!.Value, start, end };
        for (var i=0; i<5; i++) db.Add(new BookingStatusHistory { Id = Guid.NewGuid(), BookingId = b.Id, PreviousStatus = i==0 ? null : states[i-1], NewStatus = states[i],
            TransitionSource = sources[i], ActorId = i==0 ? renter : i==1 ? v.OwnerId : null, ReasonCode = "DEMO_HISTORY", EffectiveAt = times[i], RecordedAt = times[i], StateVersion = i+1 });
        db.Add(new BookingReservation { Id = Guid.NewGuid(), BookingId = b.Id, VehicleId = v.Id, StartAt = start, ScheduledEndAt = end,
            BlockedUntilAt = BookingRules.BlockedUntil(end), ReservationStatus = ReservationStatus.Released, HoldExpiresAt = b.HoldExpiresAt, ReleasedAt = BookingRules.BlockedUntil(end) });
        if (!PaymentObligationFactory.TryCreate(b.Id, b.TotalRentalFee, b.AdvancePaymentAmount, b.RemainingRentalFee, out var payments)) throw new InvalidOperationException("Invalid demo payment amounts.");
        foreach (var p in payments)
        {
            db.Add(p);
            if (p.PaymentKind == PaymentKind.Remaining && !fullyPaid) continue;
            var paid = p.PaymentKind == PaymentKind.Advance ? b.ConfirmedAt!.Value : end.AddMinutes(5);
            var method = p.PaymentKind == PaymentKind.Advance ? PaymentMethod.Vnpay : PaymentMethod.CashSimulated;
            p.AppliedAmount = p.ExpectedAmount; p.PaidAt = paid; p.PaymentRecordStatus = PaymentRecordStatus.Paid;
            var session = new PaymentSession { Id = Guid.NewGuid(), PaymentId = p.Id, BookingId = b.Id, PaymentMethod = method,
                MerchantReference = $"DEMO-{Guid.NewGuid():N}", ExpectedAmount = p.ExpectedAmount, SessionStatus = PaymentSessionStatus.Succeeded,
                CreatedAt = paid.AddMinutes(-1), ExpiresAt = paid.AddMinutes(14), ClosedAt = paid, CashDueAt = method==PaymentMethod.CashSimulated ? paid : null };
            var t = new PaymentTransaction { Id = Guid.NewGuid(), PaymentId = p.Id, SessionId = session.Id, BookingId = b.Id, PaymentMethod = method,
                GatewayReference = $"DEMO-{Guid.NewGuid():N}", TransactionStatus = PaymentTransactionStatus.VerifiedSuccess, ApplicationStatus = PaymentApplicationStatus.Applied,
                Amount = p.ExpectedAmount, GatewayPaidAt = paid, CallbackReceivedAt = paid, VerifiedAt = paid, AppliedAt = paid, CreatedAt = paid,
                IsSimulated = true, ReasonCode = "DEMO_FIXTURE" };
            db.AddRange(session, t);
            db.Add(new PaymentApplication { Id = Guid.NewGuid(), TransactionId = t.Id, BookingId = b.Id, PaymentId = p.Id, Decision = PaymentApplicationDecision.Apply, ReasonCode = "DEMO_FIXTURE", DecidedAt = paid });
        }
        // Settlement is pending until balance is paid; fully paid cases have matching ledger entries.
        var settlement = new OwnerSettlement { Id = Guid.NewGuid(), BookingId = b.Id, OwnerId = v.OwnerId,
            SettlementStatus = fullyPaid ? SettlementStatus.SettledSimulated : SettlementStatus.Pending, RecognizedAt = fullyPaid ? end.AddMinutes(5) : null };
        db.Add(settlement);
        if (fullyPaid) db.Add(new OwnerSettlementEntry { Id = Guid.NewGuid(), SettlementId = settlement.Id, BookingId = b.Id, OwnerId = v.OwnerId,
            EntryKind = OwnerSettlementEntryKinds.CustomerRental, Amount = b.TotalRentalFee, SourceEventId = b.Id, RecordedAt = end.AddMinutes(5) });
        if (rating.HasValue) db.Add(new VehicleReview { BookingId = b.Id, VehicleId = v.Id, VehicleIdentityId = v.VehicleIdentityId, RenterId = renter, OwnerId = v.OwnerId,
            Rating = rating.Value, Comment = "DEMO: xe sạch, trải nghiệm thuê tốt.", ModerationStatus = ReviewModerationStatus.Visible, CreatedAt = end.AddHours(1), UpdatedAt = end.AddHours(1) });
    }
    private async Task LiveBooking(int n, Guid renter, Guid vehicle, string? promo, bool? accept, CancellationToken ct)
    {
        var key = $"demo-v1-booking-{n}";
        // Existing fixture bookings are never recreated or reset. Retain a permanent audit marker as well as the service idempotency key.
        var marker = Key(300+n);
        if (await db.AuditLogs.AnyAsync(x=>x.Id==marker, ct)) return;
        var replay = await db.IdempotencyKeys.AsNoTracking().SingleOrDefaultAsync(x=>x.AccountId==renter && x.Operation=="booking.submit" && x.Key==key, ct);
        Guid id;
        var start = Minute(clock.UtcNow).AddDays(2+n);
        if (replay?.ResourceId is Guid existing) id = existing;
        else
        {
            var booking = services.GetRequiredService<BookingRequestService>();
            var quote = await booking.QuoteAsync(renter, new QuoteRequest(vehicle,start,start.AddDays(1),promo),ct);
            id = (await booking.SubmitAsync(renter,new CreateBookingRequest(quote.QuoteId,CollateralType.Cash15M,true),key,ct)).BookingId;
        }
        db.ChangeTracker.Clear();
        var b = await db.Set<RentalBooking>().AsNoTracking().SingleAsync(x=>x.Id==id,ct);
        if (accept.HasValue && b.BookingStatus == BookingStatus.Pending)
            await services.GetRequiredService<BookingOwnerService>().RespondAsync(b.OwnerId,id,accept.Value,accept.Value?null:"DEMO: từ chối yêu cầu",key+"-response",ct);
        db.ChangeTracker.Clear();
        var now = clock.UtcNow;
        db.AuditLogs.Add(new AuditLog { Id = marker, Module = "DEMO", Action = "DEMO_LIVE_BOOKING", EntityType = "BOOKING", EntityId = id, OccurredAt = now, RecordedAt = now });
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();
    }
}
