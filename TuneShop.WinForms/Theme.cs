using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using TuneShop.Core.Enums;

namespace TuneShop.WinForms;

public static class Theme
{
    // The orange used for the logo and highlights.
    public static readonly Color Accent = Color.FromArgb(255, 140, 0);

    // One colour per performance class, so a class looks the same on every screen.
    public static Color ClassColor(PerformanceClass performanceClass) => performanceClass switch
    {
        PerformanceClass.D => Color.FromArgb(158, 158, 158),
        PerformanceClass.C => Color.FromArgb(76, 175, 80),
        PerformanceClass.B => Color.FromArgb(33, 150, 243),
        PerformanceClass.A => Color.FromArgb(255, 152, 0),
        PerformanceClass.S => Color.FromArgb(224, 64, 251),
        _ => Color.FromArgb(244, 67, 54)
    };

    // A dark skin: the app should feel like a garage, not an office form.
    public static void Apply()
    {
        WindowsFormsSettings.DefaultLookAndFeel.SetSkinStyle(SkinStyle.WXI, SkinSvgPalette.WXI.Darkness);
    }
}
