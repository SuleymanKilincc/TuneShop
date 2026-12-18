using DevExpress.XtraEditors;
using TuneShop.Data;

namespace TuneShop.WinForms.Views;

// Asks where the PostgreSQL server is, checks the answer by really connecting, and saves it in the
// person's own AppData folder. The password never goes into the project or any shared file.
public sealed class ConnectionForm : FormDialog
{
    private readonly TextEdit _host = new TextEdit();
    private readonly SpinEdit _port;
    private readonly TextEdit _database = new TextEdit();
    private readonly TextEdit _user = new TextEdit();
    private readonly TextEdit _password = new TextEdit();
    private readonly TextEdit _aiKey = new TextEdit();

    public ConnectionForm() : base("Veritabanı bağlantısı", 520)
    {
        _host.Text = "localhost";
        _port = Number(5432, 1, 65535);
        _database.Text = "tuneshop";
        _user.Text = "postgres";
        _password.Properties.UseSystemPasswordChar = true;
        _aiKey.Properties.UseSystemPasswordChar = true;
        _aiKey.Properties.NullValuePrompt = "İsteğe bağlı; yapay zekâ danışmanı için";
        _aiKey.Properties.NullValuePromptShowForEmptyValue = true;
        _port.Properties.EditMask = "d";

        AddRow("Sunucu", _host);
        AddRow("Port", _port);
        AddRow("Veritabanı adı", _database);
        AddRow("Kullanıcı", _user);
        AddRow("Parola", _password);
        AddRow("Gemini API anahtarı", _aiKey);
    }

    protected override bool Apply()
    {
        if (_host.Text.Trim().Length == 0)
            return Problem(_host, "Sunucu adı boş olamaz.");
        if (_database.Text.Trim().Length == 0)
            return Problem(_database, "Veritabanı adı boş olamaz.");

        var details = new ConnectionDetails(_host.Text, (int)_port.Value, _database.Text, _user.Text, _password.Text);
        try
        {
            Cursor = Cursors.WaitCursor;
            ConnectionSetup.Verify(details);
            ConnectionSetup.Save(details);
            if (_aiKey.Text.Trim().Length > 0)
                LocalSettings.Save(AdvisorSettings.GeminiKeyName, _aiKey.Text.Trim());
            return true;
        }
        catch (ArgumentException)
        {
            return Problem(_database, "Veritabanı adında yalnızca harf, rakam ve alt çizgi olabilir.");
        }
        catch (Exception e)
        {
            // Npgsql's message never contains the password.
            return Problem(_host, "PostgreSQL'e bağlanılamadı. Sunucunun açık olduğunu, portu, kullanıcıyı ve parolayı kontrol edin.\n" + e.Message);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }
}
