using System.Globalization;
using System.Net.Http;
using DevExpress.XtraEditors;
using TuneShop.Core.Advisor;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;
using TuneShop.Data;

namespace TuneShop.WinForms.Views;

// The advisor tab: the customer says what they want, the AI looks at the catalog and runs the
// shop's own calculation engine, and offers a build that can be fitted with one click.
public class AdvisorView : XtraUserControl
{
    private static readonly CultureInfo Turkish = new CultureInfo("tr-TR");
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };

    // Short label on the button, full sentence put into the question box.
    private static readonly (string Label, string Text)[] Starters =
    {
        ("Ucuz ve hızlı", "Bütçem kısıtlı, en az parayla en çok hızlanmayı istiyorum."),
        ("Pist ve yol tutuşu", "Pistte kullanacağım, yol tutuşu ve frenler önemli."),
        ("Gösterişli görünüm", "Arabam gösterişli görünsün, performans ikinci planda.")
    };

    // What the advisor needs from the workshop screen, asked for at the moment of use.
    private readonly Func<Build?> _currentBuild;
    private readonly Func<IReadOnlyList<Part>> _catalog;
    private readonly Func<decimal> _hourlyRate;
    private readonly Action<Build> _apply;

    private readonly MemoEdit _transcript = new MemoEdit();
    private readonly MemoEdit _question = new MemoEdit();
    private readonly SimpleButton _ask = new SimpleButton();
    private readonly LabelControl _status = new LabelControl();
    private readonly PanelControl _offer = new PanelControl();
    private readonly LabelControl _offerText = new LabelControl();
    private readonly SimpleButton _applyButton = new SimpleButton();

    private ToolAdvisor? _advisor;
    private decimal _advisorRate;
    private AdvisorProposal? _proposal;
    private bool _busy;
    private int _conversation;

    public AdvisorView(Func<Build?> currentBuild, Func<IReadOnlyList<Part>> catalog, Func<decimal> hourlyRate, Action<Build> apply)
    {
        _currentBuild = currentBuild;
        _catalog = catalog;
        _hourlyRate = hourlyRate;
        _apply = apply;

        BuildLayout();
        Greet();
    }

    // A new car or a new rate means the old conversation no longer describes the situation.
    public void Reset()
    {
        _conversation++;
        _advisor = null;
        _proposal = null;
        _offer.Visible = false;
        _transcript.Text = "";
        Greet();
    }

    // The catalog was read again: the next question starts from it, what is on screen stays.
    public void Forget() => _advisor = null;

    private void Greet()
    {
        Say("Danışman", "Merhaba! Ne istediğinizi söyleyin: bütçe, kullanım şekli, hedef. Atölyenin kataloğuna bakıp hesap motoruyla denetleyerek bir modifiye önereceğim.");
    }

    // ---------------------------------------------------------------- layout

    private void BuildLayout()
    {
        // Bottom block first (docked), then the transcript takes what is left.
        var input = new PanelControl { Dock = DockStyle.Bottom, Height = 160, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };

        // The question box and the button side by side; the box takes the width that is left.
        var row = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 4, 0, 4) };
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        row.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _question.Properties.NullValuePrompt = "İsteğinizi yazın... (Ctrl+Enter ile gönder)";
        _question.Properties.NullValuePromptShowForEmptyValue = true;
        _question.Dock = DockStyle.Fill;
        _question.KeyDown += (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Ask();
            }
        };

        _ask.Text = "Sor";
        _ask.Dock = DockStyle.Fill;
        _ask.Margin = new Padding(8, 0, 0, 0);
        _ask.Click += (_, _) => Ask();
        row.Controls.Add(_question, 0, 0);
        row.Controls.Add(_ask, 1, 0);

        var chips = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 34, WrapContents = false };
        foreach ((string label, string text) in Starters)
        {
            var chip = new SimpleButton { Text = label, Size = new Size(170, 26), ToolTip = text };
            chip.Click += (_, _) => _question.Text = text;
            chips.Controls.Add(chip);
        }

        _status.Dock = DockStyle.Bottom;
        _status.Height = 22;
        _status.AutoSizeMode = LabelAutoSizeMode.None;
        _status.Appearance.ForeColor = Color.FromArgb(150, 150, 150);

        // The last control added is placed first: status at the very bottom, chips above it, the question fills the rest.
        input.Controls.Add(row);
        input.Controls.Add(chips);
        input.Controls.Add(_status);

        // The offer: appears under the transcript once the advisor has settled on a build.
        _offer.Dock = DockStyle.Bottom;
        _offer.Height = 74;
        _offer.Visible = false;
        _offerText.Dock = DockStyle.Fill;
        _offerText.AutoSizeMode = LabelAutoSizeMode.None;
        _offerText.Padding = new Padding(10, 8, 0, 0);
        _offerText.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _applyButton.Text = "Öneriyi araca tak";
        _applyButton.Dock = DockStyle.Right;
        _applyButton.Width = 190;
        _applyButton.Click += (_, _) => ApplyOffer();
        _offer.Controls.AddRange(new Control[] { _offerText, _applyButton });

        _transcript.Dock = DockStyle.Fill;
        _transcript.Properties.ReadOnly = true;
        _transcript.Properties.ScrollBars = ScrollBars.Vertical;
        _transcript.Properties.WordWrap = true;

        Controls.Add(_transcript);
        Controls.Add(_offer);
        Controls.Add(input);
        Controls.SetChildIndex(_transcript, 0);
    }

    // ---------------------------------------------------------------- asking

    private async void Ask()
    {
        if (_busy)
            return;

        string question = _question.Text.Trim();
        if (question.Length == 0)
            return;

        Build? build = _currentBuild();
        if (build == null)
        {
            Ui.Info("Önce üstten bir araç seçin.");
            return;
        }

        AdvisorConfig? config = null;
        if (!Ui.Run(() => config = AdvisorSettings.Find()))
            return;
        if (config == null)
        {
            Say("Sistem", "Yapay zekâ anahtarı ayarlanmamış. Anahtarı bir kez, repodan ayrı bir yere kaydedin:\n" +
                          "dotnet user-secrets set \"Gemini:ApiKey\" \"<anahtarınız>\" --project TuneShop.Data");
            return;
        }

        // The advisor quotes prices with the rate it was made with, so a changed rate starts a new conversation.
        if (_advisor == null || _advisorRate != _hourlyRate())
        {
            _advisorRate = _hourlyRate();
            _advisor = Create(config, build, _catalog(), _advisorRate);
        }

        Say("Siz", question);
        _question.Text = "";
        SetBusy(true);
        int conversation = _conversation;
        ToolAdvisor advisor = _advisor;
        try
        {
            AdvisorReply reply = await advisor.AskAsync(question);

            // Another car was chosen while waiting: this answer belongs to the old one.
            if (conversation != _conversation)
                return;
            Say("Danışman", reply.Text.Length > 0 ? reply.Text : "(boş cevap)");
            ShowOffer(reply.Proposal, build);
        }
        catch (Exception e)
        {
            // A half-finished exchange would make the service refuse every later question, so start over.
            _advisor = null;
            if (conversation == _conversation)
                Say("Sistem", Ui.Describe(e));
        }
        finally
        {
            SetBusy(false);
        }
    }

    // The advisor for the service the key belongs to.
    private static ToolAdvisor Create(AdvisorConfig config, Build build, IReadOnlyList<Part> catalog, decimal rate) =>
        config.Provider == AdvisorConfig.Gemini
            ? new GeminiAdvisor(Http, config.ApiKey, config.Model ?? GeminiAdvisor.DefaultModel, build, catalog, rate)
            : new ClaudeAdvisor(Http, config.ApiKey, config.Model ?? ClaudeAdvisor.DefaultModel, build, catalog, rate);

    private void SetBusy(bool busy)
    {
        _busy = busy;
        _ask.Enabled = !busy;
        _status.Text = busy ? "Danışman katalogu inceliyor ve hesap yapıyor..." : "";
    }

    private void Say(string who, string text)
    {
        _transcript.Text += (_transcript.Text.Length > 0 ? "\r\n\r\n" : "") + who + ": " + text.Replace("\n", "\r\n");
        _transcript.SelectionStart = _transcript.Text.Length;
        _transcript.ScrollToCaret();
    }

    // ---------------------------------------------------------------- the offer

    private void ShowOffer(AdvisorProposal? proposal, Build current)
    {
        _proposal = proposal;
        _offer.Visible = proposal != null;
        if (proposal == null)
            return;

        // The names and the price come from the engine's build, not from the AI's words.
        var toolbox = new AdvisorToolbox(current.Vehicle, _catalog(), _hourlyRate());
        Build? built = toolbox.TryBuild(proposal.PartIds, out _);
        if (built == null)
        {
            _offer.Visible = false;
            return;
        }

        _offerText.Text = "Önerilen: " + string.Join(", ", built.Upgrades.Select(p => p.Name))
                          + $"\nToplam: {built.GetGrandTotal(_hourlyRate()).ToString("C2", Turkish)}  ·  {built.GetProblems().Count} uyarı";
    }

    private void ApplyOffer()
    {
        Build? current = _currentBuild();
        if (_proposal == null || current == null)
            return;

        var toolbox = new AdvisorToolbox(current.Vehicle, _catalog(), _hourlyRate());
        Build? built = toolbox.TryBuild(_proposal.PartIds, out string? error);
        if (built == null)
        {
            Ui.Error(Translations.Of(error ?? "Öneri uygulanamadı."));
            return;
        }

        if (current.Upgrades.Count > 0 && !Ui.Confirm("Araçtaki mevcut modifiyeler önerilenlerle değiştirilecek. Devam edilsin mi?"))
            return;

        _apply(built);
        _offer.Visible = false;
        Say("Sistem", "Öneri araca takıldı. Soldaki ve sağdaki ekranlardan sonucu görebilirsiniz.");

        // The car is different now, so a new conversation starts from the new state.
        _advisor = null;
        _proposal = null;
    }
}
