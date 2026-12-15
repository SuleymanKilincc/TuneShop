using Microsoft.Extensions.Configuration;

namespace TuneShop.Data
{
    // Which AI service to use and its key.
    public record AdvisorConfig(string Provider, string ApiKey, string? Model)
    {
        public const string Gemini = "Gemini";
        public const string Anthropic = "Anthropic";
    }

    // The AI service key, read from the same .NET user secrets as the database connection:
    // they live outside the project folder and never reach GitHub.
    public static class AdvisorSettings
    {
        public const string GeminiKeyName = "Gemini:ApiKey";
        public const string GeminiModelName = "Gemini:Model";
        public const string AnthropicKeyName = "Anthropic:ApiKey";
        public const string AnthropicModelName = "Anthropic:Model";

        // Null when no key has been set; the screen then explains how to set one.
        public static AdvisorConfig? Find()
        {
            IConfiguration settings = new ConfigurationBuilder()
                .AddUserSecrets<TuneShopDbContextFactory>()
                .Build();

            string? gemini = Value(settings, GeminiKeyName);
            if (gemini != null)
                return new AdvisorConfig(AdvisorConfig.Gemini, gemini, Value(settings, GeminiModelName));

            string? other = Value(settings, AnthropicKeyName);
            if (other == null)
                return null;

            // A Google key put in the other slot by mistake is still used as a Google key.
            if (LooksLikeGoogleKey(other))
                return new AdvisorConfig(AdvisorConfig.Gemini, other, Value(settings, GeminiModelName));

            return new AdvisorConfig(AdvisorConfig.Anthropic, other, Value(settings, AnthropicModelName));
        }

        // Google API keys start with "AIza" (the long-standing form) or "AQ." (the newer one).
        private static bool LooksLikeGoogleKey(string key) =>
            key.StartsWith("AIza", StringComparison.Ordinal) || key.StartsWith("AQ.", StringComparison.Ordinal);

        private static string? Value(IConfiguration settings, string name) =>
            settings.GetSection(name).Value is { Length: > 0 } value ? value : null;
    }
}
