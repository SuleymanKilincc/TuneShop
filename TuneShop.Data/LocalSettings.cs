using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;

namespace TuneShop.Data
{
    // Where the database connection and the AI key come from. While developing they are in .NET user secrets;
    // on a computer where the program was installed they are in a small file in that person's own AppData folder.
    // Neither place is inside the project, so neither can reach GitHub. User secrets win when both exist.
    public static class LocalSettings
    {
        public static string FilePath { get; set; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TuneShop", "settings.json");

        public static IConfiguration Load()
        {
            var builder = new ConfigurationBuilder();
            if (File.Exists(FilePath))
                builder.AddJsonFile(FilePath, optional: true, reloadOnChange: false);
            return builder.AddUserSecrets<TuneShopDbContextFactory>().Build();
        }

        // Writes one setting, keeping the others that are already in the file.
        public static void Save(string name, string? value)
        {
            JsonObject root = File.Exists(FilePath) ? JsonNode.Parse(File.ReadAllText(FilePath)) as JsonObject ?? new JsonObject() : new JsonObject();

            // "Gemini:ApiKey" is stored as { "Gemini": { "ApiKey": ... } }, which is how configuration reads it back.
            string[] path = name.Split(':');
            JsonObject node = root;
            for (int i = 0; i < path.Length - 1; i++)
            {
                if (node[path[i]] is not JsonObject child)
                    node[path[i]] = child = new JsonObject();
                node = child;
            }
            if (value == null)
                node.Remove(path[^1]);
            else
                node[path[^1]] = value;

            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
    }
}
