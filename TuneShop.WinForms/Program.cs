using System.Globalization;

namespace TuneShop.WinForms;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        // The screens are in Turkish, so dates and numbers are too, whatever Windows is set to.
        var turkish = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = turkish;
        CultureInfo.CurrentCulture = turkish;

        Theme.Apply();

        // Anything a screen does not catch ends up here instead of closing the program.
        Application.ThreadException += (_, e) => Ui.Error(Ui.Describe(e.Exception));

        Startup.PrepareDatabase();

        Application.Run(new MainForm());
    }
}
