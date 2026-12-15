using Microsoft.Extensions.Configuration;

namespace TuneShop.Data
{
    // The AI service key, read from the same .NET user secrets as the database connection:
    // they live outside the project folder and never reach GitHub.
    public static class AdvisorSettings
    {
        public const string KeyName = "Anthropic:ApiKey";
        public const string ModelName = "Anthropic:Model";

        // Empty when no key has been set; the screen then explains how to set one.
        public static string? FindApiKey() => Read().GetSection(KeyName).Value is { Length: > 0 } key ? key : null;

        // Null means "use the default model".
        public static string? FindModel() => Read().GetSection(ModelName).Value;

        private static IConfiguration Read() => new ConfigurationBuilder()
            .AddUserSecrets<TuneShopDbContextFactory>()
            .Build();
    }
}
