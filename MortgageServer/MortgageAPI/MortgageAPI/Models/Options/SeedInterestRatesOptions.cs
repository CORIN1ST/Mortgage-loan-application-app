namespace MortgageAPI.Models.Options
{
    /// <summary>
    /// Reference rates offered on the loan application form. The migrations seed
    /// no data, so without these the rate dropdown renders empty and no loan can
    /// be submitted.
    /// </summary>
    public class SeedInterestRatesOptions
    {
        public const string SectionName = "SeedInterestRates";

        public bool Enabled { get; set; }

        public List<SeedInterestRateOptions> Rates { get; set; } = new();
    }

    public class SeedInterestRateOptions
    {
        public decimal Rate { get; set; }

        /// <summary>Defaults to the current date when omitted.</summary>
        public DateTime? ValidFrom { get; set; }
    }
}
