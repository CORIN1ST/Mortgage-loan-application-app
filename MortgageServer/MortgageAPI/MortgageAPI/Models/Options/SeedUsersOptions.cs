namespace MortgageAPI.Models.Options
{
    /// <summary>
    /// Bootstrap accounts created on start-up. The API has no open registration
    /// endpoint (POST api/auth/register requires the Admin role), so without at
    /// least one seeded account a fresh database cannot be logged into.
    /// </summary>
    public class SeedUsersOptions
    {
        public const string SectionName = "SeedUsers";

        public bool Enabled { get; set; }

        public List<SeedUserOptions> Users { get; set; } = new();
    }

    public class SeedUserOptions
    {
        public string Username { get; set; } = string.Empty;

        public string Password { get; set; } = string.Empty;

        public string Role { get; set; } = "User";
    }
}
