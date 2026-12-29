using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Newtonsoft.Json;


namespace SpinWheelApp
{
    // ---- UI bridge: lets the (non-UI) WaccaCircle input loops marshal calls
    // onto the WPF dispatcher without referencing the removed WinForms form. ----
    public static class WaccaUi
    {
        private static MainWindow _window;

        /// <summary>Folder holding the AutoHotKey helpers (VolSet.ahk, ...).</summary>
        public static string AhkFolder
        {
            get
            {
                string baseDir = System.IO.Path.GetDirectoryName(
                    System.Reflection.Assembly.GetExecutingAssembly().Location)
                    ?? AppDomain.CurrentDomain.BaseDirectory;
                return System.IO.Path.Combine(baseDir, "ahk");
            }
        }

        public static void Attach(MainWindow window) { _window = window; }

        /// <summary>Run an action on the UI thread (fire and forget).</summary>
        public static void Ui(Action action)
        {
            var w = _window;
            if (w == null || action == null) return;
            if (w.Dispatcher.CheckAccess()) action();
            else w.Dispatcher.BeginInvoke(action);
        }

        /// <summary>Run a function on the UI thread and wait for its result.</summary>
        public static T Ui<T>(Func<T> func)
        {
            var w = _window;
            if (w == null || func == null) return default(T);
            if (w.Dispatcher.CheckAccess()) return func();
            return w.Dispatcher.Invoke(func);
        }

        /// <summary>Close the window from a background thread (Alt+F4 style).</summary>
        public static void CloseWindow()
        {
            var w = _window;
            if (w == null) return;
            if (w.Dispatcher.CheckAccess()) w.Close();
            else w.Dispatcher.BeginInvoke(new Action(w.Close));
        }

        /// <summary>
        /// Show the window for the keyboard-only app and block until it is closed
        /// (or the cancellation token fires). Replaces the old Application.Run(form).
        /// </summary>
        public static void RunKeyboardWindow(CancellationTokenSource cts)
        {
            var w = _window;
            if (w == null) return;
            w.Closed += (s, e) => { if (cts != null) cts.Cancel(); };
            if (cts != null)
                cts.Token.Register(() => CloseWindow());
            // Push the window on screen, then keep pumping the dispatcher until
            // the window closes (cts fires from Closed) - replaces Application.Run(form).
            w.Dispatcher.BeginInvoke(new Action(w.Show),
                System.Windows.Threading.DispatcherPriority.Background);
        }
    }

    /* =========================================================================
     * Roue de vignettes carrées 100 % vectorielle (aucun mp4, aucun overlay.png).
     * - scène de fond vectorielle : WaccaBackground.cs
     * - switch en haut à droite "Wacca" <-> "Other Games" (dossiers Wacca / Games)
     * - sous-menu de réglages en quartiers (WaccaWedgeMenu.cs) piloté par la molette
     * - animations GPU fluides et vignettes gelées (Freeze) mises en cache
     * - sauvegarde JSON séparée Games / Wacca (rétrocompatible)
     * ========================================================================= */
    public class WaccaCircleLauncher
    {
        [STAThread]
        public static Application Main(MainWindow mainWindow, Application previousApp = null)
        {
            var app = Application.Current ?? previousApp ?? new Application();
            app.Run(mainWindow);
            return app;
        }
    }

    public class GameEntry
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public int AppNumber { get; set; }

        /// <summary>Métadonnée optionnelle "version" ("" = non renseignée, triée en dernier).</summary>
        [JsonProperty("version", NullValueHandling = NullValueHandling.Ignore)]
        public string Version { get; set; }

        /// <summary>Métadonnée optionnelle "group_id" ("" = non renseigné, trié en dernier).</summary>
        [JsonProperty("group_id", NullValueHandling = NullValueHandling.Ignore)]
        public string GroupId { get; set; }
    }

    /// <summary>Racine du JSON "WaccaCircleLauncher.json" (aka ParamWrittenInTheJson).</summary>
    public class LauncherConfigJson
{
    public Dictionary<string, GameEntry> Games { get; set; }
    public Dictionary<string, GameEntry> Wacca { get; set; }
    public string FontFamily { get; set; }
    public string WaccaReversePath { get; set; }

    [JsonProperty("sort_mode")]
    public string SortMode { get; set; }

    [JsonProperty("is_wacca_mode")]
    public bool IsWaccaMode { get; set; }

    [JsonProperty("wacca_glow")]
    public string WaccaGlow { get; set; }

    [JsonProperty("wacca_accent")]
    public string WaccaAccent { get; set; }

    [JsonProperty("wacca_footer")]
    public string WaccaFooter { get; set; }

    [JsonProperty("games_glow")]
    public string GamesGlow { get; set; }

    [JsonProperty("games_accent")]
    public string GamesAccent { get; set; }

    [JsonProperty("games_footer")]
    public string GamesFooter { get; set; }
}
    public static class ParamStoredInRam
    {
        public static string FontFamily = "Arial";
        public static List<string> Titles = new List<string>();
        public static List<string> Descriptions = new List<string>();
        public static List<int> AppNumber = new List<int>();
        public static List<string> FileNames = new List<string>();
        public static Dictionary<string, GameEntry> GamesEntries =
            new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);
        public static Dictionary<string, GameEntry> WaccaEntries =
            new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);
        public static string WaccaReversePath = null;

        public static string SortMode = "default";
        public static bool IsWaccaMode = false;

        // Color defaults (Games vs Wacca)
        public const string DefaultWaccaGlow = "#FF2D8F"; // existing magenta
        public const string DefaultWaccaAccent = "#5B1FA8"; // deep purple (shades auto-generated)
        public const string DefaultWaccaFooter = "#C084FC"; // light purple

        public const string DefaultGamesGlow = "#80FF5A"; // light green
        public const string DefaultGamesAccent = "#1E46A8"; // royal blue (shades auto-generated)
        public const string DefaultGamesFooter = "#7CFF6B"; // light green

        public static string WaccaGlowHex = DefaultWaccaGlow;
        public static string WaccaAccentHex = DefaultWaccaAccent;
        public static string WaccaFooterHex = DefaultWaccaFooter;
        public static string GamesGlowHex = DefaultGamesGlow;
        public static string GamesAccentHex = DefaultGamesAccent;
        public static string GamesFooterHex = DefaultGamesFooter;

        public const string SortDefault = "default";
        public const string SortTitle = "title";
        public const string SortVersion = "version";
        public const string SortGroup = "group";

        public static readonly string[] SortLabels =
        {
        "Ordre par défaut", "Trier par version", "Trier par groupe", "Trier par titre"
    };

        public static readonly string[] SortKeys =
        {
        SortDefault, SortVersion, SortGroup, SortTitle
    };

        public static string NormalizeSortMode(string mode)
        {
            if (!string.IsNullOrWhiteSpace(mode))
            {
                for (int i = 0; i < SortKeys.Length; i++)
                    if (string.Equals(SortKeys[i], mode.Trim(), StringComparison.OrdinalIgnoreCase))
                        return SortKeys[i];
            }
            return SortDefault;
        }

        public static string NormalizeHexColor(string raw, string fallbackHex)
        {
            Color c;
            if (TryParseHexColor(raw, out c))
                return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
            return fallbackHex;
        }

        public static Color ParseHexColor(string raw, string fallbackHex)
        {
            Color c;
            if (TryParseHexColor(raw, out c)) return c;
            if (TryParseHexColor(fallbackHex, out c)) return c;
            return Colors.Magenta;
        }

        private static bool TryParseHexColor(string raw, out Color color)
        {
            color = Colors.Transparent;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string s = raw.Trim();
            if (!s.StartsWith("#")) s = "#" + s;
            try
            {
                object parsed = ColorConverter.ConvertFromString(s);
                if (parsed is Color c) { color = c; return true; }
            }
            catch { }
            return false;
        }

        public static int SortModeToIndex(string mode)
        {
            for (int i = 0; i < SortKeys.Length; i++)
                if (string.Equals(SortKeys[i], mode, StringComparison.OrdinalIgnoreCase)) return i;
            return 0;
        }

        public static string IndexToSortMode(int index)
        {
            if (index < 0 || index >= SortKeys.Length) return SortDefault;
            return SortKeys[index];
        }
    }

    public partial class MainWindow : Window
    {
        private static readonly string execPath =
            System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location)
            ?? AppDomain.CurrentDomain.BaseDirectory;
        private static Color BlendRgb(Color a, Color b, double t)
        {
            return Color.FromRgb(
                (byte)Math.Round(a.R + (b.R - a.R) * t),
                (byte)Math.Round(a.G + (b.G - a.G) * t),
                (byte)Math.Round(a.B + (b.B - a.B) * t));
        }

        // Reusable sweeping diagonal sheen for outer tabs, Version -/+, Confirm pad, and arrow wedges.
        // For polygonal pads/wedges, attach a frozen PathGeometry Clip matching the trapezoid points.
        private static Border MakeIdleSheenLayer(double width, double height, CornerRadius radius,
            Color tint, double periodSec, double delaySec, byte peakAlpha)
        {
            var grad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0.45) };
            grad.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, tint.R, tint.G, tint.B), 0.00));
            grad.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(peakAlpha / 2), tint.R, tint.G, tint.B), 0.36));
            grad.GradientStops.Add(new GradientStop(Color.FromArgb(peakAlpha, tint.R, tint.G, tint.B), 0.50));
            grad.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(peakAlpha / 2), tint.R, tint.G, tint.B), 0.64));
            grad.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, tint.R, tint.G, tint.B), 1.00));

            var shift = new TranslateTransform(-1.35, 0);
            grad.RelativeTransform = shift;

            var anim = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromSeconds(periodSec),
                BeginTime = TimeSpan.FromSeconds(delaySec),
                RepeatBehavior = RepeatBehavior.Forever
            };
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(-1.35, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.0))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(1.35, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(Math.Min(1.3, periodSec * 0.42)))));
            anim.KeyFrames.Add(new LinearDoubleKeyFrame(1.35, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(periodSec))));
            shift.BeginAnimation(TranslateTransform.XProperty, anim);

            return new Border
            {
                Width = width,
                Height = height,
                CornerRadius = radius,
                Background = grad,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
        }

        // Call once after BuildMiniStrip() + BuildMainWheelSlots(), and again in LoadFolder()
        // instead of assigning a flat solid brush to _slots[3].OuterBorder.BorderBrush / _miniSlots[3].Frame.BorderBrush.
        private void ApplyWheelThemeGradients(Color accent)
        {
            const double idlePulseSec = 2.6;
            const double slotStepSec = 0.52;                        // time spent sweeping each visible main card
            const double pauseSec = 0.80;                           // brief rest before restarting left -> right
            const double totalPeriod = 5 * slotStepSec + pauseSec;  // 3.40 s shared loop for zero drift

            Color slate = Color.FromRgb(0x4C, 0x58, 0x7A);
            Color deepSlate = Color.FromRgb(0x28, 0x30, 0x50);
            Color bright = BlendRgb(accent, Colors.White, 0.58);

            for (int i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (slot == null) continue;
                int dist = Math.Abs(i - 3);

                Color hi, mid, lo;
                byte glowA0, glowA1, sheenA;
                double spinSec;

                if (dist == 0)
                {
                    hi = bright; mid = accent; lo = BlendRgb(accent, deepSlate, 0.42);
                    glowA0 = 0xD8; glowA1 = 0x6E; sheenA = 0x7A; spinSec = 3.8;
                }
                else if (dist == 1)
                {
                    hi = BlendRgb(bright, slate, 0.28); mid = BlendRgb(accent, slate, 0.42); lo = BlendRgb(accent, deepSlate, 0.68);
                    glowA0 = 0x52; glowA1 = 0x1E; sheenA = 0x64; spinSec = 5.0;
                }
                else
                {
                    hi = BlendRgb(bright, slate, 0.52); mid = BlendRgb(accent, slate, 0.66); lo = deepSlate;
                    glowA0 = 0x2A; glowA1 = 0x0C; sheenA = 0x4C; spinSec = 6.2;
                }

                slot.BorderStop0.BeginAnimation(GradientStop.ColorProperty, null);
                slot.BorderStop1.BeginAnimation(GradientStop.ColorProperty, null);
                slot.BorderStop2.BeginAnimation(GradientStop.ColorProperty, null);
                slot.BorderStop0.Color = hi;
                slot.BorderStop1.Color = mid;
                slot.BorderStop2.Color = lo;

                slot.BorderSpin.BeginAnimation(RotateTransform.AngleProperty,
                    new DoubleAnimation(i * 51.4, i * 51.4 + 360.0, TimeSpan.FromSeconds(spinSec))
                    {
                        RepeatBehavior = RepeatBehavior.Forever
                    });

                slot.GlowStop0.BeginAnimation(GradientStop.ColorProperty, null);
                slot.GlowStop1.BeginAnimation(GradientStop.ColorProperty, null);
                slot.GlowStop2.BeginAnimation(GradientStop.ColorProperty, null);
                slot.GlowStop0.Color = Color.FromArgb(glowA0, accent.R, accent.G, accent.B);
                slot.GlowStop1.Color = Color.FromArgb(glowA1, accent.R, accent.G, accent.B);
                slot.GlowStop2.Color = Color.FromArgb(0x00, accent.R, accent.G, accent.B);

                var glowPulse = new ColorAnimationUsingKeyFrames
                {
                    Duration = TimeSpan.FromSeconds(idlePulseSec),
                    BeginTime = TimeSpan.FromSeconds(dist * 0.22),
                    RepeatBehavior = RepeatBehavior.Forever
                };
                glowPulse.KeyFrames.Add(new LinearColorKeyFrame(
                    Color.FromArgb(glowA1, accent.R, accent.G, accent.B),
                    KeyTime.FromTimeSpan(TimeSpan.Zero)));
                glowPulse.KeyFrames.Add(new LinearColorKeyFrame(
                    Color.FromArgb((byte)Math.Min(255, glowA1 + (dist == 0 ? 0x4C : 0x18)), bright.R, bright.G, bright.B),
                    KeyTime.FromTimeSpan(TimeSpan.FromSeconds(idlePulseSec * 0.5))));
                glowPulse.KeyFrames.Add(new LinearColorKeyFrame(
                    Color.FromArgb(glowA1, accent.R, accent.G, accent.B),
                    KeyTime.FromTimeSpan(TimeSpan.FromSeconds(idlePulseSec))));
                slot.GlowStop1.BeginAnimation(GradientStop.ColorProperty, glowPulse);

                if (slot.CenterHalo != null && slot.CenterShadow != null && slot.CenterHaloFill != null)
                {
                    slot.CenterShadow.Color = accent;
                    slot.CenterHaloFill.Color = BlendRgb(accent, Colors.White, 0.45);
                    var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
                    ease.Freeze();
                    slot.CenterHalo.BeginAnimation(UIElement.OpacityProperty,
                        new DoubleAnimation(0.58, 1.0, TimeSpan.FromSeconds(idlePulseSec * 0.5))
                        {
                            AutoReverse = true,
                            RepeatBehavior = RepeatBehavior.Forever,
                            EasingFunction = ease
                        });
                }

                // Sequential white glow relay across visible cards 1 -> 2 -> 3 -> 4 -> 5
                slot.SheenStop.BeginAnimation(GradientStop.ColorProperty, null);
                slot.SheenShift.BeginAnimation(TranslateTransform.XProperty, null);
                if (slot.TravelRim != null) slot.TravelRim.BeginAnimation(UIElement.OpacityProperty, null);

                if (i >= 1 && i <= 5 && i != 3)
                {
                    int k = i - 1;
                    double tStart = k * slotStepSec;
                    double tMid = tStart + slotStepSec * 0.5;
                    double tEnd = tStart + slotStepSec;

                    slot.SheenStop.Color = Color.FromArgb(sheenA, 0xFF, 0xFF, 0xFF);
                    var sheenAnim = new DoubleAnimationUsingKeyFrames
                    {
                        Duration = TimeSpan.FromSeconds(totalPeriod),
                        RepeatBehavior = RepeatBehavior.Forever
                    };
                    sheenAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-0.85, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                    if (tStart > 0.0)
                        sheenAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-0.85, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tStart))));
                    sheenAnim.KeyFrames.Add(new LinearDoubleKeyFrame(1.25, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tEnd))));
                    sheenAnim.KeyFrames.Add(new LinearDoubleKeyFrame(1.25, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(totalPeriod))));
                    slot.SheenShift.BeginAnimation(TranslateTransform.XProperty, sheenAnim);

                    if (slot.TravelRim != null)
                    {
                        var rimAnim = new DoubleAnimationUsingKeyFrames
                        {
                            Duration = TimeSpan.FromSeconds(totalPeriod),
                            RepeatBehavior = RepeatBehavior.Forever
                        };
                        rimAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                        if (tStart > 0.0)
                            rimAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tStart))));
                        rimAnim.KeyFrames.Add(new LinearDoubleKeyFrame(dist == 0 ? 0.92 : 0.72, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tMid))));
                        rimAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tEnd))));
                        if (tEnd < totalPeriod)
                            rimAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(totalPeriod))));
                        slot.TravelRim.BeginAnimation(UIElement.OpacityProperty, rimAnim);
                    }
                }
                else
                {
                    slot.SheenStop.Color = Colors.Transparent;
                    slot.SheenShift.X = -0.85;
                    if (slot.TravelRim != null) slot.TravelRim.Opacity = 0.0;
                }
            }

            // Matching sequential white glow wave sweeping across all 13 mini thumbnails (0 -> 12)
            double miniStepSec = (5.0 * slotStepSec) / MiniCount; // 0.20 s per mini thumbnail
            for (int i = 0; i < _miniSlots.Length; i++)
            {
                var ms = _miniSlots[i];
                if (ms == null) continue;
                int dist = Math.Abs(i - MiniCenter);

                ms.BorderStop0.BeginAnimation(GradientStop.ColorProperty, null);
                ms.BorderStop1.BeginAnimation(GradientStop.ColorProperty, null);
                ms.BorderStop2.BeginAnimation(GradientStop.ColorProperty, null);
                ms.BorderStop0.Color = dist == 0 ? bright : BlendRgb(bright, Color.FromRgb(0xCF, 0xDC, 0xFF), 0.45 + Math.Min(0.45, dist * 0.08));
                ms.BorderStop1.Color = dist == 0 ? accent : BlendRgb(accent, Color.FromRgb(0x8A, 0x9E, 0xD0), 0.50 + Math.Min(0.40, dist * 0.07));
                ms.BorderStop2.Color = dist == 0 ? BlendRgb(accent, deepSlate, 0.40) : Color.FromRgb(0x52, 0x62, 0x8E);

                ms.BorderSpin.BeginAnimation(RotateTransform.AngleProperty,
                    new DoubleAnimation(i * (360.0 / MiniCount), i * (360.0 / MiniCount) + 360.0, TimeSpan.FromSeconds(dist == 0 ? 3.8 : 5.8))
                    {
                        RepeatBehavior = RepeatBehavior.Forever
                    });

                double tStart = i * miniStepSec;
                double tSheenEnd = Math.Min(totalPeriod, tStart + miniStepSec);
                double tRimEnd = Math.Min(totalPeriod, tStart + miniStepSec * 1.45); // soft trailing tail
                double tRimMid = tStart + (tRimEnd - tStart) * 0.45;

                ms.SheenStop.BeginAnimation(GradientStop.ColorProperty, null);
                ms.SheenShift.BeginAnimation(TranslateTransform.XProperty, null);
                ms.SheenStop.Color = Color.FromArgb(0x90, 0xFF, 0xFF, 0xFF);

                var miniSheenAnim = new DoubleAnimationUsingKeyFrames
                {
                    Duration = TimeSpan.FromSeconds(totalPeriod),
                    RepeatBehavior = RepeatBehavior.Forever
                };
                miniSheenAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-0.85, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                if (tStart > 0.0)
                    miniSheenAnim.KeyFrames.Add(new LinearDoubleKeyFrame(-0.85, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tStart))));
                miniSheenAnim.KeyFrames.Add(new LinearDoubleKeyFrame(1.25, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tSheenEnd))));
                if (tSheenEnd < totalPeriod)
                    miniSheenAnim.KeyFrames.Add(new LinearDoubleKeyFrame(1.25, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(totalPeriod))));
                ms.SheenShift.BeginAnimation(TranslateTransform.XProperty, miniSheenAnim);

                if (ms.TravelRim != null)
                {
                    ms.TravelRim.BeginAnimation(UIElement.OpacityProperty, null);
                    var miniRimAnim = new DoubleAnimationUsingKeyFrames
                    {
                        Duration = TimeSpan.FromSeconds(totalPeriod),
                        RepeatBehavior = RepeatBehavior.Forever
                    };
                    miniRimAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                    if (tStart > 0.0)
                        miniRimAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tStart))));
                    miniRimAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.95, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tRimMid))));
                    miniRimAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tRimEnd))));
                    if (tRimEnd < totalPeriod)
                        miniRimAnim.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(totalPeriod))));
                    ms.TravelRim.BeginAnimation(UIElement.OpacityProperty, miniRimAnim);
                }
            }
        }

        public static readonly string configName = System.IO.Path.Combine(execPath, "WaccaCircleLauncher.json");
        private static readonly string gamesPath = System.IO.Path.Combine(execPath, "Games");
        private static readonly string waccaPath = System.IO.Path.Combine(execPath, "Wacca");

        private static readonly string[] imageExtensions =
            { ".bmp", ".png", ".jpg", ".jpeg", ".gif", ".ico", ".tif", ".tiff" };
        private static readonly string[] gameExtensions =
            { ".bat", ".exe", ".vbs", ".ahk", ".lnk" };

        // ---- état public compatible avec WaccaCircle.cs -------------------
        public static int current = 0;
        public static List<int> wheelAppNumber = new List<int>();

        private sealed class CatalogItem
        {
            public string FileKey;
            public string ExePath;
            public string ImagePath;
            public string Title;
            public string Description;
            public int AppNumber;
            public string Version;
            public string GroupId;
            public BitmapSource Thumbnail;
        }
        private const int MiniCount = 13;
        private const int MiniCenter = 6; // indices 0..12, offset = i - 6 (-6..+6)
        private static readonly double[] MiniSizes = { 26, 28, 30, 34, 38, 44, 54, 44, 38, 34, 30, 28, 26 };
        private static readonly double[] MiniXs = { 246, 278, 313, 351, 394, 442, 500, 558, 606, 649, 687, 722, 754 };
        private static readonly double[] MiniYs = { 352, 343, 335, 327, 321, 316, 314, 316, 321, 327, 335, 343, 352 };
        private static readonly double[] MiniOps = { 0.40, 0.50, 0.60, 0.72, 0.84, 0.94, 1.00, 0.94, 0.84, 0.72, 0.60, 0.50, 0.40 };

        private sealed class WheelSlot
        {
            public Border CenterHalo;
            public SolidColorBrush CenterHaloFill;
            public DropShadowEffect CenterShadow;
            public Border TravelRim;
            public Border Root;
            public Border OuterBorder;
            public Image Img;
            public TranslateTransform Translate;
            public ScaleTransform Scale;
            public GradientStop BorderStop0;
            public GradientStop BorderStop1;
            public GradientStop BorderStop2;
            public RotateTransform BorderSpin;
            public GradientStop GlowStop0;
            public GradientStop GlowStop1;
            public GradientStop GlowStop2;
            public GradientStop SheenStop;
            public TranslateTransform SheenShift;
        }

        private sealed class MiniSlot
        {
            public Border Frame;
            public Border TravelRim;
            public Image Img;
            public TranslateTransform Translate;
            public ScaleTransform Scale;
            public double BaseX;
            public double BaseY;
            public double BaseSize;
            public GradientStop BorderStop0;
            public GradientStop BorderStop1;
            public GradientStop BorderStop2;
            public RotateTransform BorderSpin;
            public GradientStop SheenStop;
            public TranslateTransform SheenShift;
        }

        private readonly WheelSlot[] _slots = new WheelSlot[7];
        private readonly MiniSlot[] _miniSlots = new MiniSlot[MiniCount];

        private readonly List<CatalogItem> _catalog = new List<CatalogItem>();

        // ÉTAPE 1 (fix layout) : les cartes latérales étaient trop larges (~205 px) et
        // entraient en collision avec les onglets teal « Version -/+ ». Rééquilibrage strict
        // autour de WheelCenterY : Slot3=216 px centré (x 392..608), Slot2/4=147 px (x 202..350
        // et 650..798), Slot1/5=91 px en retrait derrière le pourtour. Les centres sont écartés
        // (276 / 724) pour laisser un espace net avec les onglets Version (x≈94 / 906).
        private static readonly double[] SlotX = { -160, 148, 276, 500, 724, 852, 1160 };
        private static readonly double[] SlotScale = { 0.42, 0.42, 0.68, 1.00, 0.68, 0.42, 0.42 };
        private static readonly double[] SlotOpacity = { 0.0, 0.46, 0.92, 1.00, 0.92, 0.46, 0.0 };
        private static readonly int[] SlotZ = { 1, 5, 15, 30, 15, 5, 1 };
        private const double BaseThumbSize = 216.0;
        private const double WheelY = 478.0;

        private Grid _mainGrid;
        private Canvas _sceneCanvas;
        private WaccaBackground _background;
        private Canvas _wheelClipLayer;
        private Canvas _miniLayer;
        private Canvas _thumbLayer;
        private Border _emptyOverlay;
        private TextBlock _emptyText;

        private Border _switchButton;
        // Conservé pour compatibilité ; la nouvelle tab lisible cherche son TextBlock à la volée.
