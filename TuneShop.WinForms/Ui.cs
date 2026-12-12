using System.Data.Common;
using DevExpress.XtraEditors;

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
        if (e is DbException || e.InnerException is DbException)
            return "Veritabanına bağlanılamadı. PostgreSQL çalışıyor mu ve bağlantı bilgisi kayıtlı mı?\n\n" + e.Message;

        return e.Message;
    }
}
