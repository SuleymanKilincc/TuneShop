namespace TuneShop.WinForms;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        Theme.Apply();

        // Anything a screen does not catch ends up here instead of closing the program.
        Application.ThreadException += (_, e) => Ui.Error(Ui.Describe(e.Exception));

        Application.Run(new MainForm());
    }
}