#pragma warning disable CS0414
        private TextBlock _switchText;
#pragma warning restore CS0414
        private bool _isWaccaMode = false;

        private Border _leftPlateAccent, _centerPlateAccent, _rightPlateAccent;
        private TextBlock _leftTitle, _leftDesc;
        private TextBlock _centerTitle, _centerDesc;
        private TextBlock _rightTitle, _rightDesc;
        private SolidColorBrush _titleBrush;
        private SolidColorBrush _descBrush;

        private MediaElement _bgm;
        private SoundPlayer _rotatePlayer;

        // STEP 3 : horloge de pulsation ambiante partagée. La frontière verte citron de la
        // carte centrale pulse #8ACD0D <-> #90FF18 ; les pads de l'ÉTAPE 4 s'y synchronisent
        // en enregistrant leur SolidColorBrush via RegisterPulseBrush(...).
        // Chaque pinceau pulse vers SA propre couleur de crête (défaut : crête partagée
        // #90FF18 pour la frontière citron de la carte centrale et les pads STEP 4).
        // STEP 3 : horloge de pulsation ambiante partagée (une seule Storyboard active).
        // Chaque pinceau conserve sa BaseColor d'origine pour éviter toute dérive quand
        // l'horloge est reconstruite, et pulse vers SA propre PeakColor.
        private sealed class PulseEntry
        {
            public SolidColorBrush Brush;
            public Color BaseColor;
            public Color PeakColor;
        }

        private readonly List<PulseEntry> _pulseEntries = new List<PulseEntry>();
        private Storyboard _pulseClock;
        private const double PulsePeriodSeconds = 2.4;

        // Crête ambiante par défaut (bordure citron de la carte centrale).
        private static readonly Color DefaultPulsePeak = Color.FromRgb(0x90, 0xFF, 0x18);

        // Références du pad « 決定 » pour déclencher le flash aussi via la touche Entrée.
        private Border _launchHitbox;
        private ScaleTransform _confirmScale;
        private SolidColorBrush _confirmFlashBrush;
        private static readonly Color ConfirmPeakColor = Color.FromRgb(0xFF, 0x52, 0xD4);

        private void RegisterPulseBrush(SolidColorBrush brush, Color peak)
        {
            if (brush == null || brush.IsFrozen) return;
            _pulseEntries.Add(new PulseEntry
            {
                Brush = brush,
                BaseColor = brush.Color,
                PeakColor = peak
            });
        }

        private SolidColorBrush MakePulseBrush(Color baseColor)
        {
            return MakePulseBrush(baseColor, DefaultPulsePeak);
        }

        private SolidColorBrush MakePulseBrush(Color baseColor, Color peakColor)
        {
            var b = new SolidColorBrush(baseColor);
            RegisterPulseBrush(b, peakColor);
            return b;
        }
        private sealed class RimWaveTarget
        {
            public Image SweepImg;
            public System.Windows.Shapes.Path HaloPath;
            public System.Windows.Shapes.Path PulseFill;
            public double MidDeg;
        }

        private const double RimWavePeriodSec = 4.8; // set to 8.0 for the exact original 0.6s bottom-tab cadence
        private const double RimWaveStartDeg = 117.0; // LeftArrow midpoint (t = 0)
        private readonly List<RimWaveTarget> _rimWaveTargets = new List<RimWaveTarget>();
        private BitmapSource _rimSweepBmp;
        private Storyboard _rimWaveClock;

        private static double Wrap360(double deg)
        {
            double r = deg % 360.0;
            return r < 0.0 ? r + 360.0 : r;
        }

        private BitmapSource GetRimSweepBitmap()
        {
            if (_rimSweepBmp != null) return _rimSweepBmp;

            const int size = 500;
            const double half = size * 0.5;
            const double scale = size / 1000.0;
            const double rIn = 396.0 * scale;   // covers Confirm (400) and all other tabs (402..442)
            const double rOut = 448.0 * scale;
            const double bandHalfDeg = 32.0;    // 64 deg smooth curved beam
            const byte peakAlpha = 0x98;

            var pixels = new byte[size * size * 4];
            for (int y = 0; y < size; y++)
            {
                double dy = (y + 0.5) - half;
                for (int x = 0; x < size; x++)
                {
                    double dx = (x + 0.5) - half;
                    double r = Math.Sqrt(dx * dx + dy * dy);
                    if (r < rIn || r > rOut) continue;

                    double angDeg = Math.Atan2(dy, dx) * 180.0 / Math.PI;
                    double diff = Math.Abs(((angDeg - RimWaveStartDeg + 540.0) % 360.0) - 180.0);
                    if (diff >= bandHalfDeg) continue;

                    double t = 0.5 * (1.0 + Math.Cos(Math.PI * diff / bandHalfDeg));
                    byte a = (byte)Math.Round(peakAlpha * t * t);
                    int idx = (y * size + x) * 4;
                    pixels[idx] = a;     // Pbgra32 premultiplied white
                    pixels[idx + 1] = a;
                    pixels[idx + 2] = a;
                    pixels[idx + 3] = a;
                }
            }

            var bmp = BitmapSource.Create(size, size, 96, 96, PixelFormats.Pbgra32, null, pixels, size * 4);
            bmp.Freeze();
            _rimSweepBmp = bmp;
            return bmp;
        }

        private static DoubleAnimationUsingKeyFrames BuildRimPulseAnim(double minOp, double maxOp, double midDeg)
        {
            double distCcw = Wrap360(RimWaveStartDeg - midDeg);
            double tPeak = (distCcw / 360.0) * RimWavePeriodSec;
            const int steps = 24;

            var anim = new DoubleAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromSeconds(RimWavePeriodSec),
                RepeatBehavior = RepeatBehavior.Forever
            };
            for (int k = 0; k <= steps; k++)
            {
                double t = (RimWavePeriodSec * k) / steps;
                double d = Math.Abs(t - tPeak);
                if (d > RimWavePeriodSec - d) d = RimWavePeriodSec - d;
                double wave = Math.Pow(0.5 * (1.0 + Math.Cos(2.0 * Math.PI * d / RimWavePeriodSec)), 2.2);
                anim.KeyFrames.Add(new LinearDoubleKeyFrame(
                    minOp + (maxOp - minOp) * wave,
                    KeyTime.FromTimeSpan(TimeSpan.FromSeconds(t))));
            }
            return anim;
        }

        private void StartRimWaveClock()
        {
            if (_rimWaveClock != null)
            {
                _rimWaveClock.Stop();
                _rimWaveClock = null;
            }
            if (_rimWaveTargets.Count == 0) return;

            var clock = new Storyboard
            {
                Duration = TimeSpan.FromSeconds(RimWavePeriodSec),
                RepeatBehavior = RepeatBehavior.Forever
            };

            foreach (var target in _rimWaveTargets)
            {
                var rotAnim = new DoubleAnimation(0.0, -360.0, TimeSpan.FromSeconds(RimWavePeriodSec))
                {
                    RepeatBehavior = RepeatBehavior.Forever
                };
                Storyboard.SetTarget(rotAnim, target.SweepImg);
                Storyboard.SetTargetProperty(rotAnim, new PropertyPath("(UIElement.RenderTransform).(RotateTransform.Angle)"));
                clock.Children.Add(rotAnim);

                var haloAnim = BuildRimPulseAnim(0.25, 0.90, target.MidDeg);
                Storyboard.SetTarget(haloAnim, target.HaloPath);
                Storyboard.SetTargetProperty(haloAnim, new PropertyPath(UIElement.OpacityProperty));
                clock.Children.Add(haloAnim);

                var fillAnim = BuildRimPulseAnim(0.08, 0.78, target.MidDeg);
                Storyboard.SetTarget(fillAnim, target.PulseFill);
                Storyboard.SetTargetProperty(fillAnim, new PropertyPath(UIElement.OpacityProperty));
                clock.Children.Add(fillAnim);
            }

            _rimWaveClock = clock;
            _rimWaveClock.Begin();
        }

        private void StartPulseClock()
        {
            if (_pulseClock != null)
            {
                _pulseClock.Stop();
                _pulseClock = null;
            }
            if (_pulseEntries.Count == 0) return;

            var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
            ease.Freeze();

            var clock = new Storyboard
            {
                Duration = TimeSpan.FromSeconds(PulsePeriodSeconds),
                RepeatBehavior = RepeatBehavior.Forever
            };
            foreach (var entry in _pulseEntries)
            {
                var a = new ColorAnimationUsingKeyFrames
                {
                    Duration = TimeSpan.FromSeconds(PulsePeriodSeconds),
                    RepeatBehavior = RepeatBehavior.Forever
                };
                a.KeyFrames.Add(new EasingColorKeyFrame(entry.BaseColor, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.0)), ease));
                a.KeyFrames.Add(new EasingColorKeyFrame(entry.PeakColor, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(PulsePeriodSeconds * 0.5)), ease));
                a.KeyFrames.Add(new EasingColorKeyFrame(entry.BaseColor, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(PulsePeriodSeconds)), ease));
                Storyboard.SetTarget(a, entry.Brush);
                Storyboard.SetTargetProperty(a, new PropertyPath(SolidColorBrush.ColorProperty));
                clock.Children.Add(a);
            }
            _pulseClock = clock;
            _pulseClock.Begin();
        }


        private static void AnimateBrushColor(SolidColorBrush brush, Color to, int ms)
        {
            if (brush == null || brush.IsFrozen) return;
            var a = new ColorAnimation(to, TimeSpan.FromMilliseconds(Math.Max(1, ms)))
            {
                FillBehavior = FillBehavior.HoldEnd
            };
            brush.BeginAnimation(SolidColorBrush.ColorProperty, a);
        }

        private static void AnimateScaleTo(ScaleTransform st, double to, int ms)
        {
            if (st == null) return;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            ease.Freeze();
            var ax = new DoubleAnimation(to, TimeSpan.FromMilliseconds(Math.Max(1, ms)))
            {
                EasingFunction = ease,
                FillBehavior = FillBehavior.HoldEnd
            };
            var ay = new DoubleAnimation(to, TimeSpan.FromMilliseconds(Math.Max(1, ms)))
            {
                EasingFunction = ease,
                FillBehavior = FillBehavior.HoldEnd
            };
            st.BeginAnimation(ScaleTransform.ScaleXProperty, ax);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, ay);
        }

        private static void TriggerOverlayFlash(SolidColorBrush flashBrush, Color peakColor, int upMs = 50, int downMs = 210)
        {
            if (flashBrush == null || flashBrush.IsFrozen) return;
            Color clear = Color.FromArgb(0x00, peakColor.R, peakColor.G, peakColor.B);
            var kf = new ColorAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
            kf.KeyFrames.Add(new LinearColorKeyFrame(clear, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(0))));
            kf.KeyFrames.Add(new LinearColorKeyFrame(peakColor, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(upMs))));
            kf.KeyFrames.Add(new LinearColorKeyFrame(clear, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(upMs + downMs))));
            flashBrush.BeginAnimation(SolidColorBrush.ColorProperty, kf);
        }

        private static void AttachInteractiveFeedback(
            FrameworkElement hit,
            ScaleTransform scale,
            SolidColorBrush hoverBrush,
            Color hoverColor,
            SolidColorBrush flashBrush,
            Color flashColor,
            double hoverScale = 1.05,
            double pressScale = 0.94)
        {
            if (hit == null) return;
            Color hoverClear = Color.FromArgb(0x00, hoverColor.R, hoverColor.G, hoverColor.B);
            bool hovered = false;

            hit.MouseEnter += (s, e) =>
            {
                hovered = true;
                AnimateBrushColor(hoverBrush, hoverColor, 90);
                AnimateScaleTo(scale, hoverScale, 110);
            };
            hit.MouseLeave += (s, e) =>
            {
                hovered = false;
                AnimateBrushColor(hoverBrush, hoverClear, 140);
                AnimateScaleTo(scale, 1.0, 140);
            };
            hit.MouseLeftButtonDown += (s, e) =>
            {
                AnimateBrushColor(hoverBrush, hoverColor, 45);
                AnimateScaleTo(scale, pressScale, 60);
            };
            hit.MouseLeftButtonUp += (s, e) =>
            {
                TriggerOverlayFlash(flashBrush, flashColor);
                AnimateScaleTo(scale, hovered ? hoverScale : 1.0, 140);
                AnimateBrushColor(hoverBrush, hovered ? hoverColor : hoverClear, 120);
            };
            hit.TouchDown += (s, e) =>
            {
                AnimateBrushColor(hoverBrush, hoverColor, 45);
                AnimateScaleTo(scale, pressScale, 60);
            };
            hit.TouchLeave += (s, e) =>
            {
                AnimateBrushColor(hoverBrush, hoverClear, 140);
                AnimateScaleTo(scale, 1.0, 140);
            };
            hit.TouchUp += (s, e) =>
            {
                TriggerOverlayFlash(flashBrush, flashColor);
                AnimateScaleTo(scale, 1.0, 140);
                AnimateBrushColor(hoverBrush, hoverClear, 120);
            };
        }

        private void TriggerConfirmFlash()
        {
            TriggerOverlayFlash(_confirmFlashBrush, Color.FromArgb(0xC8, 0xFF, 0x80, 0xE6), 45, 220);
            if (_confirmScale != null)
            {
                var kf = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
                kf.KeyFrames.Add(new LinearDoubleKeyFrame(0.94, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(0))));
                kf.KeyFrames.Add(new LinearDoubleKeyFrame(1.06, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(90))));
                kf.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200))));
                _confirmScale.BeginAnimation(ScaleTransform.ScaleXProperty, kf);
                _confirmScale.BeginAnimation(ScaleTransform.ScaleYProperty, kf);
            }
        }
        private bool _hasRotateSound = false;
        private bool _isClosing = false;
        private bool _isRotating = false;
        private int _catalogIndex = 0;
        private WaccaSortOverlay _sortOverlay;

        private static readonly Color GamesAccent = Color.FromRgb(0xB8, 0xFF, 0x26);
        private static readonly Color WaccaAccent = Color.FromRgb(0xFF, 0x2D, 0x8F);
        private static readonly Color CyanAccent = Color.FromRgb(0x23, 0xC4, 0xE0);
        private Color CurrentGlowColor => _isWaccaMode
    ? ParamStoredInRam.ParseHexColor(ParamStoredInRam.WaccaGlowHex, ParamStoredInRam.DefaultWaccaGlow)
    : ParamStoredInRam.ParseHexColor(ParamStoredInRam.GamesGlowHex, ParamStoredInRam.DefaultGamesGlow);

        private Color CurrentAccentColor => _isWaccaMode
            ? ParamStoredInRam.ParseHexColor(ParamStoredInRam.WaccaAccentHex, ParamStoredInRam.DefaultWaccaAccent)
            : ParamStoredInRam.ParseHexColor(ParamStoredInRam.GamesAccentHex, ParamStoredInRam.DefaultGamesAccent);

        private Color CurrentFooterColor => _isWaccaMode
            ? ParamStoredInRam.ParseHexColor(ParamStoredInRam.WaccaFooterHex, ParamStoredInRam.DefaultWaccaFooter)
            : ParamStoredInRam.ParseHexColor(ParamStoredInRam.GamesFooterHex, ParamStoredInRam.DefaultGamesFooter);

        private readonly List<Ellipse> _connectorDots = new List<Ellipse>();
        private PulseEntry _centerPlatePulseEntry;

        public bool IsWaccaMode { get { return _isWaccaMode; } }
        public string CurrentFolderName { get { return _isWaccaMode ? "Wacca" : "Games"; } }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            double screenW = SystemParameters.PrimaryScreenWidth;
            double screenH = SystemParameters.PrimaryScreenHeight;
            if (screenW > screenH)
            {
                double size = Math.Min(screenW, screenH);
                Width = size;
                Height = size;
                Left = (screenW - size) / 2.0;
                Top = (screenH - size) / 2.0;
            }
            else
            {
                Width = Math.Min(1080, screenW);
                Height = Math.Min(1600, screenH);
                Left = (screenW - Width) / 2.0;
                Top = Math.Max(0, (screenH - Height) / 2.0);
            }
        }

        public MainWindow()
        {
            Title = "WaccaCircleLauncher";
            WindowStartupLocation = WindowStartupLocation.Manual;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            Background = Brushes.Black;

            // Let the (non-UI) WaccaCircle input loops reach this window's dispatcher.
            WaccaUi.Attach(this);

            LoadConfig();
            _titleBrush = FreezeBrush(Colors.White);
            _descBrush = FreezeBrush(Color.FromRgb(0x70, 0xD8, 0xFF));
            InitRotateSound();
            BuildScene();
            BuildBGM();

            Loaded += (s, e) =>
            {
                LoadFolder(ParamStoredInRam.IsWaccaMode);
                if (_bgm != null && _bgm.Source != null)
                    _bgm.Play();
            };

            Closing += (s, e) =>
            {
                if (_background != null)
                    _background.Stop();
            };
        }
        public static void SaveConfig()
        {
            try
            {
                var data = new LauncherConfigJson
                {
                    Games = new Dictionary<string, GameEntry>(ParamStoredInRam.GamesEntries, StringComparer.OrdinalIgnoreCase),
                    Wacca = new Dictionary<string, GameEntry>(ParamStoredInRam.WaccaEntries, StringComparer.OrdinalIgnoreCase),
                    FontFamily = string.IsNullOrWhiteSpace(ParamStoredInRam.FontFamily) ? "Arial" : ParamStoredInRam.FontFamily,
                    WaccaReversePath = ParamStoredInRam.WaccaReversePath,
                    SortMode = string.IsNullOrWhiteSpace(ParamStoredInRam.SortMode) ? "default" : ParamStoredInRam.SortMode,
                    IsWaccaMode = ParamStoredInRam.IsWaccaMode,
                    WaccaGlow = ParamStoredInRam.NormalizeHexColor(ParamStoredInRam.WaccaGlowHex, ParamStoredInRam.DefaultWaccaGlow),
                    WaccaAccent = ParamStoredInRam.NormalizeHexColor(ParamStoredInRam.WaccaAccentHex, ParamStoredInRam.DefaultWaccaAccent),
                    WaccaFooter = ParamStoredInRam.NormalizeHexColor(ParamStoredInRam.WaccaFooterHex, ParamStoredInRam.DefaultWaccaFooter),
                    GamesGlow = ParamStoredInRam.NormalizeHexColor(ParamStoredInRam.GamesGlowHex, ParamStoredInRam.DefaultGamesGlow),
                    GamesAccent = ParamStoredInRam.NormalizeHexColor(ParamStoredInRam.GamesAccentHex, ParamStoredInRam.DefaultGamesAccent),
                    GamesFooter = ParamStoredInRam.NormalizeHexColor(ParamStoredInRam.GamesFooterHex, ParamStoredInRam.DefaultGamesFooter)
                };
                File.WriteAllText(configName, JsonConvert.SerializeObject(data, Formatting.Indented));
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur sauvegarde config : " + ex.Message);
            }
        }

        public static void LoadConfig()
        {
            if (!File.Exists(configName))
            {
                SaveConfig();
                return;
            }
            try
            {
                var data = JsonConvert.DeserializeObject<LauncherConfigJson>(File.ReadAllText(configName));
                if (data == null)
                {
                    SaveConfig();
                    return;
                }
                bool missingColors =
                    string.IsNullOrWhiteSpace(data.WaccaGlow) ||
                    string.IsNullOrWhiteSpace(data.WaccaAccent) ||
                    string.IsNullOrWhiteSpace(data.WaccaFooter) ||
                    string.IsNullOrWhiteSpace(data.GamesGlow) ||
                    string.IsNullOrWhiteSpace(data.GamesAccent) ||
                    string.IsNullOrWhiteSpace(data.GamesFooter);

                ParamStoredInRam.FontFamily = string.IsNullOrWhiteSpace(data.FontFamily) ? "Arial" : data.FontFamily;
                ParamStoredInRam.WaccaReversePath = data.WaccaReversePath;
                ParamStoredInRam.SortMode = ParamStoredInRam.NormalizeSortMode(data.SortMode);
                ParamStoredInRam.IsWaccaMode = data.IsWaccaMode;
                ParamStoredInRam.WaccaGlowHex = ParamStoredInRam.NormalizeHexColor(data.WaccaGlow, ParamStoredInRam.DefaultWaccaGlow);
                ParamStoredInRam.WaccaAccentHex = ParamStoredInRam.NormalizeHexColor(data.WaccaAccent, ParamStoredInRam.DefaultWaccaAccent);
                ParamStoredInRam.WaccaFooterHex = ParamStoredInRam.NormalizeHexColor(data.WaccaFooter, ParamStoredInRam.DefaultWaccaFooter);
                ParamStoredInRam.GamesGlowHex = ParamStoredInRam.NormalizeHexColor(data.GamesGlow, ParamStoredInRam.DefaultGamesGlow);
                ParamStoredInRam.GamesAccentHex = ParamStoredInRam.NormalizeHexColor(data.GamesAccent, ParamStoredInRam.DefaultGamesAccent);
                ParamStoredInRam.GamesFooterHex = ParamStoredInRam.NormalizeHexColor(data.GamesFooter, ParamStoredInRam.DefaultGamesFooter);
                ParamStoredInRam.GamesEntries = data.Games != null
                    ? new Dictionary<string, GameEntry>(data.Games, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);
                ParamStoredInRam.WaccaEntries = data.Wacca != null
                    ? new Dictionary<string, GameEntry>(data.Wacca, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);

                if (missingColors) SaveConfig();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Échec lecture config : " + ex.Message);
                SaveConfig();
            }
        }

        private void BuildScene()
        {
            _mainGrid = new Grid { Background = Brushes.Black };
            Content = _mainGrid;

            _sceneCanvas = new Canvas
            {
                Width = WaccaBackground.DesignW,
                Height = WaccaBackground.DesignH,
                Background = Brushes.Transparent
            };

            var box = new Viewbox
            {
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = _sceneCanvas
            };
            _mainGrid.Children.Add(box);

            _background = new WaccaBackground();
            _background.SetArrowsVisible(false); // keeps any cardinal arrows in WaccaBackground.cs hidden
            Panel.SetZIndex(_background, 0);
            _sceneCanvas.Children.Add(_background);

            _wheelClipLayer = new Canvas { Width = WaccaBackground.DesignW, Height = WaccaBackground.DesignH };
            var innerClip = new EllipseGeometry(
                new Point(WaccaBackground.CenterX, WaccaBackground.CenterY),
                WaccaBackground.InnerClipRadius - 1.0,
                WaccaBackground.InnerClipRadius - 1.0);
            innerClip.Freeze();
            _wheelClipLayer.Clip = innerClip;
            Panel.SetZIndex(_wheelClipLayer, 20);
            _sceneCanvas.Children.Add(_wheelClipLayer);

            _miniLayer = new Canvas { Width = WaccaBackground.DesignW, Height = WaccaBackground.DesignH };
            _thumbLayer = new Canvas { Width = WaccaBackground.DesignW, Height = WaccaBackground.DesignH };
            _wheelClipLayer.Children.Add(_miniLayer);
            _wheelClipLayer.Children.Add(_thumbLayer);

            BuildConnectorStems(); // before BuildMiniStrip() so stems/dots render behind the mini frames
            BuildMiniStrip();
            BuildMainWheelSlots();
            BuildNameplates();
            BuildBottomRimButtons();
            BuildSwitchButton();
            BuildSettingsTab();
            BuildVersionTabs();
            BuildRetourTab();
            BuildTrierTab();
            BuildSettingsModeBadge();
            BuildEmptyOverlay();
            StartPulseClock();
            StartRimWaveClock();
        }

        // ==================================================================
        // STEP 7.3 — Indicateur de mode d'entrée du sous-menu Réglages
        // (IO4 / flèches SharpDX  vs  bague capacitive LilyConsole) +
        // synchronisation best-effort des LED matérielles LilyConsole.
        // ==================================================================
        private Border _settingsModeHost;
        private TextBlock _settingsModeBadge;
        private bool _lilyRingActive;

        /// <summary>
        /// Pastille discrète (haut du disque, sous l'arche) affichée uniquement quand le
        /// sous-menu Réglages est ouvert. Elle indique clairement la source de pilotage
        /// active : "BAGUE LILYCONSOLE" (anneau capacitif) ou "IO4 · FLÈCHES" (SharpDX).
        /// </summary>
        private void BuildSettingsModeBadge()
        {
            _settingsModeBadge = new TextBlock
            {
                FontFamily = new FontFamily(string.IsNullOrWhiteSpace(ParamStoredInRam.FontFamily) ? "Arial" : ParamStoredInRam.FontFamily),
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                TextAlignment = TextAlignment.Center,
                Text = "IO4 · FLÈCHES"
            };

            _settingsModeHost = new Border
            {
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(18, 6, 18, 6),
                Background = new SolidColorBrush(Color.FromArgb(0xB0, 0x11, 0x07, 0x2A)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0xE0, 0xFF, 0x1E, 0x3C)),
                BorderThickness = new Thickness(2),
                Child = _settingsModeBadge,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };
            var badgeHost = new Grid { Width = WaccaBackground.DesignW, IsHitTestVisible = false };
            _settingsModeHost.HorizontalAlignment = HorizontalAlignment.Center;
            badgeHost.Children.Add(_settingsModeHost);
            Place(badgeHost, 0, 204);
            Panel.SetZIndex(badgeHost, 550);
            _sceneCanvas.Children.Add(badgeHost);

        }

        /// <summary>
        /// Bascule l'affichage du mode de pilotage du sous-menu Réglages et pousse l'état
        /// LED correspondant sur la bague LilyConsole (best-effort, jamais bloquant).
        /// </summary>
        public void SetSettingsInputMode(bool lilyRing)
        {
            _lilyRingActive = lilyRing;
            if (_settingsModeBadge == null) return;
            _settingsModeBadge.Text = lilyRing ? "BAGUE LILYCONSOLE" : "IO4 · FLÈCHES";
            Color accent = lilyRing ? Color.FromRgb(0x4B, 0xC8, 0xD3) : Color.FromRgb(0xFF, 0x1E, 0x3C);
            var bb = _settingsModeHost.BorderBrush as SolidColorBrush;
            if (bb != null && !bb.IsFrozen) bb.Color = accent;
            SyncHardwareLed(true);
        }

        /// <summary>Affiche / masque la pastille de mode (et éteint la LED en fermant).</summary>
        public void ShowSettingsModeBadge(bool visible)
        {
            if (_settingsModeHost != null)
                _settingsModeHost.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            SyncHardwareLed(visible);
        }

        /// <summary>Hook appelé par WaccaCircle.cs quand l'anneau capacitif pilote le menu.</summary>
        public void NotifyRingInput() { SetSettingsInputMode(true); }

        /// <summary>Hook appelé par WaccaCircle.cs quand les flèches IO4 pilotent le menu.</summary>
        public void NotifyArrowInput() { SetSettingsInputMode(false); }

        /// <summary>
        /// Meilleur effort : allume/éteint une LED d'état de la bague LilyConsole pour
        /// refléter l'ouverture du sous-menu Réglages. Réflexion + try/catch pour que le
        /// launcher ne dépende jamais fortement du type matériel (réf conditionnelle csproj).
        /// </summary>
        private void SyncHardwareLed(bool active)
        {
            try
            {
                Type t = Type.GetType("LilyConsole.LightController, LilyConsole");
                if (t == null) return;
                object ctl = t.GetProperty("Instance",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetValue(null);
                if (ctl == null) return;
                string method = active ? "SetColorIntensity" : "LightReset";
                System.Reflection.MethodInfo mi = t.GetMethod(method, new[] { typeof(int), typeof(int) })
                                ?? t.GetMethod(method, new[] { typeof(int) });
                if (mi == null) return;
                if (mi.GetParameters().Length == 2) mi.Invoke(ctl, new object[] { 0, active ? 255 : 0 });
                else mi.Invoke(ctl, new object[] { 0 });
            }
            catch { /* matériel absent : ignoré */ }
        }

        /// <summary>
        /// Étape 7.3 : allume le segment de l'anneau LilyConsole correspondant à l'option
        /// actuellement surlignée dans le sous-menu Réglages (synchronisation on-screen / LED).
        /// Réflexion + try/catch : aucun effet si le matériel LilyConsole est absent.
        /// </summary>
        private void SyncRingLedForSelection(int index)
        {
            try
            {
                Type t = Type.GetType("LilyConsole.LightController, LilyConsole");
                if (t == null) return;
                object ctl = t.GetProperty("Instance",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.GetValue(null);
                if (ctl == null) return;

                // 12 segments physiques ; on mappe l'index d'option sur un segment.
                int segment = ((index % 12) + 12) % 12;

                Type colorType = Type.GetType("LilyConsole.LightColor, LilyConsole");
                if (colorType == null) return;
                object lit = Activator.CreateInstance(colorType, new object[] { (byte)0xFF, (byte)0x1E, (byte)0x3C });
                object off = Activator.CreateInstance(colorType, new object[] { (byte)0, (byte)0, (byte)0 });
                System.Reflection.MethodInfo setSeg = t.GetMethod("SetSegmentColor",
                    new[] { typeof(int), typeof(int), colorType });
                if (setSeg == null) return;

                for (int i = 0; i < 12; i++)
                    setSeg.Invoke(ctl, new object[] { 0, i, i == segment ? lit : off });

                System.Reflection.MethodInfo send = t.GetMethod("Send", Type.EmptyTypes);
                send?.Invoke(ctl, null);
            }
            catch { /* matériel absent : ignoré */ }
        }
        private void BuildMiniStrip()
        {
            for (int i = 0; i < MiniCount; i++)
            {
                int offset = i - MiniCenter;
                double s = MiniSizes[i];
                bool isCenter = (offset == 0);

                var img = new Image { Stretch = Stretch.Uniform, SnapsToDevicePixels = true };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);

                // Sweeping diagonal white glint clipped inside each mini box
                var sheenShift = new TranslateTransform(-0.85, 0);
                var sheenStop = new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.5);
                var sheenBrush = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 0.45),
                    RelativeTransform = sheenShift
                };
                sheenBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.0));
                sheenBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.30));
                sheenBrush.GradientStops.Add(sheenStop);
                sheenBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.70));
                sheenBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1.0));

                var sheenOverlay = new Border
                {
                    Background = sheenBrush,
                    IsHitTestVisible = false
                };

                // Traveling white rim pulse overlaid on top of the mini frame border
                var travelRim = new Border
                {
                    Margin = new Thickness(isCenter ? -3.0 : -1.5),
                    CornerRadius = new CornerRadius(3),
                    BorderThickness = new Thickness(isCenter ? 3.0 : 2.0),
                    BorderBrush = FreezeBrush(Colors.White),
                    Opacity = 0.0,
                    IsHitTestVisible = false
                };

                var innerGrid = new Grid();
                innerGrid.Children.Add(img);
                innerGrid.Children.Add(sheenOverlay);
                innerGrid.Children.Add(travelRim);

                var miniTranslate = new TranslateTransform(0, 0);
                var miniScale = new ScaleTransform(1.0, 1.0);

                var borderStop0 = new GradientStop(isCenter ? GamesAccent : Color.FromRgb(0xCF, 0xDC, 0xFF), 0.0);
                var borderStop1 = new GradientStop(isCenter ? GamesAccent : Color.FromRgb(0x8A, 0x9E, 0xD0), 0.5);
                var borderStop2 = new GradientStop(isCenter ? Color.FromRgb(0x28, 0x30, 0x50) : Color.FromRgb(0x52, 0x62, 0x8E), 1.0);
                var borderSpin = new RotateTransform(i * (360.0 / MiniCount), 0.5, 0.5);
                var borderGrad = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    RelativeTransform = borderSpin
                };
                borderGrad.GradientStops.Add(borderStop0);
                borderGrad.GradientStops.Add(borderStop1);
                borderGrad.GradientStops.Add(borderStop2);

                var frame = new Border
                {
                    Width = s,
                    Height = s,
                    CornerRadius = new CornerRadius(3),
                    Background = FreezeBrush(Color.FromRgb(0x10, 0x10, 0x26)),
                    BorderThickness = new Thickness(isCenter ? 3.0 : 1.5),
                    BorderBrush = borderGrad,
                    Opacity = MiniOps[i],
                    Child = innerGrid,
                    Cursor = Cursors.Hand,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = miniScale
                };
                Place(frame, MiniXs[i] - s / 2.0, MiniYs[i] - s / 2.0);
                Panel.SetZIndex(frame, isCenter ? 10 : (MiniCenter + 1 - Math.Abs(offset)));

                int captured = offset;
                frame.MouseLeftButtonUp += (s2, e2) =>
                {
                    if (_catalog.Count == 0) return;
                    if (captured == 0) Launch();
                    else RotateWheel(captured);
                };

                _miniLayer.Children.Add(frame);
                _miniSlots[i] = new MiniSlot
                {
                    Frame = frame,
                    TravelRim = travelRim,
                    Img = img,
                    Translate = miniTranslate,
                    Scale = miniScale,
                    BaseX = MiniXs[i] - s / 2.0,
                    BaseY = MiniYs[i] - s / 2.0,
                    BaseSize = s,
                    BorderStop0 = borderStop0,
                    BorderStop1 = borderStop1,
                    BorderStop2 = borderStop2,
                    BorderSpin = borderSpin,
                    SheenStop = sheenStop,
                    SheenShift = sheenShift
                };
            }
        }
        /// <summary>Échelle cible d'une vignette du mini-bandeau (courbe identique à la grande roue).</summary>
        private static double MiniScaleAt(int i) => 1.0;


        /// <summary>Opacité cible d'une vignette du mini-bandeau.</summary>
        private static double MiniOpacityAt(int i)
        {
            return MiniOps[Math.Max(0, Math.Min(MiniCount - 1, i))];
        }

        /// <summary>
        /// STEP 3 : fines tiges de connexion verticales partant du bas de chaque vignette du
        /// mini-bandeau vers les emplacements de la grande roue en dessous, surmontées d'un
        /// petit point plein (comme background.mp4). Non-hit-testable, décor statique.
        /// </summary>
        private void BuildConnectorStems()
        {
            _connectorDots.Clear();
            var stemBrush = FreezeBrush(Color.FromArgb(0x90, 0xCF, 0xDC, 0xFF));
            var dotBrush = FreezeBrush(CurrentGlowColor);

            // Connect visible main wheel slots 1..5 (offsets -2..+2) to mini slots 4..8 (offsets -2..+2)
            for (int i = 1; i <= 5; i++)
            {
                int mIdx = i + 3;
                double x0 = MiniXs[mIdx];
                double y0 = MiniYs[mIdx] + MiniSizes[mIdx] * 0.5;
                double x1 = SlotX[i];
                double y1 = WheelY - BaseThumbSize * SlotScale[i] * 0.5;

                _miniLayer.Children.Add(new Line
                {
                    X1 = x0,
                    Y1 = y0,
                    X2 = x1,
                    Y2 = y1,
                    Stroke = stemBrush,
                    StrokeThickness = (i == 3) ? 2.0 : 1.3,
                    IsHitTestVisible = false
                });

                var dot = new Ellipse { Width = 5, Height = 5, Fill = dotBrush, IsHitTestVisible = false };
                Place(dot, x1 - 2.5, y1 - 2.5);
                _miniLayer.Children.Add(dot);
                _connectorDots.Add(dot);
            }
        }
        private void BuildMainWheelSlots()
        {
            for (int i = 0; i < 7; i++)
            {
                int offset = i - 3;
                bool isCenter = (offset == 0);

                var img = new Image { Stretch = Stretch.Uniform, SnapsToDevicePixels = true };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);

                // Crisp 5-stop sweeping white sheen (off-left at -0.85, off-right at +1.25)
                var sheenShift = new TranslateTransform(-0.85, 0);
                var sheenStop = new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.5);
                var sheenBrush = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 0.45),
                    RelativeTransform = sheenShift
                };
                sheenBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.0));
                sheenBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.32));
                sheenBrush.GradientStops.Add(sheenStop);
                sheenBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.68));
                sheenBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1.0));

                var sheenOverlay = new Border
                {
                    Background = sheenBrush,
                    IsHitTestVisible = false
                };

                var imgGrid = new Grid();
                imgGrid.Children.Add(img);
                imgGrid.Children.Add(sheenOverlay);

                var innerTrim = new Border
                {
                    CornerRadius = new CornerRadius(2),
                    BorderThickness = new Thickness(isCenter ? 3.0 : 1.5),
                    BorderBrush = FreezeBrush(isCenter ? Colors.White : Color.FromArgb(0x90, 0xA8, 0xB8, 0xE6)),
                    Background = FreezeBrush(Color.FromRgb(0x0B, 0x0A, 0x1C)),
                    Child = imgGrid
                };

                var borderStop0 = new GradientStop(isCenter ? GamesAccent : Color.FromRgb(0xCF, 0xDC, 0xFF), 0.0);
                var borderStop1 = new GradientStop(isCenter ? GamesAccent : Color.FromRgb(0x56, 0x62, 0x86), 0.5);
                var borderStop2 = new GradientStop(Color.FromRgb(0x28, 0x30, 0x50), 1.0);
                var borderSpin = new RotateTransform(i * 51.4, 0.5, 0.5);
                var borderGrad = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    RelativeTransform = borderSpin
                };
                borderGrad.GradientStops.Add(borderStop0);
                borderGrad.GradientStops.Add(borderStop1);
                borderGrad.GradientStops.Add(borderStop2);

                var outer = new Border
                {
                    Width = BaseThumbSize,
                    Height = BaseThumbSize,
                    CornerRadius = new CornerRadius(5),
                    BorderThickness = new Thickness(isCenter ? 5.5 : 3.0),
                    BorderBrush = borderGrad,
                    Background = FreezeBrush(Color.FromRgb(0x16, 0x14, 0x2C)),
                    Child = innerTrim,
                    IsHitTestVisible = false
                };

                var glowStop0 = new GradientStop(Color.FromArgb(0x00, GamesAccent.R, GamesAccent.G, GamesAccent.B), 0.0);
                var glowStop1 = new GradientStop(Color.FromArgb(0x00, GamesAccent.R, GamesAccent.G, GamesAccent.B), isCenter ? 0.62 : 0.56);
                var glowStop2 = new GradientStop(Color.FromArgb(0x00, GamesAccent.R, GamesAccent.G, GamesAccent.B), 1.0);
                var glowBrush = new RadialGradientBrush
                {
                    GradientOrigin = new Point(0.5, 0.5),
                    Center = new Point(0.5, 0.5),
                    RadiusX = isCenter ? 0.54 : 0.55,
                    RadiusY = isCenter ? 0.54 : 0.55
                };
                glowBrush.GradientStops.Add(glowStop0);
                glowBrush.GradientStops.Add(glowStop1);
                glowBrush.GradientStops.Add(glowStop2);

                var glow = new Border
                {
                    Margin = new Thickness(isCenter ? -42 : -18),
                    CornerRadius = new CornerRadius(isCenter ? 24 : 14),
                    Background = glowBrush,
                    IsHitTestVisible = false
                };

                Border centerHalo = null;
                SolidColorBrush centerHaloFill = null;
                DropShadowEffect centerShadow = null;
                if (isCenter)
                {
                    centerHaloFill = new SolidColorBrush(BlendRgb(GamesAccent, Colors.White, 0.45));
                    centerShadow = new DropShadowEffect
                    {
                        Color = GamesAccent,
                        BlurRadius = 34,
                        ShadowDepth = 0,
                        Opacity = 0.95,
                        RenderingBias = RenderingBias.Performance
                    };
                    centerHalo = new Border
                    {
                        Margin = new Thickness(-3),
                        CornerRadius = new CornerRadius(8),
                        Background = centerHaloFill,
                        Effect = centerShadow,
                        IsHitTestVisible = false
                    };
                }

                // Traveling white rim flare synced with the sheen wave
                var travelRim = new Border
                {
                    Margin = new Thickness(-2),
                    CornerRadius = new CornerRadius(6),
                    BorderThickness = new Thickness(isCenter ? 4.0 : 2.5),
                    BorderBrush = FreezeBrush(Colors.White),
                    Opacity = 0.0,
                    IsHitTestVisible = false
                };

                var contentGrid = new Grid();
                contentGrid.Children.Add(glow);
                if (centerHalo != null) contentGrid.Children.Add(centerHalo);
                contentGrid.Children.Add(outer);
                contentGrid.Children.Add(travelRim);

                var root = new Border
                {
                    Width = BaseThumbSize,
                    Height = BaseThumbSize,
                    Background = Brushes.Transparent,
                    Child = contentGrid,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    Cursor = Cursors.Hand
                };

                var scale = new ScaleTransform(SlotScale[i], SlotScale[i]);
                var translate = new TranslateTransform(SlotX[i] - BaseThumbSize / 2.0, WheelY - BaseThumbSize / 2.0);
                var group = new TransformGroup();
                group.Children.Add(scale);
                group.Children.Add(translate);

                root.RenderTransform = group;
                root.Opacity = SlotOpacity[i];
                Panel.SetZIndex(root, SlotZ[i]);

                int captured = offset;
                root.MouseLeftButtonUp += (s2, e2) =>
                {
                    if (_catalog.Count == 0) return;
                    if (captured == 0) Launch();
                    else RotateWheel(captured > 0 ? 1 : -1);
                };

                _thumbLayer.Children.Add(root);
                _slots[i] = new WheelSlot
                {
                    Root = root,
                    OuterBorder = outer,
                    Img = img,
                    Translate = translate,
                    Scale = scale,
                    BorderStop0 = borderStop0,
                    BorderStop1 = borderStop1,
                    BorderStop2 = borderStop2,
                    BorderSpin = borderSpin,
                    GlowStop0 = glowStop0,
                    GlowStop1 = glowStop1,
                    GlowStop2 = glowStop2,
                    SheenStop = sheenStop,
                    SheenShift = sheenShift,
                    CenterHalo = centerHalo,
                    CenterHaloFill = centerHaloFill,
                    CenterShadow = centerShadow,
                    TravelRim = travelRim
                };
            }
        }


        private void BuildNameplates()
        {
            CreateNameplate(SlotX[2], 562, 164, 44, 14.5, 11.0, out _leftPlateAccent, out _leftTitle, out _leftDesc, false);
            CreateNameplate(SlotX[3], 636, 316, 62, 22, 14.5, out _centerPlateAccent, out _centerTitle, out _centerDesc, true);
            CreateNameplate(SlotX[4], 562, 164, 44, 14.5, 11.0, out _rightPlateAccent, out _rightTitle, out _rightDesc, false);
        }




        private void CreateNameplate(double centerX, double topY, double w, double h,
                                     double titleSize, double descSize,
                                     out Border accentBar, out TextBlock titleTb, out TextBlock descTb,
                                     bool isCenter)
        {
            var card = new Border
            {
                Width = w,
                Height = h,
                CornerRadius = new CornerRadius(isCenter ? 6 : 4),
                Background = FreezeBrush(Color.FromArgb(0xD8, 0x0B, 0x0D, 0x24)),
                BorderThickness = new Thickness(isCenter ? 1.8 : 1.0),
                BorderBrush = isCenter
    ? MakePulseBrush(Color.FromRgb(0x8A, 0xCD, 0x0D))
    : FreezeBrush(Color.FromArgb(0x70, 0x8A, 0x9C, 0xCC)),
                IsHitTestVisible = false

            };
            if (isCenter && _pulseEntries.Count > 0)
                _centerPlatePulseEntry = _pulseEntries[_pulseEntries.Count - 1];

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(isCenter ? 7 : 5) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            accentBar = new Border
            {
                Background = FreezeBrush(GamesAccent),
                CornerRadius = new CornerRadius(isCenter ? 4 : 2, 0, 0, isCenter ? 4 : 2)
            };

            Grid.SetColumn(accentBar, 0);
            grid.Children.Add(accentBar);

            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 2, 8, 2) };
            var ff = new FontFamily(ParamStoredInRam.FontFamily);

            titleTb = new TextBlock
            {
                Text = "",
                FontSize = titleSize,
                FontWeight = FontWeights.Bold,
                FontFamily = ff,
                Foreground = _titleBrush,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            descTb = new TextBlock
            {
                Text = "",
                FontSize = descSize,
                FontFamily = ff,
                Foreground = _descBrush,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            stack.Children.Add(titleTb);
            stack.Children.Add(descTb);
            Grid.SetColumn(stack, 1);
            grid.Children.Add(stack);

            card.Child = grid;
            Place(card, centerX - w / 2.0, topY);
            Panel.SetZIndex(card, isCenter ? 48 : 45);
            _sceneCanvas.Children.Add(card);
        }

        private static PathGeometry BuildArcGeo(double rIn, double rOut, double startDeg, double endDeg)
        {
            const double cx = WaccaBackground.CenterX;
            const double cy = WaccaBackground.CenterY;
            double a0 = startDeg * Math.PI / 180.0;
            double a1 = endDeg * Math.PI / 180.0;
            bool largeArc = (endDeg - startDeg) > 180.0;

            Point o0 = new Point(cx + rOut * Math.Cos(a0), cy + rOut * Math.Sin(a0));
            Point o1 = new Point(cx + rOut * Math.Cos(a1), cy + rOut * Math.Sin(a1));
            Point i1 = new Point(cx + rIn * Math.Cos(a1), cy + rIn * Math.Sin(a1));
            Point i0 = new Point(cx + rIn * Math.Cos(a0), cy + rIn * Math.Sin(a0));

            var fig = new PathFigure { StartPoint = o0, IsClosed = true };
            fig.Segments.Add(new ArcSegment(o1, new Size(rOut, rOut), 0, largeArc, SweepDirection.Clockwise, true));
            fig.Segments.Add(new LineSegment(i1, true));
            fig.Segments.Add(new ArcSegment(i0, new Size(rIn, rIn), 0, largeArc, SweepDirection.Counterclockwise, true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();
            return geo;
        }

        private static void StartBreathingOpacity(UIElement el, double minOp, double maxOp, double periodSec, double delaySec)
        {
            var ease = new SineEase { EasingMode = EasingMode.EaseInOut };
            ease.Freeze();
            var anim = new DoubleAnimation(minOp, maxOp, TimeSpan.FromSeconds(periodSec * 0.5))
            {
                BeginTime = TimeSpan.FromSeconds(delaySec),
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = ease
            };
            el.BeginAnimation(UIElement.OpacityProperty, anim);
        }

        // Clipped strictly to the arc's tight bounding box so the glint glides slowly across the button
        private static FrameworkElement MakeArcSheenLayer(PathGeometry arcGeo, Color tint, double periodSec, double delaySec, byte peakAlpha)
        {
            Rect b = arcGeo.Bounds;
            var localClip = arcGeo.Clone();
            localClip.Transform = new TranslateTransform(-b.X, -b.Y);
            localClip.Freeze();

            var sheen = MakeIdleSheenLayer(b.Width, b.Height, new CornerRadius(0), tint, periodSec, delaySec, peakAlpha);
            sheen.Clip = localClip;
            Place(sheen, b.X, b.Y);
            return sheen;
        }

        private static Grid MakeArcBadge(double angleDeg, double radius, UIElement icon,
    double rotDeg = 0.0, double size = 28.0)
        {
            double rad = angleDeg * Math.PI / 180.0;
            double bx = WaccaBackground.CenterX + radius * Math.Cos(rad);
            double by = WaccaBackground.CenterY + radius * Math.Sin(rad);

            var badge = new Grid
            {
                Width = size,
                Height = size,
                IsHitTestVisible = false,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(rotDeg)
            };
            badge.Children.Add(new Ellipse
            {
                Width = size,
                Height = size,
                Fill = FreezeBrush(Color.FromRgb(0xFD, 0xFC, 0xFF)),
                Stroke = FreezeBrush(Color.FromArgb(0x95, 0x00, 0x00, 0x00)),
                StrokeThickness = 1.2
            });
            if (icon is FrameworkElement fe)
            {
                fe.HorizontalAlignment = HorizontalAlignment.Center;
                fe.VerticalAlignment = VerticalAlignment.Center;
                badge.Children.Add(fe);
            }
            Place(badge, bx - size * 0.5, by - size * 0.5);
            return badge;
        }

        private void UpdateSwitchVisual()
        {
            if (_switchText != null)
                _switchText.Text = _isWaccaMode ? "Other Games" : "Wacca";
            // Le libellé est porté par le TextBlock interne du gabarit d'onglet.
            /*
            var grid = _switchButton.Child as Grid;
            if (grid != null)
            {
                foreach (var child in grid.Children)
                {
                    var tb = child as TextBlock;
                    if (tb != null)
                    {
                        tb.Text = _isWaccaMode ? "Other Games" : "Wacca";
                        break;
                    }
                }
            }*/
        }
        private Border BuildCurvedRimTab(
    string text, double startDeg, double endDeg, double rIn, double rOut,
    Color top, Color core, Color bottom, Color glowColor,
    double textRotDeg, double fontSize, double pulseDelaySec,
    Action onClick,
    double? badgeAngleDeg = null, UIElement badgeIcon = null,
    int zIndex = 120, double? badgeRotDeg = null, double badgeSize = 28.0)
        {
            return BuildCurvedRimTab(text, startDeg, endDeg, rIn, rOut, top, core, bottom, glowColor,
                textRotDeg, fontSize, pulseDelaySec, onClick, out _, out _, out _,
                badgeAngleDeg, badgeIcon, zIndex, badgeRotDeg, badgeSize);
        }

        private Border BuildCurvedRimTab(
            string text, double startDeg, double endDeg, double rIn, double rOut,
            Color top, Color core, Color bottom, Color glowColor,
            double textRotDeg, double fontSize, double pulseDelaySec,
            Action onClick, out TextBlock labelOut,
            double? badgeAngleDeg = null, UIElement badgeIcon = null,
            int zIndex = 120, double? badgeRotDeg = null, double badgeSize = 28.0)
        {
            return BuildCurvedRimTab(text, startDeg, endDeg, rIn, rOut, top, core, bottom, glowColor,
                textRotDeg, fontSize, pulseDelaySec, onClick, out labelOut, out _, out _,
                badgeAngleDeg, badgeIcon, zIndex, badgeRotDeg, badgeSize);
        }

        private Border BuildCurvedRimTab(
            string text,
            double startDeg, double endDeg,
            double rIn, double rOut,
            Color top, Color core, Color bottom, Color glowColor,
            double textRotDeg, double fontSize,
            double pulseDelaySec,
            Action onClick,
            out TextBlock labelOut,
            out ScaleTransform scaleOut,
            out SolidColorBrush flashBrushOut,
            double? badgeAngleDeg = null, UIElement badgeIcon = null,
            int zIndex = 120,
            double? badgeRotDeg = null,
            double badgeSize = 28.0)
        {
            labelOut = null;
            double midDeg = (startDeg + endDeg) * 0.5;
            double rMid = (rIn + rOut) * 0.5;
            double midRad = midDeg * Math.PI / 180.0;
            double midX = WaccaBackground.CenterX + rMid * Math.Cos(midRad);
            double midY = WaccaBackground.CenterY + rMid * Math.Sin(midRad);

            PathGeometry geo = BuildArcGeo(rIn, rOut, startDeg, endDeg);

            var host = new Border { Width = 1000, Height = 1000, Background = null };
            var scale = new ScaleTransform(1.0, 1.0, midX, midY);
            scaleOut = scale;
            var root = new Canvas { Width = 1000, Height = 1000, RenderTransform = scale };

            // 1) Breathing neon outer halo
            var haloPath = new System.Windows.Shapes.Path
            {
                Data = geo,
                Fill = Brushes.Transparent,
                Stroke = FreezeBrush(Color.FromArgb(0x70, glowColor.R, glowColor.G, glowColor.B)),
                StrokeThickness = 14.0,
                StrokeLineJoin = PenLineJoin.Round,
                Opacity = 0.25,
                IsHitTestVisible = false
            };
            root.Children.Add(haloPath);

            // 2) Curved translucent body
            var bodyGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            bodyGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0xC8, top.R, top.G, top.B), 0.0));
            bodyGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0xDC, core.R, core.G, core.B), 0.5));
            bodyGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0xC4, bottom.R, bottom.G, bottom.B), 1.0));
            bodyGrad.Freeze();

            root.Children.Add(new System.Windows.Shapes.Path
            {
                Data = geo,
                Fill = bodyGrad,
                Stroke = FreezeBrush(Color.FromArgb(0xB8, 0xFF, 0xFF, 0xFF)),
                StrokeThickness = 1.4,
                StrokeLineJoin = PenLineJoin.Round,
                IsHitTestVisible = false
            });

            // 3) Breathing inner glow fill
            var pulseFill = new System.Windows.Shapes.Path
            {
                Data = geo,
                Fill = FreezeBrush(Color.FromArgb(0x66, glowColor.R, glowColor.G, glowColor.B)),
                Opacity = 0.08,
                IsHitTestVisible = false
            };
            root.Children.Add(pulseFill);

            // 4) Sweeping sheen clipped to the arc bounds
            var sweepImg = new Image
            {
                Width = 1000,
                Height = 1000,
                Source = GetRimSweepBitmap(),
                RenderTransform = new RotateTransform(0.0, WaccaBackground.CenterX, WaccaBackground.CenterY),
                IsHitTestVisible = false
            };
            RenderOptions.SetBitmapScalingMode(sweepImg, BitmapScalingMode.Linear);
            var sweepClip = new Canvas { Width = 1000, Height = 1000, Clip = geo, IsHitTestVisible = false };
            sweepClip.Children.Add(sweepImg);
            root.Children.Add(sweepClip);

            _rimWaveTargets.Add(new RimWaveTarget
            {
                SweepImg = sweepImg,
                HaloPath = haloPath,
                PulseFill = pulseFill,
                MidDeg = midDeg
            });

            // 5) Hover / press flash layers
            var hoverBrush = new SolidColorBrush(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF));
            root.Children.Add(new System.Windows.Shapes.Path { Data = geo, Fill = hoverBrush, IsHitTestVisible = false });

            var flashBrush = new SolidColorBrush(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF));
            flashBrushOut = flashBrush;
            root.Children.Add(new System.Windows.Shapes.Path { Data = geo, Fill = flashBrush, IsHitTestVisible = false });

            // 6) Centered label
            if (!string.IsNullOrEmpty(text))
            {
                var label = new TextBlock
                {
                    Text = text,
                    FontSize = fontSize,
                    FontWeight = FontWeights.Bold,
                    Foreground = FreezeBrush(Colors.White),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = new RotateTransform(textRotDeg),
                    IsHitTestVisible = false
                };
                var labelHost = new Grid { Width = 140, Height = 40, IsHitTestVisible = false };
                labelHost.Children.Add(label);
                Place(labelHost, midX - 70, midY - 20);
                root.Children.Add(labelHost);
                labelOut = label;
            }

            // 7) Optional circular white icon badge rotated to match the arc
            if (badgeAngleDeg.HasValue && badgeIcon != null)
                root.Children.Add(MakeArcBadge(badgeAngleDeg.Value, rMid, badgeIcon, badgeRotDeg ?? 0.0, badgeSize));

            // 8) Precise curved hit-area
            var hitPath = new System.Windows.Shapes.Path
            {
                Data = geo,
                Fill = Brushes.Transparent,
                Cursor = Cursors.Hand,
                IsHitTestVisible = true
            };
            if (onClick != null) hitPath.MouseLeftButtonUp += (s, e) => onClick();
            AttachInteractiveFeedback(
                hitPath,
                scale,
                hoverBrush, Color.FromArgb(0x48, 0xFF, 0xFF, 0xFF),
                flashBrush, Color.FromArgb(0xB8, 0xFF, 0xFF, 0xFF),
                1.05, 0.94);
            root.Children.Add(hitPath);

            host.Child = root;
            Place(host, 0, 0);
            Panel.SetZIndex(host, zIndex);
            _sceneCanvas.Children.Add(host);
            return host;
        }


        private static Polygon MakeTriArrow(bool right)
        {
            return new Polygon
            {
                Points = right
                    ? new PointCollection { new Point(0, 0), new Point(0, 14), new Point(11, 7) }
                    : new PointCollection { new Point(11, 0), new Point(11, 14), new Point(0, 7) },
                Fill = FreezeBrush(Color.FromRgb(0x00, 0x00, 0x00)),
                Margin = right ? new Thickness(2, 0, 0, 0) : new Thickness(0, 0, 2, 0)
            };
        }

        private void BuildBottomRimButtons()
        {
            // Left green curved arrow: 106°..128° (mid 117° -> tangent +27°)
            BuildCurvedRimTab(
                "", 106, 128, 402, 440,
                Color.FromRgb(0x8A, 0xCD, 0x0D), Color.FromRgb(0x88, 0xCF, 0x0C), Color.FromRgb(0x5E, 0x99, 0x08),
                Color.FromRgb(0x90, 0xFF, 0x18),
                27, 16, 0.3, RotateLeft,
                badgeAngleDeg: 117, badgeRotDeg: 27, badgeSize: 32, badgeIcon: MakeTriArrow(false), zIndex: 120);

            // Center magenta Confirm "決定": 77°..103° (mid 90° -> horizontal 0°)
            BuildCurvedRimTab(
                "決定", 77, 103, 400, 442,
                Color.FromRgb(0xE3, 0x00, 0xA2), Color.FromRgb(0xD5, 0x00, 0x82), Color.FromRgb(0xA9, 0x01, 0x73),
                ConfirmPeakColor,
                0, 26, 0.9, Launch,
                out _, out _confirmScale, out _confirmFlashBrush,
                zIndex: 122);

            // Right green curved arrow: 52°..74° (mid 63° -> tangent -27°)
            BuildCurvedRimTab(
                "", 52, 74, 402, 440,
                Color.FromRgb(0x8F, 0xC9, 0x11), Color.FromRgb(0x86, 0xCB, 0x14), Color.FromRgb(0x5A, 0x93, 0x09),
                Color.FromRgb(0x6A, 0xF6, 0x37),
                -27, 16, 1.5, RotateRight,
                badgeAngleDeg: 63, badgeRotDeg: -27, badgeSize: 32, badgeIcon: MakeTriArrow(true), zIndex: 120);
        }

        // STEP 5 : rouge vif des onglets internes du pourtour (Settings / Wacca).
        // Pour revenir à la teinte rouge-magenta d'origine du MP4 « 戻る », il suffit de
        // remplacer ces 4 constantes par #BA0075 / #C7046B / #C60A73 / #730470.
        private static readonly Color RimRedCore = Color.FromRgb(0xFF, 0x1E, 0x3C);
        private static readonly Color RimRedBleed = Color.FromRgb(0xFF, 0x2A, 0x4B);
        private static readonly Color RimRedEdge = Color.FromRgb(0xE6, 0x00, 0x39);
        private static readonly Color RimRedDim = Color.FromRgb(0x8F, 0x00, 0x1F);

        // Variante « 戻る » (MP4) conservée pour référence / remplacement facile.
        private static readonly Color RimRedMagentaCore = Color.FromRgb(0xBA, 0x00, 0x75);
        private static readonly Color RimRedMagentaBleed = Color.FromRgb(0xC7, 0x04, 0x6B);
        private static readonly Color RimRedMagentaEdge = Color.FromRgb(0xC6, 0x0A, 0x73);
        private static readonly Color RimRedMagentaDim = Color.FromRgb(0x73, 0x04, 0x70);

        private static readonly Color RimRedMagentaGlow = Color.FromRgb(0xFF, 0x4D, 0xC8);

        private void BuildSwitchButton()
        {
            _switchButton = BuildCurvedRimTab(
                "Wacca", 308, 334, 402, 440,
                RimRedMagentaCore, RimRedMagentaBleed, RimRedMagentaEdge, RimRedMagentaGlow,
                51, 17, 1.2, ToggleGameFolder, out _switchText);
        }

        private void BuildSettingsTab()
        {
            BuildCurvedRimTab(
                "Settings", 206, 232, 402, 440,
                RimRedMagentaCore, RimRedMagentaBleed, RimRedMagentaEdge, RimRedMagentaGlow,
                -51, 17, 0.0, OpenSettingsSubmenu);
        }


        /// <summary>
        /// Étape 5 : ouvre le sous-menu Réglages (matériel IO4/SharpDX + bague capacitive
        /// LilyConsole). Étape 7 : branché sur le menu en coin existant (flèches IO4 +
        /// bague/LED LilyConsole). En attendant, un repli propre ouvre le menu « flèches ».
        /// </summary>
        private void OpenSettingsSubmenu()
        {
            try
            {
                OpenWheel(0);
                ShowSettingsModeBadge(true);
                SetSettingsInputMode(_lilyRingActive);
                // Étape 7.3 : allumer le segment d'anneau de l'option initiale dès l'ouverture.
                if (_wedgeMenu != null && _wedgeMenu.IsOpen)
                    SyncRingLedForSelection(_wedgeMenu.SelectedIndex);
            }
            catch { /* no-op si le menu n'est pas disponible */ }
        }

        /// <summary>
        /// Étape 5 : onglets teal « Version - » (gauche) / « Version + » (droite) sur l'arc
        /// interne médian, légèrement au-dessus de la ligne médiane horizontale. Sautent entre
        /// les blocs de versions distinctes du catalogue courant (avec bouclage).
        /// </summary>
        private void BuildVersionTabs()
        {
            BuildCurvedRimTab(
                "Version -", 166, 194, 406, 442,
                Color.FromRgb(0x70, 0xAA, 0xC1), Color.FromRgb(0x52, 0x8F, 0xA8), Color.FromRgb(0x4C, 0x4A, 0x4B), Color.FromRgb(0x52, 0xE6, 0xFF),
                -90, 15, 0.6, () => JumpToVersionBlock(-1),
                zIndex: 118);

            BuildCurvedRimTab(
                "Version +", -14, 14, 406, 442,
                Color.FromRgb(0x6F, 0xAA, 0xC0), Color.FromRgb(0x52, 0x8F, 0xA8), Color.FromRgb(0x4C, 0x4A, 0x4B), Color.FromRgb(0x52, 0xE6, 0xFF),
                90, 15, 1.8, () => JumpToVersionBlock(1),
                zIndex: 118);
        }

        /// <summary>
        /// Saute au bloc de version distinct précédent (-1) / suivant (+1) du catalogue courant,
        /// avec bouclage. Sans effet si moins de 2 versions distinctes.
        /// </summary>
        private void JumpToVersionBlock(int dir)
        {
            if (_catalog.Count < 2) return;

            var versions = new List<string>();
            foreach (var it in _catalog)
            {
                string v = (it.Version ?? "").Trim();
                if (v.Length == 0) continue;
                bool dup = false;
                foreach (var e in versions) if (string.Equals(e, v, StringComparison.OrdinalIgnoreCase)) { dup = true; break; }
                if (!dup) versions.Add(v);
            }
            if (versions.Count < 2) return;

            string current = (_catalogIndex >= 0 && _catalogIndex < _catalog.Count)
                ? (_catalog[_catalogIndex].Version ?? "").Trim() : "";

            int curBlock = -1;
            for (int i = 0; i < _catalog.Count; i++)
            {
                if (string.Equals((_catalog[i].Version ?? "").Trim(), current, StringComparison.OrdinalIgnoreCase))
                { curBlock = i; break; }
            }
            if (curBlock < 0) curBlock = 0;

            // Index du premier élément d'un bloc de version différent dans la direction voulue.
            int idx = curBlock;
            int guard = 0;
            while (guard++ < _catalog.Count + 2)
            {
                idx = Mod(idx + dir, _catalog.Count);
                string v = (_catalog[idx].Version ?? "").Trim();
                if (!string.Equals(v, current, StringComparison.OrdinalIgnoreCase))
                {
                    // Avance jusqu'au début du bloc.
                    while (guard++ < _catalog.Count * 2)
                    {
                        int prev = Mod(idx - dir, _catalog.Count);
                        if (string.Equals((_catalog[prev].Version ?? "").Trim(), current, StringComparison.OrdinalIgnoreCase)) break;
                        idx = prev;
                    }
                    break;
                }
            }

            PlayRotateSfx();
            RotateWheel(Mod(idx - _catalogIndex, _catalog.Count) <= _catalog.Count / 2
                ? Mod(idx - _catalogIndex, _catalog.Count)
                : Mod(idx - _catalogIndex, _catalog.Count) - _catalog.Count);
        }

        /// <summary>Étape 5 : onglet « Retour » (bas-gauche) — ferme l'GUI / retourne à WaccaCircle32.</summary>
        private void BuildRetourTab()
        {
            BuildCurvedRimTab(
                "Back", 132, 158, 402, 440,
                Color.FromRgb(0xC0, 0x10, 0x75), Color.FromRgb(0xA9, 0x01, 0x73), Color.FromRgb(0x93, 0x00, 0x67), Color.FromRgb(0xE3, 0x00, 0xA2),
                55, 17, 0.9, CloseTheApp,
                badgeAngleDeg: 154, badgeRotDeg: 55, badgeIcon: BuildUndoIcon(), zIndex: 118);
        }

        /// <summary>Étape 5 : onglet « Trier » (bas-droite) — ouvre la superposition de tri en éventail.</summary>
        private void BuildTrierTab()
        {
            BuildCurvedRimTab(
                "Sort", 22, 48, 402, 440,
                Color.FromRgb(0x98, 0xAD, 0x6D), Color.FromRgb(0x7C, 0xAD, 0xB0), Color.FromRgb(0x76, 0xAA, 0xB7), Color.FromRgb(0x70, 0xD8, 0xFF),
                -55, 17, 2.1, OpenSortOverlay,
                badgeAngleDeg: 26, badgeRotDeg: -55, badgeIcon: BuildSortIcon(), zIndex: 118);
        }

        /// <summary>Icône demi-tour / annulation (↩) noire pour l'onglet « Retour ».</summary>
        private static UIElement BuildUndoIcon()
        {
            var c = new Canvas { Width = 20, Height = 20, IsHitTestVisible = false };
            var stroke = FreezeBrush(Color.FromRgb(0x00, 0x00, 0x00));
            c.Children.Add(new System.Windows.Shapes.Path
            {
                Stroke = stroke,
                StrokeThickness = 2.4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Fill = Brushes.Transparent,
                Data = Geometry.Parse("M 5.5,15 L 12.5,15 A 3.5,3.5 0 0 0 12.5,8 L 7.5,8")
            });
            c.Children.Add(new Polygon
            {
                Points = new PointCollection { new Point(3.4, 8.0), new Point(8.2, 4.7), new Point(8.2, 11.3) },
                Fill = stroke
            });
            return c;
        }

        /// <summary>Icône de tri (3 barres décroissantes + flèche vers le bas) noire pour « Trier ».</summary>
        private static UIElement BuildSortIcon()
        {
            var c = new Canvas { Width = 20, Height = 20, IsHitTestVisible = false };
            var stroke = FreezeBrush(Color.FromRgb(0x00, 0x00, 0x00));

            var r1 = new Rectangle { Width = 10.0, Height = 2.2, RadiusX = 0.7, RadiusY = 0.7, Fill = stroke };
            Place(r1, 2.5, 4.0);
            c.Children.Add(r1);

            var r2 = new Rectangle { Width = 7.5, Height = 2.2, RadiusX = 0.7, RadiusY = 0.7, Fill = stroke };
            Place(r2, 2.5, 8.9);
            c.Children.Add(r2);

            var r3 = new Rectangle { Width = 5.0, Height = 2.2, RadiusX = 0.7, RadiusY = 0.7, Fill = stroke };
            Place(r3, 2.5, 13.8);
            c.Children.Add(r3);

            var shaft = new Rectangle { Width = 2.0, Height = 7.6, Fill = stroke };
            Place(shaft, 14.0, 4.0);
            c.Children.Add(shaft);

            c.Children.Add(new Polygon
            {
                Points = new PointCollection { new Point(12.2, 11.4), new Point(17.8, 11.4), new Point(15.0, 16.0) },
                Fill = stroke
            });
            return c;
        }

        /// <summary>
        /// Étape 5 : point d'entrée de la superposition de tri en éventail (implémentée à l'ÉTAPE 6).
        /// En attendant, ouvre proprement le menu en coin existant.
        /// </summary>
        private void OpenSortOverlay()
        {
            if (_sortOverlay == null)
            {
                _sortOverlay = new WaccaSortOverlay
                {
                    Width = 1000,
                    Height = 1000
                };
                _sortOverlay.Confirmed += OnSortOverlayConfirmed;
                // Ne pas appeler Hide() immédiatement : l'overlay se replie après son animation.
                _sortOverlay.Cancelled += () => { };
                _sortOverlay.DefaultRequested += () =>
                {
                    SetSortMode(ParamStoredInRam.SortDefault, true);
                    if (_sortOverlay != null) _sortOverlay.SetApplied(ParamStoredInRam.SortDefault);
                };
                Place(_sortOverlay, 0, 0);
                Panel.SetZIndex(_sortOverlay, 600);
                _sceneCanvas.Children.Add(_sortOverlay);
            }
            _sortOverlay.Show(ParamStoredInRam.SortMode);
            ShowSettingsModeBadge(false);
        }

        private void CloseSortOverlay()
        {
            if (_sortOverlay != null) _sortOverlay.Hide();
        }

        private void OnSortOverlayConfirmed(string mode)
        {
            // Trie immédiatement la roue en dessous pendant que l'overlay joue son flash/repli (440 ms).
            SetSortMode(mode, true);
        }



        private void BuildEmptyOverlay()
        {
            _emptyText = new TextBlock
            {
                Text = "",
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                Foreground = FreezeBrush(Color.FromRgb(0xDF, 0xE8, 0xFF)),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(18)
            };
            _emptyOverlay = new Border
            {
                Width = 420,
                Height = 140,
                CornerRadius = new CornerRadius(12),
                Background = FreezeBrush(Color.FromArgb(0xE0, 0x0C, 0x0A, 0x22)),
                BorderBrush = FreezeBrush(WaccaAccent),
                BorderThickness = new Thickness(2.0),
                Child = _emptyText,
                Visibility = Visibility.Collapsed
            };
            Place(_emptyOverlay, WaccaBackground.CenterX - 210, WheelY - 70);
            Panel.SetZIndex(_emptyOverlay, 55);
            _sceneCanvas.Children.Add(_emptyOverlay);
        }
        public void ToggleGameFolder()
        {
            PlayRotateSfx();
            CloseSortOverlay();
            LoadFolder(!_isWaccaMode);
            // Persistance immédiate du dernier menu ouvert ("is_wacca_mode").
            ParamStoredInRam.IsWaccaMode = _isWaccaMode;
            SaveConfig();
        }

        /// <summary>
        /// Applique un mode de tri ("default"|"title"|"version"|"group"), re-trie le catalogue
        /// en conservant la sélection courante, puis persiste immédiatement "sort_mode".
        /// </summary>
        public void SetSortMode(string mode, bool save = true)
        {
            string normalized = ParamStoredInRam.NormalizeSortMode(mode);
            ParamStoredInRam.SortMode = normalized;

            ApplyCatalogSort();
            SyncParallelListsFromCatalog();
            RefreshWheelVisuals(0, false);
            /*
            if (_catalog.Count > 0)
                RotateWheel(0);
            else
                RefreshWheelVisuals(0, false);*/

            if (save)
                SaveConfig();
        }

        /// <summary>Mode de tri actuellement appliqué (normalisé).</summary>
        public string CurrentSortMode
        {
            get { return ParamStoredInRam.NormalizeSortMode(ParamStoredInRam.SortMode); }
        }

        private void SyncParallelListsFromCatalog()
        {
            wheelAppNumber.Clear();
            ParamStoredInRam.FileNames.Clear();
            ParamStoredInRam.Titles.Clear();
            ParamStoredInRam.Descriptions.Clear();
            ParamStoredInRam.AppNumber.Clear();
            foreach (var item in _catalog)
            {
                wheelAppNumber.Add(item.AppNumber);
                ParamStoredInRam.FileNames.Add(item.FileKey);
                ParamStoredInRam.Titles.Add(item.Title);
                ParamStoredInRam.Descriptions.Add(item.Description);
                ParamStoredInRam.AppNumber.Add(item.AppNumber);
            }
        }
        private void LoadFolder(bool waccaMode)
        {
            _isWaccaMode = waccaMode;
            string folder = waccaMode ? waccaPath : gamesPath;
            var entriesDict = waccaMode ? ParamStoredInRam.WaccaEntries : ParamStoredInRam.GamesEntries;

            if (!Directory.Exists(folder))
                Directory.CreateDirectory(folder);

            _catalog.Clear();
            wheelAppNumber.Clear();
            ParamStoredInRam.FileNames.Clear();
            ParamStoredInRam.Titles.Clear();
            ParamStoredInRam.Descriptions.Clear();
            ParamStoredInRam.AppNumber.Clear();

            var seenExeKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool configDirty = false;

            var files = Directory.EnumerateFiles(folder)
                .OrderBy(f => System.IO.Path.GetFileName(f), StringComparer.OrdinalIgnoreCase);

            foreach (string f in files)
            {
                if (!imageExtensions.Any(ext => f.EndsWith(ext, StringComparison.OrdinalIgnoreCase)))
                    continue;

                string dir = System.IO.Path.GetDirectoryName(f);
                string baseName = System.IO.Path.GetFileNameWithoutExtension(f);
                string fileNoExt = System.IO.Path.Combine(dir, baseName);

                string executableFile = gameExtensions
                    .Select(ext => fileNoExt + ext)
                    .FirstOrDefault(File.Exists);
                if (executableFile == null) continue;

                string key = System.IO.Path.GetFileName(executableFile);
                if (!seenExeKeys.Add(key)) continue;

                GameEntry meta;
                if (!entriesDict.TryGetValue(key, out meta) || meta == null)
                {
                    meta = new GameEntry { Title = baseName, Description = "", AppNumber = 1 };
                    entriesDict[key] = meta;
                    configDirty = true;
                }

                var item = new CatalogItem
                {
                    FileKey = key,
                    ExePath = executableFile,
                    ImagePath = f,
                    Title = string.IsNullOrEmpty(meta.Title) ? baseName : meta.Title,
                    Description = meta.Description ?? "",
                    AppNumber = meta.AppNumber,
                    Version = meta.Version ?? "",
                    GroupId = meta.GroupId ?? "",
                    Thumbnail = LoadFrozenThumbnail(f)
                };

                _catalog.Add(item);
                /*wheelAppNumber.Add(item.AppNumber);
                ParamStoredInRam.FileNames.Add(item.FileKey);
                ParamStoredInRam.Titles.Add(item.Title);
                ParamStoredInRam.Descriptions.Add(item.Description);
                ParamStoredInRam.AppNumber.Add(item.AppNumber);*/
            }

            if (configDirty) SaveConfig();

            _catalogIndex = 0;
            current = 0;
            ApplyCatalogSort();
            SyncParallelListsFromCatalog(); // keep wheelAppNumber & ParamStoredInRam.* in sync

            Color themeGlow = CurrentGlowColor;
            Color themeAccent = CurrentAccentColor;
            Color themeFooter = CurrentFooterColor;

            _background.SetAccent(themeGlow);
            _background.SetThemeColors(themeAccent, themeFooter, themeGlow); // snippet in section 3
            _background.SetStampColor(_isWaccaMode ? CyanAccent : themeGlow);
            ApplyWheelThemeGradients(themeGlow);

            var glowBrush = FreezeBrush(themeGlow);
            _leftPlateAccent.Background = glowBrush;
            _centerPlateAccent.Background = glowBrush;
            _rightPlateAccent.Background = glowBrush;
            if (_emptyOverlay != null) _emptyOverlay.BorderBrush = glowBrush;
            foreach (var dot in _connectorDots) dot.Fill = glowBrush;

            if (_centerPlatePulseEntry != null)
            {
                _centerPlatePulseEntry.BaseColor = BlendRgb(themeGlow, Colors.Black, 0.25);
                _centerPlatePulseEntry.PeakColor = BlendRgb(themeGlow, Colors.White, 0.28);
                StartPulseClock();
            }

            UpdateSwitchVisual();

            if (_catalog.Count == 0)
            {
                _wheelClipLayer.Visibility = Visibility.Hidden;
                _emptyText.Text = string.Format(
                    "Aucun jeu trouvé dans le dossier \"{0}\".\nAjoutez une image + un exécutable (.exe, .bat, .lnk, .ahk, .vbs) du même nom.",
                    CurrentFolderName);
                _emptyOverlay.Visibility = Visibility.Visible;
                _leftTitle.Text = _leftDesc.Text = "";
                _centerTitle.Text = _centerDesc.Text = "";
                _rightTitle.Text = _rightDesc.Text = "";
                _background.SetMarquee("Dossier " + CurrentFolderName + " vide");
                return;
            }

            _emptyOverlay.Visibility = Visibility.Collapsed;
            _wheelClipLayer.Visibility = Visibility.Visible;
            RefreshWheelVisuals(0, false);
        }

        /// <summary>
        /// Trie le catalogue selon ParamStoredInRam.SortMode ("default" | "title" | "version" | "group")
        /// et tente de conserver la sélection courante (repérée par FileKey), sinon retombe sur l'index 0.
        /// </summary>
        private void ApplyCatalogSort()
        {
            if (_catalog == null || _catalog.Count < 2)
                return;

            string selectedKey = (_catalogIndex >= 0 && _catalogIndex < _catalog.Count)
                ? _catalog[_catalogIndex].FileKey : null;

            string mode = ParamStoredInRam.NormalizeSortMode(ParamStoredInRam.SortMode);
            Comparison<CatalogItem> cmp;
            switch (mode)
            {
                case ParamStoredInRam.SortTitle:
                    cmp = (a, b) =>
                    {
                        int c = string.Compare(a.Title ?? string.Empty, b.Title ?? string.Empty,
                            StringComparison.OrdinalIgnoreCase);
                        if (c != 0) return c;
                        return string.Compare(a.FileKey ?? string.Empty, b.FileKey ?? string.Empty,
                            StringComparison.OrdinalIgnoreCase);
                    };
                    break;

                case ParamStoredInRam.SortVersion:
                    cmp = (a, b) =>
                    {
                        int c = CompareVersions(a.Version, b.Version);
                        if (c != 0) return c;
                        c = string.Compare(a.Title ?? string.Empty, b.Title ?? string.Empty,
                            StringComparison.OrdinalIgnoreCase);
                        if (c != 0) return c;
                        return string.Compare(a.FileKey ?? string.Empty, b.FileKey ?? string.Empty,
                            StringComparison.OrdinalIgnoreCase);
                    };
                    break;

                case ParamStoredInRam.SortGroup:
                    cmp = (a, b) =>
                    {
                        int c = CompareGroups(a.GroupId, b.GroupId);
                        if (c != 0) return c;
                        c = CompareVersions(a.Version, b.Version);
                        if (c != 0) return c;
                        c = string.Compare(a.Title ?? string.Empty, b.Title ?? string.Empty,
                            StringComparison.OrdinalIgnoreCase);
                        if (c != 0) return c;
                        return string.Compare(a.FileKey ?? string.Empty, b.FileKey ?? string.Empty,
                            StringComparison.OrdinalIgnoreCase);
                    };
                    break;

                default: // "default" -> ordre d'origine (nom de fichier, insensible à la casse)
                    cmp = (a, b) => string.Compare(a.FileKey ?? string.Empty, b.FileKey ?? string.Empty,
                        StringComparison.OrdinalIgnoreCase);
                    break;
            }

            _catalog.Sort(cmp);

            _catalogIndex = 0;
            if (!string.IsNullOrEmpty(selectedKey))
            {
                for (int i = 0; i < _catalog.Count; i++)
                {
                    if (string.Equals(_catalog[i].FileKey, selectedKey, StringComparison.OrdinalIgnoreCase))
                    {
                        _catalogIndex = i;
                        break;
                    }
                }
            }
            current = _catalogIndex;
        }

        /// <summary>
        /// Comparaison "version" naturelle : les vides vont en dernier, sinon comparaison
        /// segment par segment (numérique quand les deux segments sont numériques).
        /// </summary>
        internal static int CompareVersions(string xa, string xb)
        {
            string a = (xa ?? string.Empty).Trim();
            string b = (xb ?? string.Empty).Trim();
            bool aEmpty = a.Length == 0;
            bool bEmpty = b.Length == 0;
            if (aEmpty && bEmpty) return 0;
            if (aEmpty) return 1;
            if (bEmpty) return -1;
            return NaturalCompare(a, b);
        }

        /// <summary>
        /// Comparaison "group_id" : numérique si les deux se parsent comme nombres,
        /// sinon ordinale insensible à la casse ; vides en dernier.
        /// </summary>
        internal static int CompareGroups(string ga, string gb)
        {
            string a = (ga ?? string.Empty).Trim();
            string b = (gb ?? string.Empty).Trim();
            bool aEmpty = a.Length == 0;
            bool bEmpty = b.Length == 0;
            if (aEmpty && bEmpty) return 0;
            if (aEmpty) return 1;
            if (bEmpty) return -1;

            double na, nb;
            bool aNum = double.TryParse(a, NumberStyles.Float, CultureInfo.InvariantCulture, out na);
            bool bNum = double.TryParse(b, NumberStyles.Float, CultureInfo.InvariantCulture, out nb);
            if (aNum && bNum)
            {
                if (na < nb) return -1;
                if (na > nb) return 1;
                return 0;
            }
            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Comparaison naturelle (abc1 &lt; abc2 &lt; abc10) insensible à la casse.</summary>
        internal static int NaturalCompare(string s1, string s2)
        {
            if (s1 == null) s1 = string.Empty;
            if (s2 == null) s2 = string.Empty;

            int i = 0, j = 0;
            while (i < s1.Length && j < s2.Length)
            {
                char c1 = s1[i], c2 = s2[j];

                if (char.IsDigit(c1) && char.IsDigit(c2))
                {
                    int si = i, sj = j;
                    while (i < s1.Length && char.IsDigit(s1[i])) i++;
                    while (j < s2.Length && char.IsDigit(s2[j])) j++;

                    string n1 = s1.Substring(si, i - si).TrimStart('0');
                    string n2 = s2.Substring(sj, j - sj).TrimStart('0');
                    if (n1.Length != n2.Length)
                        return n1.Length < n2.Length ? -1 : 1;
                    int cmp = string.CompareOrdinal(n1, n2);
                    if (cmp != 0) return cmp < 0 ? -1 : 1;
                    continue;
                }

                char l1 = char.ToLowerInvariant(c1), l2 = char.ToLowerInvariant(c2);
                if (l1 != l2) return l1 < l2 ? -1 : 1;
                i++;
                j++;
            }

            int rem1 = s1.Length - i;
            int rem2 = s2.Length - j;
            if (rem1 != rem2) return rem1 < rem2 ? -1 : 1;
            return string.CompareOrdinal(s1, s2);
        }

        private static BitmapSource LoadFrozenThumbnail(string path)
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.DecodePixelWidth = 300;
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur miniature '" + path + "' : " + ex.Message);
                return null;
            }
        }

        private void RotateWheel(int direction)
        {
            if (_catalog.Count == 0 || direction == 0 || _isRotating)
                return;

            _isRotating = true;
            _catalogIndex = Mod(_catalogIndex + direction, _catalog.Count);
            current = _catalogIndex;

            RefreshWheelVisuals(direction > 0 ? 1 : -1, true);
            Task.Delay(110).ContinueWith(t => Dispatcher.BeginInvoke(new Action(() => _isRotating = false)));
        }

        private void RefreshWheelVisuals(int animDirection, bool animate)
        {
            int count = _catalog.Count;
            if (count == 0) return;

            var dur = new Duration(TimeSpan.FromMilliseconds(125));
            var easing = new CubicEase { EasingMode = EasingMode.EaseOut };

            for (int i = 0; i < 7; i++)
            {
                var item = _catalog[Mod(_catalogIndex + (i - 3), count)];
                _slots[i].Img.Source = item.Thumbnail;

                double targetX = SlotX[i] - BaseThumbSize / 2.0;
                double targetScale = SlotScale[i];
                double targetOpacity = SlotOpacity[i];

                if (animate && animDirection != 0)
                {
                    int fromIdx = Clamp(i + animDirection, 0, 6);
                    _slots[i].Translate.BeginAnimation(TranslateTransform.XProperty,
                        new DoubleAnimation(SlotX[fromIdx] - BaseThumbSize / 2.0, targetX, dur) { EasingFunction = easing });
                    _slots[i].Scale.BeginAnimation(ScaleTransform.ScaleXProperty,
                        new DoubleAnimation(SlotScale[fromIdx], targetScale, dur) { EasingFunction = easing });
                    _slots[i].Scale.BeginAnimation(ScaleTransform.ScaleYProperty,
                        new DoubleAnimation(SlotScale[fromIdx], targetScale, dur) { EasingFunction = easing });
                    _slots[i].Root.BeginAnimation(UIElement.OpacityProperty,
                        new DoubleAnimation(SlotOpacity[fromIdx], targetOpacity, dur) { EasingFunction = easing });
                }
                else
                {
                    _slots[i].Translate.BeginAnimation(TranslateTransform.XProperty, null);
                    _slots[i].Scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    _slots[i].Scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _slots[i].Root.BeginAnimation(UIElement.OpacityProperty, null);
                    _slots[i].Translate.X = targetX;
                    _slots[i].Scale.ScaleX = targetScale;
                    _slots[i].Scale.ScaleY = targetScale;
                    _slots[i].Root.Opacity = targetOpacity;
                }
            }

            for (int i = 0; i < MiniCount; i++)
            {
                var miniItem = _catalog[Mod(_catalogIndex + (i - MiniCenter), count)];
                _miniSlots[i].Img.Source = miniItem.Thumbnail;

                double miniTargetScale = MiniScaleAt(i);
                double miniTargetOpacity = MiniOpacityAt(i);

                if (animate && animDirection != 0)
                {
                    double slide = 36.0 * animDirection;
                    _miniSlots[i].Frame.RenderTransform = _miniSlots[i].Scale;
                    _miniSlots[i].Scale.BeginAnimation(ScaleTransform.ScaleXProperty,
                        new DoubleAnimation(miniTargetScale * 0.72, miniTargetScale, dur) { EasingFunction = easing });
                    _miniSlots[i].Scale.BeginAnimation(ScaleTransform.ScaleYProperty,
                        new DoubleAnimation(miniTargetScale * 0.72, miniTargetScale, dur) { EasingFunction = easing });
                    _miniSlots[i].Frame.BeginAnimation(Canvas.LeftProperty,
                        new DoubleAnimation(_miniSlots[i].BaseX + slide, _miniSlots[i].BaseX, dur) { EasingFunction = easing });
                    _miniSlots[i].Frame.BeginAnimation(UIElement.OpacityProperty,
                        new DoubleAnimation(miniTargetOpacity * 0.35, miniTargetOpacity, dur) { EasingFunction = easing });
                }
                else
                {
                    _miniSlots[i].Scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                    _miniSlots[i].Scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                    _miniSlots[i].Frame.BeginAnimation(Canvas.LeftProperty, null);
                    _miniSlots[i].Frame.BeginAnimation(UIElement.OpacityProperty, null);
                    _miniSlots[i].Scale.ScaleX = miniTargetScale;
                    _miniSlots[i].Scale.ScaleY = miniTargetScale;
                    Canvas.SetLeft(_miniSlots[i].Frame, _miniSlots[i].BaseX);
                    _miniSlots[i].Frame.Opacity = miniTargetOpacity;
                }
            }

            var leftItem = _catalog[Mod(_catalogIndex - 1, count)];
            var centerItem = _catalog[_catalogIndex];
            var rightItem = _catalog[Mod(_catalogIndex + 1, count)];

            _leftTitle.Text = leftItem.Title;
            _leftDesc.Text = leftItem.Description;
            _centerTitle.Text = centerItem.Title;
            _centerDesc.Text = centerItem.Description;
            _rightTitle.Text = rightItem.Title;
            _rightDesc.Text = rightItem.Description;

            string marquee = string.IsNullOrWhiteSpace(centerItem.Description)
                ? string.Format("[{0}]  {1}", CurrentFolderName, centerItem.Title)
                : string.Format("[{0}]  {1}  —  {2}", CurrentFolderName, centerItem.Title, centerItem.Description);
            _background.SetMarquee(marquee);
        }

        private void InitRotateSound()
        {
            string wavPath = System.IO.Path.Combine(execPath, "rotate.wav");
            if (File.Exists(wavPath))
            {
                try
                {
                    _rotatePlayer = new SoundPlayer(wavPath);
                    _rotatePlayer.LoadAsync();
                    _hasRotateSound = true;
                }
                catch { }
            }
        }

        private void PlayRotateSfx()
        {
            if (!_hasRotateSound || _rotatePlayer == null) return;
            try { _rotatePlayer.Play(); } catch { }
        }

        private void BuildBGM()
        {
            _bgm = new MediaElement
            {
                LoadedBehavior = MediaState.Manual,
                UnloadedBehavior = MediaState.Close,
                Volume = 0.5,
                Width = 0,
                Height = 0,
                Visibility = Visibility.Collapsed
            };
            string[] exts = { "bgm.flac", "bgm.mp3", "bgm.wav", "bgm.aac", "bgm.ogg", "bgm.opus" };
            string found = exts.Select(name => System.IO.Path.Combine(execPath, name)).FirstOrDefault(File.Exists);
            if (found != null)
            {
                _bgm.Source = new Uri(found, UriKind.Absolute);
                _bgm.MediaEnded += (s, e) =>
                {
                    if (!_isClosing)
                    {
                        _bgm.Position = TimeSpan.Zero;
                        _bgm.Play();
                    }
                };
            }
            _mainGrid.Children.Add(_bgm);
        }

        private async Task FadeOutAndStopAsync(int durationMs = 600)
        {
            if (_bgm == null || _bgm.Source == null) return;
            try
            {
                double startVol = _bgm.Volume;
                const int steps = 15;
                int stepMs = Math.Max(10, durationMs / steps);
                for (int i = 1; i <= steps; i++)
                {
                    _bgm.Volume = Math.Max(0.0, startVol * (1.0 - (double)i / steps));
                    await Task.Delay(stepMs);
                }
                _bgm.Volume = 0.0;
                _bgm.Stop();
            }
            catch { }
        }

        // ---- Wheel menu bridge (WaccaWedgeMenu) ----
        private WaccaWedgeMenu _wedgeMenu;
        private int _arrowMode = 0;

        public bool WheelIsOpen() { return (_wedgeMenu != null && _wedgeMenu.IsOpen) || (_sortOverlay != null && _sortOverlay.IsOpen); }

        /// <summary>Indique si la superposition de tri est ouverte (prioritaire sur le menu en coin).</summary>
        public bool SortOverlayIsOpen() { return _sortOverlay != null && _sortOverlay.IsOpen; }

        public void OpenWheel(int mode)
        {
            _arrowMode = mode;
            if (!WaccaMenuData.IsModeImplemented(mode)) return;
            EnsureWedgeMenu();
            _wedgeMenu.SetWaccaMode(_isWaccaMode);
            _wedgeMenu.ConfigureFromSpec(WaccaMenuData.Build(mode, CurrentValueForMode(mode), _intervalSet));
            _wedgeMenu.Show();
            if (_background != null) _background.SetArrowsVisible(false);
        }

        public void WheelStep(int dir)
        {
            if (SortOverlayIsOpen()) { _sortOverlay.Step(dir); return; }
            if (_wedgeMenu != null)
            {
                _wedgeMenu.Step(dir);
                // Étape 7.3 : garder l'anneau LED LilyConsole synchronisé avec l'option
                // actuellement surlignée dans le sous-menu Réglages.
                if (_wedgeMenu.IsOpen) SyncRingLedForSelection(_wedgeMenu.SelectedIndex);
            }
        }

        public void WheelConfirm()
        {
            if (SortOverlayIsOpen()) { _sortOverlay.Confirm(); return; }
            if (_wedgeMenu == null) return;
            ApplyWedgeChoice(_wedgeMenu.SelectedIndex);
            _wedgeMenu.Hide();
            ShowSettingsModeBadge(false);
        }

        /// <summary>Étape 7 : annule l'overlay ouvert en priorité (tri, puis menu en coin).</summary>
        public void WheelCancel()
        {
            if (SortOverlayIsOpen()) { _sortOverlay.Cancel(); return; }
            if (_wedgeMenu != null && _wedgeMenu.IsOpen)
            {
                _wedgeMenu.Hide();
                ShowSettingsModeBadge(false);
            }
        }

        private void EnsureWedgeMenu()
        {
            if (_wedgeMenu != null) return;
            _wedgeMenu = new WaccaWedgeMenu();
            _wedgeMenu.Confirmed += idx =>
            {
                ApplyWedgeChoice(idx);
                _wedgeMenu.Hide();
                ShowSettingsModeBadge(false);
            };
            _wedgeMenu.Cancelled += () =>
            {
                _wedgeMenu.Hide();
                ShowSettingsModeBadge(false);
            };
            _wedgeMenu.DefaultRequested += () =>
            {
                ApplyWedgeChoice(WaccaMenuData.GetDefaultValue(_arrowMode));
                _wedgeMenu.Hide();
                ShowSettingsModeBadge(false);
            };
            _wedgeMenu.SourceSwitchRequested += waccaMode =>
            {
                LoadFolder(waccaMode);
                ParamStoredInRam.IsWaccaMode = _isWaccaMode;
                SaveConfig();
            };
            _sceneCanvas.Children.Add(_wedgeMenu);
            // ÉTAPE 2 : sur un Canvas, HorizontalAlignment=Stretch ne résout PAS la taille ->
            // le Viewbox (D=560) s'affichait brut en (0,0) avec son centre en (280,280).
            // On force une boîte 1000x1000 ancrée en (0,0) ; Stretch=Uniform centre alors le
            // disque 560x560 EXACTEMENT en (500,500) et le remplit. ZIndex 500 = au-dessus de
            // TOUT l'écran principal (Settings/Wacca/Version/cards/Retour/Trier/決定/wedges/marquee).
            _wedgeMenu.Width = 1000;
            _wedgeMenu.Height = 1000;
            Canvas.SetLeft(_wedgeMenu, 0);
            Canvas.SetTop(_wedgeMenu, 0);
            _wedgeMenu.HorizontalAlignment = HorizontalAlignment.Left;
            _wedgeMenu.VerticalAlignment = VerticalAlignment.Top;
            Panel.SetZIndex(_wedgeMenu, 500);
            _wedgeMenu.Hide();
        }

        // ---- Live hardware state (updated by WaccaCircle's input loop) ----
        public static int LedAnimation = 0;
        public static int Volume = 100;
        public static int DelayMs = 10;
        public static int Brightness = 100;
        public static int AnimationSpeed = 0;
        private static int _intervalSet = 5;

        /// <summary>Brightness 0-100 -> the LED "stamp" tint used by the background.</summary>
        /// <summary>
        /// Brightness 0-100 scales the current theme accent (Wacca pink / Games lime)
        /// so the LED "stamp" tint stays consistent with the folder theme.
        /// </summary>
        private Color StampColorFor(int brightness)
        {
            Color accent = _isWaccaMode ? CyanAccent : CurrentGlowColor;
            double k = Clamp(brightness, 0, 100) / 100.0;
            return Color.FromRgb((byte)(accent.R * k), (byte)(accent.G * k), (byte)(accent.B * k));
        }


        /// <summary>
        /// Fire-and-forget an AutoHotKey helper (VolSet.ahk, ...). Silent when the
        /// script is missing so the UI never throws on machines without AHK.
        /// </summary>
        private static void RunAhkHelper(string script, string args = null)
        {
            try
            {
                string path = System.IO.Path.Combine(WaccaUi.AhkFolder, script);
                if (!System.IO.File.Exists(path)) return;
                Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = args ?? string.Empty,
                    UseShellExecute = true,
                    CreateNoWindow = true
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine("RunAhkHelper(" + script + ") failed: " + ex.Message);
            }
        }

        private int CurrentValueForMode(int mode)
        {
            switch (mode)
            {
                case 0: return Clamp(_catalogIndex, 0, Math.Max(0, _catalog.Count - 1));
                case 1: return LedAnimation;
                case 2: return Volume;
                case 3: return DelayMs;
                case 4: return Brightness;
                case 5: return AnimationSpeed;
                case 8: return _intervalSet;
                default: return 0;
            }
        }

        private void ApplyWedgeChoice(int index)
        {
            int value = WaccaMenuData.Apply(_arrowMode, index, _intervalSet);
            switch (_arrowMode)
            {
                case 0:
                    _catalogIndex = Clamp(value, 0, Math.Max(0, _catalog.Count - 1));
                    RefreshWheelVisuals(0, false);
                    break;
                case 1:
                    // The LED animation index is owned by WaccaColorStorage (shared with
                    // the hardware loop and persisted to JSON) - mirror it here.
                    LedAnimation = value;
                    WaccaCircle.WaccaColorStorage.animIndex = (sbyte)Clamp(value, 0, 127);
                    WaccaCircle.WaccaTable.UpdateMyAnimBasedOnList();
                    if (_background != null) _background.SetRingTint(value / 100.0);
                    break;
                case 2:
                    Volume = value;
                    // Volume is applied by the external VolSet.ahk helper (same as the wheel).
                    RunAhkHelper("VolSet.ahk", Volume.ToString());
                    break;
                case 3: DelayMs = value; break;
                case 4:
                    Brightness = value;
                    if (_background != null) _background.SetStampColor(StampColorFor(value));
                    break;
                case 5:
                    AnimationSpeed = value;
                    // The LED ring rotation speed is the only animation the UI owns:
                    // menu index 0 (slowest) -> 12 s per turn, 10 (fastest) -> 1.2 s.
                    if (_background != null)
                        _background.SetRingSpeed(12.0 - Clamp(value, 0, 10) * 1.08);
                    break;
                case 8:
                    _intervalSet = value;
                    if (_background != null) _background.SetMarquee("PAS / STEP: " + value);
                    break;
            }
        }

        public void RotateLeft() { PlayRotateSfx(); RotateWheel(-1); }
        public void RotateRight() { PlayRotateSfx(); RotateWheel(1); }

        /// <summary>Center slot pressed: launch the highlighted entry.</summary>
        public void Launch()
        {
            if (_catalog.Count == 0 || _catalogIndex < 0 || _catalogIndex >= _catalog.Count) return;
            string exe = _catalog[_catalogIndex].ExePath;
            if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe)) return;
            try
            {
                TriggerConfirmFlash();
                Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    WorkingDirectory = System.IO.Path.GetDirectoryName(exe),
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur lancement : " + ex.Message);
            }
        }

        public async void CloseTheApp()
        {
            if (_isClosing) return;
            _isClosing = true;
            Hide();
            if (_background != null) _background.Stop();
            await FadeOutAndStopAsync(600);
            if (Application.Current != null) Application.Current.Shutdown();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            // ÉTAPE 7 : si une superposition (tri / menu en coin) est ouverte, les flèches
            // parcourent ses options, Entrée confirme, Échap la ferme d'abord.
            if (WheelIsOpen())
            {
                if (e.Key == Key.Left) { WheelStep(-1); e.Handled = true; }
                else if (e.Key == Key.Right) { WheelStep(1); e.Handled = true; }
                else if (e.Key == Key.Enter) { WheelConfirm(); e.Handled = true; }
                else if (e.Key == Key.Escape) { WheelCancel(); e.Handled = true; }
                return;
            }

            if (e.Key == Key.Left) RotateLeft();
            else if (e.Key == Key.Right) RotateRight();
            else if (e.Key == Key.Enter) Launch();
            else if (e.Key == Key.Escape) CloseTheApp();
            else if (e.Key == Key.Tab) { ToggleGameFolder(); e.Handled = true; }
            else if (e.Key == Key.RightShift) LoadFolder(_isWaccaMode);
        }

        private static void Place(UIElement el, double x, double y) { Canvas.SetLeft(el, x); Canvas.SetTop(el, y); }
        private static SolidColorBrush FreezeBrush(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        private static int Mod(int value, int modulus) { int r = value % modulus; return r < 0 ? r + modulus : r; }
        private static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
    }
}
