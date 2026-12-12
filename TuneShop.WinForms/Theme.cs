using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;

namespace TuneShop.WinForms;

public static class Theme
{
    // The orange used for the logo and highlights.
    public static readonly Color Accent = Color.FromArgb(255, 140, 0);

    // A dark skin: the app should feel like a garage, not an office form.
    public static void Apply()
    {
        WindowsFormsSettings.DefaultLookAndFeel.SetSkinStyle(SkinStyle.WXI, SkinSvgPalette.WXI.Darkness);
    }
}
