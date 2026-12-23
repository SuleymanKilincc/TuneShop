using System.Data.Common;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace TuneShop.WinForms;

// Small helpers every screen uses, so messages look the same everywhere.
internal static class Ui
{
    private const string Title = "TuneShop";

    public static void Error(string message) =>
        XtraMessageBox.Show(message, Title, MessageBoxButtons.OK, MessageBoxIcon.Error);

    public static void Info(string message) =>
        XtraMessageBox.Show(message, Title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static bool Confirm(string message) =>
        XtraMessageBox.Show(message, Title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    // Runs what a button does; a failure becomes a message instead of a crash.
    public static bool Run(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception e)
        {
            Error(Describe(e));
            return false;
        }
    }

    // Turns a technical exception into something the person at the counter can act on.
    public static string Describe(Exception e)
    {
        // The database answered and said no (another record depends on this one, or a value is taken):
        // that is not a connection problem. Those error codes start with 23.
        DbException? database = e as DbException ?? e.InnerException as DbException;
        if (database?.SqlState?.StartsWith("23", StringComparison.Ordinal) == true)
            return "Bu işlem yapılamadı: kayıt başka kayıtlara bağlı veya aynı değer zaten kayıtlı.";

        if (e is System.IO.IOException)
            return "Dosya yazılamadı veya okunamadı. Aynı dosya başka bir programda açıksa kapatıp tekrar deneyin.\n\n" + e.Message;

        if (database != null)
            return "Veritabanına bağlanılamadı. PostgreSQL çalışıyor mu ve bağlantı bilgisi kayıtlı mı?\n\n" + e.Message;

        // The repositories report in English; these are the refusals a person can run into.
        return e.Message switch
        {
            "Another customer already has this phone number." => "Bu telefon numarası başka bir müşteride kayıtlı.",
            "A car with this plate is already registered." => "Bu plaka başka bir araçta kayıtlı.",
            "This model cannot be deleted: a customer owns one." => "Bu model silinemez: bir müşterinin bu modelde aracı var.",
            "This customer cannot be deleted: one of their cars has work orders." => "Bu müşteri silinemez: araçlarından birinin iş emri var. Önce o iş emrini silin.",
            "This car cannot be deleted: it has work orders." => "Bu araç silinemez: iş emri var. Önce o iş emrini silin.",
            "Customer not found." or "Vehicle not found." or "Part not found." or "Car not found." or "Work order not found." or "Appointment not found."
                => "Kayıt bulunamadı. Başka biri silmiş olabilir; listeyi yenileyin.",
            "The AI service rejected the API key." => "Yapay zekâ servisi anahtarı kabul etmedi. Anahtarı kontrol edin.",
            "The AI service is busy or the usage limit is reached. Try again in a minute." => "Yapay zekâ servisi meşgul veya kullanım sınırına ulaşıldı. Bir dakika sonra tekrar deneyin.",
            "The AI service has a problem right now. Try again later." => "Yapay zekâ servisinde şu an bir sorun var. Daha sonra tekrar deneyin.",
            "The AI service did not answer in time. Try again." => "Yapay zekâ servisi zamanında cevap vermedi. Tekrar deneyin.",
            "The AI service cannot be reached. Check the internet connection." => "Yapay zekâ servisine ulaşılamadı. İnternet bağlantısını kontrol edin.",
            "The AI service sent an answer that could not be read." => "Yapay zekâ servisinin cevabı okunamadı.",
            "The advisor could not finish in a reasonable number of steps. Ask again more simply." => "Danışman makul sürede sonuca varamadı. İsteği daha sade yazıp tekrar deneyin.",
            "An appointment must end after it starts." => "Bitiş saati başlangıçtan sonra olmalı.",
            "This car already has an appointment at that time." => "Bu aracın o saatte başka bir randevusu var.",
            "All lifts are taken at that time." => "O saatte iki lift de dolu. Başka bir saat seçin.",
            "Only a quote can be approved." => "Yalnızca teklif aşamasındaki iş emri onaylanabilir.",
            "Only an approved order can be completed." => "Bir iş emrini tamamlamak için önce onaylamak gerekir.",
            "A completed or cancelled order cannot be cancelled." => "Tamamlanmış veya iptal edilmiş iş emri iptal edilemez.",
            "There is nothing to quote: the build has no upgrades." => "Teklif için en az bir modifiye parça takın.",
            "A work order needs at least one part." => "İş emrinde en az bir parça olmalı.",
            _ => Translations.Of(e.Message)
        };
    }

    // A grid set up the same way on every screen: read-only rows, no group panel, striped.
    public static (GridControl Grid, GridView View) CreateGrid()
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        var view = new GridView();
        grid.MainView = view;
        grid.ViewCollection.Add(view);

        view.OptionsBehavior.Editable = false;
        view.OptionsView.ColumnAutoWidth = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.RowHeight = 30;
        return (grid, view);
    }

    public static SimpleButton Button(string text, int x, int width) =>
        new SimpleButton { Text = text, Size = new Size(width, 34), Location = new Point(x, 11) };
}
