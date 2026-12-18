using System.IO;
using Microsoft.EntityFrameworkCore;
using TuneShop.Core.Catalog;
using TuneShop.Data;
using TuneShop.WinForms.Views;

namespace TuneShop.WinForms;

// What the program does once before the first screen: make sure the database has its tables
// and, on a fresh database, offer the sample cars and parts so the screens are not empty.
internal static class Startup
{
    public static void PrepareDatabase()
    {
        // A computer that has never been set up has no connection yet: ask for it before anything else.
        if (!ConnectionSetup.IsConfigured && !AskForConnection())
            return;

        while (true)
        {
            try
            {
                Prepare();
                return;
            }
            catch (Exception e) when (IsConnectionProblem(e))
            {
                if (!Ui.Confirm(Ui.Describe(e) + "\n\nBağlantı ayarlarını şimdi değiştirmek ister misiniz?") || !AskForConnection())
                    return;
            }
            catch (Exception e)
            {
                // The program still opens; every screen reports the same problem when it needs the database.
                Ui.Error(Ui.Describe(e));
                return;
            }
        }
    }

    private static bool AskForConnection()
    {
        using var dialog = new ConnectionForm();
        return dialog.ShowDialog() == DialogResult.OK;
    }

    private static bool IsConnectionProblem(Exception e) =>
        e is System.Data.Common.DbException || e.InnerException is System.Data.Common.DbException
        || e is InvalidOperationException { Message: var m } && m.StartsWith("No database connection", StringComparison.Ordinal);

    private static void Prepare()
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
}
