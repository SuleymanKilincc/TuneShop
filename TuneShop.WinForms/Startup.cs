using System.IO;
using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Catalog;
using TuneShop.Data;

namespace TuneShop.WinForms;

// What the program does once before the first screen: make sure the database has its tables
// and, on a fresh database, offer the sample cars and parts so the screens are not empty.
internal static class Startup
{
    public static void PrepareDatabase()
    {
        try
        {
            using (TuneShopDbContext db = TuneShopDbContextFactory.Create())
                db.Database.Migrate();

            var vehicles = new VehicleRepository();
            if (vehicles.GetAll().Count > 0)
                return;

            string sample = Path.Combine(AppContext.BaseDirectory, "CatalogData", "Sample");
            if (!Directory.Exists(sample))
                return;

            if (!Ui.Confirm("Katalog boş. Örnek araç ve parçalar (uydurma markalar) yüklensin mi?"))
                return;

            ImportResult result = new CatalogImporter(vehicles, new PartRepository()).ImportFolder(sample);
            Ui.Info($"{result.VehiclesAdded} araç ve {result.PartsAdded} parça yüklendi.");
        }
        catch (Exception e)
        {
            // The program still opens; every screen reports the same problem when it needs the database.
            Ui.Error(Ui.Describe(e));
        }
    }
}
