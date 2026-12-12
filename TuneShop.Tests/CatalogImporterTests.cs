using TuneShop.Core.Catalog;
using TuneShop.Core.Dyno;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;
using TuneShop.Core.Repositories;

namespace TuneShop.Tests
{
    public class CatalogImporterTests : IDisposable
    {
        private readonly FakeVehicles _vehicles = new FakeVehicles();
        private readonly FakeParts _parts = new FakeParts();
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "tuneshop-test-" + Guid.NewGuid());

        public CatalogImporterTests()
        {
            Directory.CreateDirectory(_folder);
        }

        public void Dispose()
        {
            Directory.Delete(_folder, true);
        }

        private CatalogImporter Importer() => new CatalogImporter(_vehicles, _parts);

        private void Write(string file, string json) => File.WriteAllText(Path.Combine(_folder, file), json);

        // The sample catalog lives in the repository, a few folders above the test program.
        private static string SampleFolder()
        {
            DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "CatalogData", "Sample")))
                dir = dir.Parent;
            return Path.Combine(dir!.FullName, "CatalogData", "Sample");
        }

        [Fact]
        public void SampleCatalog_LoadsCompletely()
        {
            ImportResult result = Importer().ImportFolder(SampleFolder());

            Assert.Equal(6, result.VehiclesAdded);
            Assert.Equal(44, result.PartsAdded);
            Assert.Equal(72, result.StockPartsAdded);
            Assert.Equal(0, result.Skipped);
        }

        [Fact]
        public void FactoryParts_AreNotCountedAsPartsForSale()
        {
            Importer().ImportFolder(SampleFolder());

            Assert.Equal(44, _parts.All.Count);
            Assert.All(_vehicles.All, v => Assert.NotEmpty(v.StockParts));
        }

        [Fact]
        public void FactoryParts_MatchTheCarTheyCameWith()
        {
            Importer().ImportFolder(SampleFolder());

            foreach (Vehicle car in _vehicles.All)
            {
                Engine engine = Assert.IsType<Engine>(car.GetStockPart(PartCategory.Engine));
                Assert.Equal(car.Horsepower, engine.Horsepower);
                Assert.Equal(car.Torque, engine.Torque);

                Tire tire = Assert.IsType<Tire>(car.GetStockPart(PartCategory.Tire));
                Wheel wheel = Assert.IsType<Wheel>(car.GetStockPart(PartCategory.Wheel));
                Assert.Equal(wheel.Diameter, tire.Diameter);

                // A factory car has no fitting problems.
                Assert.Empty(new Build(car).GetProblems());
            }
        }

        [Fact]
        public void RaceCarWithRaceTires_AcceleratesHarderThanRoadCar()
        {
            Importer().ImportFolder(SampleFolder());
            Vehicle road = _vehicles.All.Single(v => v.Model == "Borealis V8");
            Vehicle race = _vehicles.All.Single(v => v.Model == "Tempest R");

            double roadTime = PerformanceCalculator.CalculateZeroToHundredSeconds(new Build(road))!.Value;
            double raceTime = PerformanceCalculator.CalculateZeroToHundredSeconds(new Build(race))!.Value;

            Assert.True(raceTime < roadTime, $"race {raceTime:0.0} s, road {roadTime:0.0} s");
        }

        [Fact]
        public void UnknownFactoryPartType_IsRejectedWithItsPosition()
        {
            Write("vehicles.json", """
                [ { "model": "A", "year": 2020, "type": "Street", "horsepower": 100, "torque": 100, "weight": 1000,
                    "stockParts": [ { "type": "Jetpack" } ] } ]
                """);

            var error = Assert.Throws<InvalidDataException>(() => Importer().ImportFolder(_folder));

            Assert.Contains("entry 1", error.Message);
            Assert.Contains("stock part 1", error.Message);
        }

        [Fact]
        public void TwoFactoryPartsOfTheSameKind_AreRejected()
        {
            Write("vehicles.json", """
                [ { "model": "A", "year": 2020, "type": "Street", "horsepower": 100, "torque": 100, "weight": 1000,
                    "stockParts": [ { "type": "Spoiler", "name": "S1", "price": 0, "weight": 1, "spoilerType": "Lip" },
                                    { "type": "Spoiler", "name": "S2", "price": 0, "weight": 1, "spoilerType": "GtWing" } ] } ]
                """);

            Assert.Throws<InvalidDataException>(() => Importer().ImportFolder(_folder));
        }

        [Fact]
        public void SampleCatalog_HasEveryPartCategory()
        {
            Importer().ImportFolder(SampleFolder());

            foreach (PartCategory category in Enum.GetValues<PartCategory>())
                Assert.Contains(_parts.All, p => p.Category == category);
        }

        [Fact]
        public void LoadingTwice_AddsNothingTheSecondTime()
        {
            Importer().ImportFolder(SampleFolder());
            ImportResult second = Importer().ImportFolder(SampleFolder());

            Assert.Equal(0, second.VehiclesAdded);
            Assert.Equal(0, second.PartsAdded);
            Assert.Equal(50, second.Skipped);
        }

        [Fact]
        public void Part_ComesBackAsItsOwnClass()
        {
            Write("parts.json", """[ { "type": "turbo", "name": "T", "price": 1, "weight": 2, "laborHours": 3, "boostBar": 1.2 } ]""");

            Importer().ImportFolder(_folder);

            Turbo turbo = Assert.IsType<Turbo>(Assert.Single(_parts.All));
            Assert.Equal(1.2, turbo.BoostBar);
        }

        [Fact]
        public void UnknownPartType_IsRejectedWithItsPosition()
        {
            Write("parts.json", """
                [ { "type": "Turbo", "name": "T", "price": 1, "weight": 2, "boostBar": 1 },
                  { "type": "Jetpack", "name": "J", "price": 1, "weight": 2 } ]
                """);

            var error = Assert.Throws<InvalidDataException>(() => Importer().ImportFolder(_folder));

            Assert.Contains("entry 2", error.Message);
            Assert.Contains("Jetpack", error.Message);
        }

        [Fact]
        public void RejectedValue_AddsNothingFromThatFolder()
        {
            Write("vehicles.json", """[ { "model": "Ok", "year": 2020, "type": "Street", "horsepower": 100, "torque": 100, "weight": 1000 } ]""");
            Write("parts.json", """[ { "type": "Turbo", "name": "T", "price": 1, "weight": 2, "boostBar": 5 } ]""");

            Assert.Throws<InvalidDataException>(() => Importer().ImportFolder(_folder));

            Assert.Empty(_vehicles.All);
            Assert.Empty(_parts.All);
        }

        [Fact]
        public void MissingRequiredField_IsRejected()
        {
            Write("parts.json", """[ { "type": "Turbo", "name": "T", "price": 1, "weight": 2 } ]""");

            Assert.Throws<InvalidDataException>(() => Importer().ImportFolder(_folder));
        }

        [Fact]
        public void UnknownChoice_IsRejected()
        {
            Write("parts.json", """[ { "type": "Spoiler", "name": "S", "price": 1, "weight": 2, "spoilerType": "Rocket" } ]""");

            Assert.Throws<InvalidDataException>(() => Importer().ImportFolder(_folder));
        }

        [Fact]
        public void MissingFolder_Throws()
        {
            Assert.Throws<DirectoryNotFoundException>(() => Importer().ImportFolder(Path.Combine(_folder, "nope")));
        }

        // Stand-ins that keep the lists in memory, so these tests need no database.
        private class FakeVehicles : IVehicleRepository
        {
            public List<Vehicle> All { get; } = new List<Vehicle>();
            public IReadOnlyList<Vehicle> GetAll() => All;
            public Vehicle? GetById(int id) => All.FirstOrDefault(v => v.Id == id);
            public void Add(Vehicle vehicle) { vehicle.Id = All.Count + 1; All.Add(vehicle); }
            public void Update(Vehicle vehicle) { }
            public void Delete(int id) => All.RemoveAll(v => v.Id == id);
        }

        private class FakeParts : IPartRepository
        {
            public List<Part> All { get; } = new List<Part>();
            public IReadOnlyList<Part> GetAll() => All;
            public IReadOnlyList<Part> GetByCategory(PartCategory category) => All.Where(p => p.Category == category).ToList();
            public Part? GetById(int id) => All.FirstOrDefault(p => p.Id == id);
            public void Add(Part part) { part.Id = All.Count + 1; All.Add(part); }
            public void Update(Part part) { }
            public void Delete(int id) => All.RemoveAll(p => p.Id == id);
        }
    }
}
