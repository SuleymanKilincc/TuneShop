using System.Text.Json;
using System.Text.Json.Serialization;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;
using TuneShop.Core.Repositories;

namespace TuneShop.Core.Catalog
{
    public record ImportResult(int VehiclesAdded, int PartsAdded, int Skipped);

    // Fills the catalog from vehicles.json and parts.json in a folder. The cars and parts are data,
    // not code, so a different folder gives a different catalog.
    public class CatalogImporter
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
        };

        // "Turbo" in the file means the Turbo class, and so on for every part class.
        private static readonly Dictionary<string, Type> PartTypes = typeof(Part).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Part)) && !t.IsAbstract)
            .ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);

        private readonly IVehicleRepository _vehicles;
        private readonly IPartRepository _parts;

        public CatalogImporter(IVehicleRepository vehicles, IPartRepository parts)
        {
            _vehicles = vehicles;
            _parts = parts;
        }

        public ImportResult ImportFolder(string folder)
        {
            if (!Directory.Exists(folder))
                throw new DirectoryNotFoundException($"Catalog folder not found: {folder}");

            // Everything is read and checked first, so a mistake in the file adds nothing.
            List<Vehicle> vehicles = ReadVehicles(Path.Combine(folder, "vehicles.json"));
            List<Part> parts = ReadParts(Path.Combine(folder, "parts.json"));

            HashSet<string> knownVehicles = _vehicles.GetAll().Select(VehicleKey).ToHashSet();
            HashSet<string> knownParts = _parts.GetAll().Select(PartKey).ToHashSet();
            int vehiclesAdded = 0, partsAdded = 0, skipped = 0;

            foreach (Vehicle vehicle in vehicles)
            {
                if (!knownVehicles.Add(VehicleKey(vehicle)))
                {
                    skipped++;
                    continue;
                }
                _vehicles.Add(vehicle);
                vehiclesAdded++;
            }

            foreach (Part part in parts)
            {
                if (!knownParts.Add(PartKey(part)))
                {
                    skipped++;
                    continue;
                }
                _parts.Add(part);
                partsAdded++;
            }

            return new ImportResult(vehiclesAdded, partsAdded, skipped);
        }

        private static string VehicleKey(Vehicle v) => $"{v.Model.Trim().ToLowerInvariant()}|{v.Year}";

        private static string PartKey(Part p) => $"{p.GetType().Name}|{p.Name.Trim().ToLowerInvariant()}";

        private static List<Vehicle> ReadVehicles(string path)
        {
            var result = new List<Vehicle>();
            foreach ((JsonElement entry, int number) in ReadEntries(path))
            {
                Vehicle? vehicle = Wrap(path, number, () => entry.Deserialize<Vehicle>(Options));
                result.Add(vehicle ?? throw Problem(path, number, "the entry is empty."));
            }
            return result;
        }

        private static List<Part> ReadParts(string path)
        {
            var result = new List<Part>();
            foreach ((JsonElement entry, int number) in ReadEntries(path))
            {
                if (entry.ValueKind != JsonValueKind.Object || !entry.TryGetProperty("type", out JsonElement typeName))
                    throw Problem(path, number, "every part needs a \"type\".");

                string name = typeName.GetString() ?? "";
                if (!PartTypes.TryGetValue(name, out Type? partType))
                    throw Problem(path, number, $"unknown part type \"{name}\".");

                Part? part = Wrap(path, number, () => (Part?)entry.Deserialize(partType, Options));
                result.Add(part ?? throw Problem(path, number, "the entry is empty."));
            }
            return result;
        }

        // A missing file is fine: a folder may hold only cars or only parts.
        private static List<(JsonElement, int)> ReadEntries(string path)
        {
            var entries = new List<(JsonElement, int)>();
            if (!File.Exists(path))
                return entries;

            try
            {
                using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path), new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true
                });
                if (document.RootElement.ValueKind != JsonValueKind.Array)
                    throw new InvalidDataException($"{Path.GetFileName(path)}: the file must hold a list.");

                int number = 1;
                foreach (JsonElement entry in document.RootElement.EnumerateArray())
                    entries.Add((entry.Clone(), number++));
            }
            catch (JsonException e)
            {
                throw new InvalidDataException($"{Path.GetFileName(path)}: {e.Message}", e);
            }
            return entries;
        }

        // Missing fields, unknown choices and rejected values all come out as one kind of error.
        private static T Wrap<T>(string path, int number, Func<T> read)
        {
            try
            {
                return read();
            }
            catch (Exception e) when (e is JsonException or ArgumentException or InvalidOperationException)
            {
                throw Problem(path, number, e.Message, e);
            }
        }

        private static InvalidDataException Problem(string path, int number, string message, Exception? inner = null) =>
            new InvalidDataException($"{Path.GetFileName(path)}, entry {number}: {message}", inner);
    }
}
