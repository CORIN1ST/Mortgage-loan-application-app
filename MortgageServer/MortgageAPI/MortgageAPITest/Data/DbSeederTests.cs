using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MortgageAPI.Data;
using MortgageAPI.Models.Domain;
using MortgageAPI.Repos;
using MortgageAPI.Repos.Interfaces;

namespace MortgageAPITest.Data
{
    public class DbSeederTests
    {
        private AppDbContext _context = null!;
        private ServiceProvider _services = null!;
        private readonly ILogger _logger = NullLogger.Instance;

        [SetUp]
        public void Setup()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new AppDbContext(options);

            _services = new ServiceCollection()
                .AddSingleton(_context)
                .AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>()
                .AddSingleton<IUserRepository, UserRepository>()
                .BuildServiceProvider();
        }

        [TearDown]
        public void TearDown()
        {
            _services.Dispose();
            _context.Dispose();
        }

        private static IConfiguration BuildConfiguration(Dictionary<string, string?> settings)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(settings)
                .Build();
        }

        private static Dictionary<string, string?> TwoSeedUsers() => new()
        {
            ["SeedUsers:Enabled"] = "true",
            ["SeedUsers:Users:0:Username"] = "admin",
            ["SeedUsers:Users:0:Password"] = "Admin@123",
            ["SeedUsers:Users:0:Role"] = "Admin",
            ["SeedUsers:Users:1:Username"] = "user",
            ["SeedUsers:Users:1:Password"] = "User@123",
            ["SeedUsers:Users:1:Role"] = "User"
        };

        [Test]
        public async Task SeedUsersAsync_CreatesConfiguredUsersWithHashedPasswords()
        {
            await DbSeeder.SeedUsersAsync(BuildConfiguration(TwoSeedUsers()), _services, _logger);

            var admin = await _context.Users.FirstOrDefaultAsync(u => u.Username == "admin");
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == "user");

            Assert.AreEqual(2, await _context.Users.CountAsync());
            Assert.NotNull(admin);
            Assert.AreEqual("Admin", admin!.Role);
            Assert.AreNotEqual("Admin@123", admin.PasswordHash);
            Assert.NotNull(user);
            Assert.AreEqual("User", user!.Role);
        }

        [Test]
        public async Task SeedUsersAsync_SeededPasswordVerifiesAgainstTheHash()
        {
            await DbSeeder.SeedUsersAsync(BuildConfiguration(TwoSeedUsers()), _services, _logger);

            var repository = _services.GetRequiredService<IUserRepository>();
            var authenticated = await repository.AuthenticateUserAsync("admin", "Admin@123");

            Assert.NotNull(authenticated);
        }

        [Test]
        public async Task SeedUsersAsync_RunTwice_DoesNotDuplicateUsers()
        {
            var configuration = BuildConfiguration(TwoSeedUsers());

            await DbSeeder.SeedUsersAsync(configuration, _services, _logger);
            await DbSeeder.SeedUsersAsync(configuration, _services, _logger);

            Assert.AreEqual(2, await _context.Users.CountAsync());
        }

        [Test]
        public async Task SeedUsersAsync_Disabled_CreatesNothing()
        {
            var settings = TwoSeedUsers();
            settings["SeedUsers:Enabled"] = "false";

            await DbSeeder.SeedUsersAsync(BuildConfiguration(settings), _services, _logger);

            Assert.AreEqual(0, await _context.Users.CountAsync());
        }

        [Test]
        public async Task SeedUsersAsync_SkipsEntriesMissingUsernameOrPassword()
        {
            var settings = new Dictionary<string, string?>
            {
                ["SeedUsers:Enabled"] = "true",
                ["SeedUsers:Users:0:Username"] = "nopassword",
                ["SeedUsers:Users:1:Password"] = "NoUsername@123"
            };

            await DbSeeder.SeedUsersAsync(BuildConfiguration(settings), _services, _logger);

            Assert.AreEqual(0, await _context.Users.CountAsync());
        }

        [Test]
        public async Task SeedInterestRatesAsync_CreatesConfiguredRates()
        {
            var settings = new Dictionary<string, string?>
            {
                ["SeedInterestRates:Enabled"] = "true",
                ["SeedInterestRates:Rates:0:Rate"] = "5.75",
                ["SeedInterestRates:Rates:0:ValidFrom"] = "2026-01-01",
                ["SeedInterestRates:Rates:1:Rate"] = "6.50",
                ["SeedInterestRates:Rates:1:ValidFrom"] = "2026-07-01"
            };

            await DbSeeder.SeedInterestRatesAsync(BuildConfiguration(settings), _services, _logger);

            var rates = await _context.InterestRates.OrderBy(r => r.Rate).ToListAsync();

            Assert.AreEqual(2, rates.Count);
            Assert.AreEqual(5.75m, rates[0].Rate);
            Assert.AreEqual(new DateTime(2026, 1, 1), rates[0].ValidFrom);
            Assert.AreEqual(6.50m, rates[1].Rate);
        }

        [Test]
        public async Task SeedInterestRatesAsync_RunTwice_DoesNotDuplicateRates()
        {
            var configuration = BuildConfiguration(new Dictionary<string, string?>
            {
                ["SeedInterestRates:Enabled"] = "true",
                ["SeedInterestRates:Rates:0:Rate"] = "6.25",
                ["SeedInterestRates:Rates:0:ValidFrom"] = "2026-05-01"
            });

            await DbSeeder.SeedInterestRatesAsync(configuration, _services, _logger);
            await DbSeeder.SeedInterestRatesAsync(configuration, _services, _logger);

            Assert.AreEqual(1, await _context.InterestRates.CountAsync());
        }

        [Test]
        public async Task SeedInterestRatesAsync_IgnoresRepeatsWithinTheConfiguredList()
        {
            var settings = new Dictionary<string, string?>
            {
                ["SeedInterestRates:Enabled"] = "true",
                ["SeedInterestRates:Rates:0:Rate"] = "6.25",
                ["SeedInterestRates:Rates:0:ValidFrom"] = "2026-05-01",
                ["SeedInterestRates:Rates:1:Rate"] = "6.25",
                ["SeedInterestRates:Rates:1:ValidFrom"] = "2026-05-01"
            };

            await DbSeeder.SeedInterestRatesAsync(BuildConfiguration(settings), _services, _logger);

            Assert.AreEqual(1, await _context.InterestRates.CountAsync());
        }

        [Test]
        public async Task SeedInterestRatesAsync_SkipsRatesThatAreNotPositive()
        {
            var settings = new Dictionary<string, string?>
            {
                ["SeedInterestRates:Enabled"] = "true",
                ["SeedInterestRates:Rates:0:Rate"] = "0",
                ["SeedInterestRates:Rates:1:Rate"] = "-1.5"
            };

            await DbSeeder.SeedInterestRatesAsync(BuildConfiguration(settings), _services, _logger);

            Assert.AreEqual(0, await _context.InterestRates.CountAsync());
        }

        [Test]
        public async Task SeedInterestRatesAsync_MissingValidFrom_DefaultsToToday()
        {
            var settings = new Dictionary<string, string?>
            {
                ["SeedInterestRates:Enabled"] = "true",
                ["SeedInterestRates:Rates:0:Rate"] = "7.00"
            };

            await DbSeeder.SeedInterestRatesAsync(BuildConfiguration(settings), _services, _logger);

            var rate = await _context.InterestRates.SingleAsync();

            // Ranged rather than equal to today so the test cannot fail when it
            // straddles UTC midnight.
            Assert.AreEqual(rate.ValidFrom.Date, rate.ValidFrom);
            Assert.That(rate.ValidFrom, Is.InRange(DateTime.UtcNow.Date.AddDays(-1), DateTime.UtcNow.Date));
        }

        [Test]
        public async Task SeedInterestRatesAsync_Disabled_CreatesNothing()
        {
            var settings = new Dictionary<string, string?>
            {
                ["SeedInterestRates:Enabled"] = "false",
                ["SeedInterestRates:Rates:0:Rate"] = "6.25"
            };

            await DbSeeder.SeedInterestRatesAsync(BuildConfiguration(settings), _services, _logger);

            Assert.AreEqual(0, await _context.InterestRates.CountAsync());
        }
    }
}
