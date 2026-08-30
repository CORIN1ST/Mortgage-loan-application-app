using Microsoft.EntityFrameworkCore;
using MortgageAPI.Models.Domain;
using MortgageAPI.Models.Options;
using MortgageAPI.Repos.Interfaces;

namespace MortgageAPI.Data
{
    public static class DbSeeder
    {
        /// <summary>
        /// Applies pending migrations (development only) and creates the accounts
        /// and interest rates configured under the SeedUsers and SeedInterestRates
        /// sections. Existing rows are left alone, so this is safe to run on every
        /// start-up.
        /// </summary>
        public static async Task SeedAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var services = scope.ServiceProvider;
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbSeeder));

            if (app.Environment.IsDevelopment())
            {
                var context = services.GetRequiredService<AppDbContext>();
                await context.Database.MigrateAsync();
            }

            await SeedUsersAsync(app.Configuration, services, logger);
            await SeedInterestRatesAsync(app.Configuration, services, logger);
        }

        private static async Task SeedUsersAsync(IConfiguration configuration, IServiceProvider services, ILogger logger)
        {
            var options = configuration
                .GetSection(SeedUsersOptions.SectionName)
                .Get<SeedUsersOptions>() ?? new SeedUsersOptions();

            if (!options.Enabled)
            {
                logger.LogInformation("User seeding is disabled.");
                return;
            }

            var userRepository = services.GetRequiredService<IUserRepository>();

            foreach (var seedUser in options.Users)
            {
                if (string.IsNullOrWhiteSpace(seedUser.Username) || string.IsNullOrWhiteSpace(seedUser.Password))
                {
                    logger.LogWarning("Skipped a seed user with a missing username or password.");
                    continue;
                }

                if (await userRepository.GetUserByUsernameAsync(seedUser.Username) != null)
                {
                    logger.LogInformation("Seed user {Username} already exists.", seedUser.Username);
                    continue;
                }

                // AddUserAsync hashes PasswordHash before saving.
                await userRepository.AddUserAsync(new User
                {
                    Username = seedUser.Username,
                    PasswordHash = seedUser.Password,
                    Role = string.IsNullOrWhiteSpace(seedUser.Role) ? "User" : seedUser.Role
                });

                logger.LogInformation("Created seed user {Username} with role {Role}.", seedUser.Username, seedUser.Role);
            }
        }

        private static async Task SeedInterestRatesAsync(IConfiguration configuration, IServiceProvider services, ILogger logger)
        {
            var options = configuration
                .GetSection(SeedInterestRatesOptions.SectionName)
                .Get<SeedInterestRatesOptions>() ?? new SeedInterestRatesOptions();

            if (!options.Enabled)
            {
                logger.LogInformation("Interest rate seeding is disabled.");
                return;
            }

            var context = services.GetRequiredService<AppDbContext>();

            // Rate and start date together identify a rate, so re-running does not
            // duplicate rows and a repeat inside the configured list is ignored.
            var known = await context.InterestRates
                .Select(r => new { r.Rate, r.ValidFrom })
                .ToListAsync();
            var seen = known.Select(r => (r.Rate, r.ValidFrom)).ToHashSet();
            var added = 0;

            foreach (var seedRate in options.Rates)
            {
                if (seedRate.Rate <= 0)
                {
                    logger.LogWarning("Skipped a seed interest rate that is not greater than zero.");
                    continue;
                }

                var validFrom = seedRate.ValidFrom ?? DateTime.UtcNow.Date;

                if (!seen.Add((seedRate.Rate, validFrom)))
                {
                    logger.LogInformation("Seed interest rate {Rate}% valid from {ValidFrom:d} already exists.", seedRate.Rate, validFrom);
                    continue;
                }

                await context.InterestRates.AddAsync(new InterestRate
                {
                    Rate = seedRate.Rate,
                    ValidFrom = validFrom
                });

                added++;
                logger.LogInformation("Created seed interest rate {Rate}% valid from {ValidFrom:d}.", seedRate.Rate, validFrom);
            }

            if (added > 0)
            {
                await context.SaveChangesAsync();
            }
        }
    }
}
