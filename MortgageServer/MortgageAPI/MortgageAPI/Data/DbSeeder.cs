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
        /// configured under the SeedUsers section. Existing users are left alone,
        /// so this is safe to run on every start-up.
        /// </summary>
        public static async Task SeedUsersAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var services = scope.ServiceProvider;
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbSeeder));

            var options = app.Configuration
                .GetSection(SeedUsersOptions.SectionName)
                .Get<SeedUsersOptions>() ?? new SeedUsersOptions();

            if (app.Environment.IsDevelopment())
            {
                var context = services.GetRequiredService<AppDbContext>();
                await context.Database.MigrateAsync();
            }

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
    }
}
