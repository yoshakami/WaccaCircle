using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Newtonsoft.Json;
using WaccaCircle;
using ShapePath = System.Windows.Shapes.Path;

namespace SpinWheelApp
{
    public class WaccaCircleLauncher
    {
        [STAThread]
        public static Application Main(MainWindow mainWindow, Application previousApp = null)
        {
            var app = Application.Current ?? previousApp ?? new Application();
            app.ShutdownMode = ShutdownMode.OnMainWindowClose;
            if (!app.Dispatcher.HasShutdownStarted && mainWindow != null)
            {
                app.Run(mainWindow);
            }
            return app;
        }
    }

    public class GameEntry
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public int AppNumber { get; set; }
    }

    public class ParamWrittenInTheJson
    {
        public Dictionary<string, GameEntry> Games { get; set; }
        public Dictionary<string, GameEntry> Wacca { get; set; }
        public WaccaColor TitleWaccaColor { get; set; }
        public WaccaColor DescriptionWaccaColor { get; set; }
        public string FontFamily { get; set; }
        public string WaccaReversePath { get; set; }
    }

    public static class ParamStoredInRam
    {
        public static WaccaColor TitleWaccaColor = new WaccaColor(0, 0, 1);          // Blanc
        public static WaccaColor DescriptionWaccaColor = new WaccaColor(195, 0.72, 1); // Cyan clair

        public static string FontFamily = "Segoe UI";

        // Listes synchronisées sur le dossier actif (compatibilité avec WaccaCircle.cs / outils externes)
        public static List<string> Titles = new List<string>();
        public static List<string> Descriptions = new List<string>();
        public static List<int> AppNumber = new List<int>();
        public static List<string> FileNames = new List<string>();

        // Métadonnées séparées pour "Games" et "Wacca" (persistées dans WaccaCircleLauncher.json)
        public static Dictionary<string, GameEntry> GamesEntries =
            new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);
        public static Dictionary<string, GameEntry> WaccaEntries =
            new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);

        public static string WaccaReversePath = null;
    }

    /// <summary>
    /// Fond 100 % vectoriel inspiré de la borne WACCA :
    ///   - Zéro vidéo MP4, zéro overlay PNG, zéro effet raster flou coûteux
    ///   - Halo néon obtenu par superposition de traits vectoriels semi-transparents (gelés)
    ///   - Anneau segmenté de 60 zones LED (fidèle au matériel WACCA)
    ///   - Animations 100 % GPU (RotateTransform / ScaleTransform / TranslateTransform / Opacity)
    ///     ciblant directement les UIElement (aucune erreur de NameScope WPF)
    /// </summary>
    internal sealed class WaccaVectorBackground : Canvas
    {
        public const double DesignW = 1000.0;
        public const double DesignH = 1000.0;
        public const double CenterX = 500.0;
        public const double CenterY = 500.0;
        public const double OuterRingRadius = 482.0;
        public const double SegmentOuterRadius = 472.0;
        public const double SegmentInnerRadius = 446.0;
        public const double InnerRingRadius = 439.0;
        public const double InnerClipRadius = 434.0;
        public const double WheelCenterY = 478.0;
        private const double MarqueeViewportWidth = 356.0;

        private readonly Ellipse _outerGlowWide;
        private readonly Ellipse _outerGlowMid;
        private readonly Ellipse _outerRingCore;
        private readonly Ellipse _innerRingCore;
        private readonly Ellipse _ambientSpotlight;
        private readonly Canvas _segmentRingLayer;
        private readonly Canvas _arcRingLayer;
        private readonly ShapePath[] _segmentPaths = new ShapePath[60];
        private readonly ShapePath _accentArcA;
        private readonly ShapePath _accentArcB;
        private readonly Ellipse _centerHalo;
        private readonly Border _marqueePill;
        private readonly Canvas _marqueeTrack;
        private readonly TextBlock _marqueeTextA;
        private readonly TextBlock _marqueeTextB;

        private readonly ScaleTransform _spotlightScale = new ScaleTransform(1.0, 1.0, CenterX, WheelCenterY);

        private Storyboard _ambientStoryboard;
        private Storyboard _marqueeStoryboard;
        private bool _isPaused = false;
        private Color _currentPrimary;
        private Color _currentSecondary;

        public WaccaVectorBackground()
        {
            Width = DesignW;
            Height = DesignH;
            Background = Brushes.Transparent;
            IsHitTestVisible = false;
            ClipToBounds = true;

            _currentPrimary = Color.FromRgb(0xB8, 0xFF, 0x26);
            _currentSecondary = Color.FromRgb(0x23, 0xC4, 0xE0);

            // 1. Disque de fond dégradé radial (gelé)
            var bgFill = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.48),
                GradientOrigin = new Point(0.5, 0.45),
                RadiusX = 0.56,
                RadiusY = 0.56
            };
            bgFill.GradientStops.Add(new GradientStop(Color.FromRgb(0x16, 0x13, 0x38), 0.00));
            bgFill.GradientStops.Add(new GradientStop(Color.FromRgb(0x0B, 0x0B, 0x22), 0.62));
            bgFill.GradientStops.Add(new GradientStop(Color.FromRgb(0x04, 0x04, 0x10), 1.00));
            bgFill.Freeze();

            var baseDisc = new Ellipse
            {
                Width = OuterRingRadius * 2.0,
                Height = OuterRingRadius * 2.0,
                Fill = bgFill
            };
            SetPos(baseDisc, CenterX - OuterRingRadius, CenterY - OuterRingRadius);
            Children.Add(baseDisc);

            // 2. Halo néon multicouche autour de l'anneau externe (100 % vectoriel)
            _outerGlowWide = MakeRing(OuterRingRadius + 4.0, 18.0, FreezeColor(Color.FromArgb(0x20, 0xB8, 0xFF, 0x26)));
            _outerGlowMid = MakeRing(OuterRingRadius, 9.0, FreezeColor(Color.FromArgb(0x48, 0xB8, 0xFF, 0x26)));
            _outerRingCore = MakeRing(OuterRingRadius, 3.0, FreezeColor(Color.FromArgb(0xF0, 0xDF, 0xFF, 0xA8)));
            Children.Add(_outerGlowWide);
            Children.Add(_outerGlowMid);
            Children.Add(_outerRingCore);

            // 3. Grille radiale subtile et anneaux décoratifs internes (statiques, gelés)
            var gridGroup = new GeometryGroup();
            double[] guideRadii = { 165, 250, 336, 405 };
            foreach (double r in guideRadii)
                gridGroup.Children.Add(new EllipseGeometry(new Point(CenterX, CenterY), r, r));
            for (int k = 0; k < 12; k++)
            {
                double ang = (k * 30.0) * Math.PI / 180.0;
                double x1 = CenterX + Math.Cos(ang) * 165.0;
                double y1 = CenterY + Math.Sin(ang) * 165.0;
                double x2 = CenterX + Math.Cos(ang) * (InnerClipRadius - 2.0);
                double y2 = CenterY + Math.Sin(ang) * (InnerClipRadius - 2.0);
                gridGroup.Children.Add(new LineGeometry(new Point(x1, y1), new Point(x2, y2)));
            }
            gridGroup.Freeze();

            Children.Add(new ShapePath
            {
                Data = gridGroup,
                Stroke = FreezeColor(Color.FromArgb(0x1E, 0x9C, 0xB8, 0xFF)),
                StrokeThickness = 1.0
            });

            // 4. Anneau segmenté de 60 zones LED (pur vecteur, net en 4K)
            _segmentRingLayer = new Canvas
            {
                Width = DesignW,
                Height = DesignH,
                RenderTransform = new RotateTransform(0, CenterX, CenterY)
            };
            double stepDeg = 360.0 / 60.0;
            for (int i = 0; i < 60; i++)
            {
                double a0 = (i * stepDeg) + 0.8;
                double a1 = ((i + 1) * stepDeg) - 0.8;
                var segGeo = BuildArcBandGeometry(CenterX, CenterY, SegmentInnerRadius, SegmentOuterRadius, a0, a1);
                segGeo.Freeze();

                var p = new ShapePath
                {
                    Data = segGeo,
                    Fill = FreezeColor(Color.FromArgb(0xAA, 0x23, 0xC4, 0xE0)),
                    SnapsToDevicePixels = false
                };
                _segmentPaths[i] = p;
                _segmentRingLayer.Children.Add(p);
            }
            Children.Add(_segmentRingLayer);

            // 5. Arcs orbitaux secondaires (contre-rotation lente GPU)
            _arcRingLayer = new Canvas
            {
                Width = DesignW,
                Height = DesignH,
                RenderTransform = new RotateTransform(0, CenterX, CenterY)
            };
            _accentArcA = new ShapePath
            {
                Data = BuildArcBandGeometry(CenterX, CenterY, 412, 419, -28, 72),
                Fill = FreezeColor(Color.FromArgb(0xB8, 0x23, 0xC4, 0xE0))
            };
            _accentArcB = new ShapePath
            {
                Data = BuildArcBandGeometry(CenterX, CenterY, 412, 419, 152, 252),
                Fill = FreezeColor(Color.FromArgb(0xB8, 0xB8, 0xFF, 0x26))
            };
            _arcRingLayer.Children.Add(_accentArcA);
            _arcRingLayer.Children.Add(_accentArcB);
            Children.Add(_arcRingLayer);

            // 6. Anneau interne net délimitant la scène de la roue
            _innerRingCore = MakeRing(InnerRingRadius, 2.2, FreezeColor(Color.FromArgb(0xAA, 0xD8, 0xE8, 0xFF)));
            Children.Add(_innerRingCore);

            // 7. Projecteur radial respirant derrière la vignette carrée centrale
            _ambientSpotlight = new Ellipse
            {
                Width = 420.0,
                Height = 420.0,
                RenderTransform = _spotlightScale
            };
            SetPos(_ambientSpotlight, CenterX - 210.0, WheelCenterY - 210.0);
            Children.Add(_ambientSpotlight);

            // 8. Halo géométrique juste derrière la vignette centrale
            _centerHalo = new Ellipse
            {
                Width = 266.0,
                Height = 266.0,
                StrokeThickness = 2.0,
                StrokeDashArray = new DoubleCollection { 6, 4 }
            };
            SetPos(_centerHalo, CenterX - 133.0, WheelCenterY - 133.0);
            Children.Add(_centerHalo);

            // 9. Bandeau défilant vectoriel en bas (marquee GPU sans allocation frame par frame)
            _marqueeTrack = new Canvas
            {
                Height = 30.0,
                RenderTransform = new TranslateTransform(0, 0)
            };
            _marqueeTextA = CreateMarqueeLabel();
            _marqueeTextB = CreateMarqueeLabel();
            _marqueeTrack.Children.Add(_marqueeTextA);
            _marqueeTrack.Children.Add(_marqueeTextB);

            var marqueeClip = new RectangleGeometry(new Rect(0, 0, MarqueeViewportWidth, 30), 6, 6);
            marqueeClip.Freeze();

            var marqueeViewport = new Canvas
            {
                Width = MarqueeViewportWidth,
                Height = 30,
                Clip = marqueeClip
            };
            marqueeViewport.Children.Add(_marqueeTrack);

            _marqueePill = new Border
            {
                Width = 380,
                Height = 30,
                CornerRadius = new CornerRadius(15),
                Background = FreezeColor(Color.FromArgb(0xC8, 0x0A, 0x0C, 0x22)),
                BorderThickness = new Thickness(1.4),
                BorderBrush = FreezeColor(Color.FromArgb(0x90, 0x23, 0xC4, 0xE0)),
                Child = new Grid { Children = { marqueeViewport } }
            };
            SetPos(_marqueePill, CenterX - 190.0, 804.0);
            Children.Add(_marqueePill);

            ApplyPalette(_currentPrimary, _currentSecondary);
            StartAmbientAnimations();
        }

        public void SetFontFamily(FontFamily family)
        {
            if (family == null) return;
            _marqueeTextA.FontFamily = family;
            _marqueeTextB.FontFamily = family;
        }

        public void SetPalette(Color primary, Color secondary)
        {
            _currentPrimary = primary;
            _currentSecondary = secondary;
            ApplyPalette(primary, secondary);
        }

        private void ApplyPalette(Color primary, Color secondary)
        {
            _outerGlowWide.Stroke = FreezeColor(Color.FromArgb(0x22, primary.R, primary.G, primary.B));
            _outerGlowMid.Stroke = FreezeColor(Color.FromArgb(0x52, primary.R, primary.G, primary.B));
            _outerRingCore.Stroke = FreezeColor(Color.FromArgb(0xEC, Mix(primary.R, 255, 0.55), Mix(primary.G, 255, 0.55), Mix(primary.B, 255, 0.55)));
            _innerRingCore.Stroke = FreezeColor(Color.FromArgb(0xB4, Mix(secondary.R, 255, 0.40), Mix(secondary.G, 255, 0.40), Mix(secondary.B, 255, 0.40)));
            _accentArcA.Fill = FreezeColor(Color.FromArgb(0xCC, secondary.R, secondary.G, secondary.B));
            _accentArcB.Fill = FreezeColor(Color.FromArgb(0xCC, primary.R, primary.G, primary.B));
            _centerHalo.Stroke = FreezeColor(Color.FromArgb(0x66, primary.R, primary.G, primary.B));
            _marqueePill.BorderBrush = FreezeColor(Color.FromArgb(0x9A, secondary.R, secondary.G, secondary.B));

            var spot = new RadialGradientBrush
            {
                Center = new Point(0.5, 0.5),
                GradientOrigin = new Point(0.5, 0.5),
                RadiusX = 0.5,
                RadiusY = 0.5
            };
            spot.GradientStops.Add(new GradientStop(Color.FromArgb(0x46, primary.R, primary.G, primary.B), 0.00));
            spot.GradientStops.Add(new GradientStop(Color.FromArgb(0x22, secondary.R, secondary.G, secondary.B), 0.55));
            spot.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, secondary.R, secondary.G, secondary.B), 1.00));
            spot.Freeze();
            _ambientSpotlight.Fill = spot;

            // Dégradé cyclique vectoriel lisse sur les 60 zones LED (sans rouge/bleu pur agressif)
            for (int i = 0; i < 60; i++)
            {
                double phase = 0.5 + 0.5 * Math.Sin((i / 60.0) * Math.PI * 4.0);
                Color c = Color.FromArgb(
                    (byte)(0x78 + (int)(0x68 * phase)),
                    Mix(secondary.R, primary.R, phase),
                    Mix(secondary.G, primary.G, phase),
                    Mix(secondary.B, primary.B, phase));
                _segmentPaths[i].Fill = FreezeColor(c);
            }
        }

        public void PulseSelection()
        {
            if (_isPaused) return;
            var anim = new DoubleAnimation(1.16, 1.0, TimeSpan.FromMilliseconds(220))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            _spotlightScale.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
            _spotlightScale.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
        }

        public void SetMarquee(string text)
        {
            string value = text ?? string.Empty;
            _marqueeTextA.Text = value;
            _marqueeTextB.Text = string.Empty;

            if (_marqueeStoryboard != null)
            {
                _marqueeStoryboard.Stop(this);
                _marqueeStoryboard = null;
            }

            var tt = _marqueeTrack.RenderTransform as TranslateTransform;
            if (tt != null)
            {
                tt.BeginAnimation(TranslateTransform.XProperty, null);
                tt.X = 0.0;
            }

            _marqueeTextA.Measure(new Size(double.PositiveInfinity, 30));
            double textW = _marqueeTextA.DesiredSize.Width;

            if (textW <= MarqueeViewportWidth - 8.0)
            {
                Canvas.SetLeft(_marqueeTextA, (MarqueeViewportWidth - textW) / 2.0);
                Canvas.SetTop(_marqueeTextA, 4.0);
                return;
            }

            const double gap = 64.0;
            double span = textW + gap;
            _marqueeTextB.Text = value;
            Canvas.SetLeft(_marqueeTextA, 0.0);
            Canvas.SetTop(_marqueeTextA, 4.0);
            Canvas.SetLeft(_marqueeTextB, span);
            Canvas.SetTop(_marqueeTextB, 4.0);

            double durationSec = Math.Max(5.5, span / 52.0);
            var scrollAnim = new DoubleAnimation(0.0, -span, TimeSpan.FromSeconds(durationSec))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            // Cible l'UIElement (_marqueeTrack) pour éviter toute erreur WPF de NameScope sur Transform
            Storyboard.SetTarget(scrollAnim, _marqueeTrack);
            Storyboard.SetTargetProperty(scrollAnim, new PropertyPath("(UIElement.RenderTransform).(TranslateTransform.X)"));

            _marqueeStoryboard = new Storyboard();
            _marqueeStoryboard.Children.Add(scrollAnim);
            _marqueeStoryboard.Begin(this, true);
            if (_isPaused) _marqueeStoryboard.Pause(this);
        }

        private void StartAmbientAnimations()
        {
            _ambientStoryboard = new Storyboard();

            var segSpin = new DoubleAnimation(0.0, 360.0, TimeSpan.FromSeconds(46.0))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            Storyboard.SetTarget(segSpin, _segmentRingLayer);
            Storyboard.SetTargetProperty(segSpin, new PropertyPath("(UIElement.RenderTransform).(RotateTransform.Angle)"));
            _ambientStoryboard.Children.Add(segSpin);

            var arcSpin = new DoubleAnimation(360.0, 0.0, TimeSpan.FromSeconds(28.0))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            Storyboard.SetTarget(arcSpin, _arcRingLayer);
            Storyboard.SetTargetProperty(arcSpin, new PropertyPath("(UIElement.RenderTransform).(RotateTransform.Angle)"));
            _ambientStoryboard.Children.Add(arcSpin);

            var glowPulse = new DoubleAnimation(0.55, 1.0, TimeSpan.FromSeconds(2.4))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Storyboard.SetTarget(glowPulse, _outerGlowMid);
            Storyboard.SetTargetProperty(glowPulse, new PropertyPath(UIElement.OpacityProperty));
            _ambientStoryboard.Children.Add(glowPulse);

            var haloFade = new DoubleAnimation(0.32, 0.86, TimeSpan.FromSeconds(1.9))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            Storyboard.SetTarget(haloFade, _centerHalo);
            Storyboard.SetTargetProperty(haloFade, new PropertyPath(UIElement.OpacityProperty));
            _ambientStoryboard.Children.Add(haloFade);

            _ambientStoryboard.Begin(this, true);
        }

        public bool TogglePause()
        {
            _isPaused = !_isPaused;
            if (_ambientStoryboard != null)
            {
                if (_isPaused) _ambientStoryboard.Pause(this);
                else _ambientStoryboard.Resume(this);
            }
            if (_marqueeStoryboard != null)
            {
                if (_isPaused) _marqueeStoryboard.Pause(this);
                else _marqueeStoryboard.Resume(this);
            }
            return _isPaused;
        }

        public void Stop()
        {
            if (_ambientStoryboard != null)
            {
                _ambientStoryboard.Stop(this);
                _ambientStoryboard = null;
            }
            if (_marqueeStoryboard != null)
            {
                _marqueeStoryboard.Stop(this);
                _marqueeStoryboard = null;
            }
        }

        private static TextBlock CreateMarqueeLabel()
        {
            return new TextBlock
            {
                Text = string.Empty,
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = FreezeColor(Color.FromRgb(0xEC, 0xF4, 0xFF)),
                TextWrapping = TextWrapping.NoWrap
            };
        }

        private static Ellipse MakeRing(double radius, double thickness, Brush stroke)
        {
            var e = new Ellipse
            {
                Width = radius * 2.0,
                Height = radius * 2.0,
                Stroke = stroke,
                StrokeThickness = thickness
            };
            SetPos(e, CenterX - radius, CenterY - radius);
            return e;
        }

        private static Geometry BuildArcBandGeometry(double cx, double cy, double rIn, double rOut, double startDeg, double endDeg)
        {
            double s = startDeg * Math.PI / 180.0;
            double e = endDeg * Math.PI / 180.0;
            bool large = (endDeg - startDeg) > 180.0;

            var p1 = new Point(cx + rOut * Math.Cos(s), cy + rOut * Math.Sin(s));
            var p2 = new Point(cx + rOut * Math.Cos(e), cy + rOut * Math.Sin(e));
            var p3 = new Point(cx + rIn * Math.Cos(e), cy + rIn * Math.Sin(e));
            var p4 = new Point(cx + rIn * Math.Cos(s), cy + rIn * Math.Sin(s));

            var g = new StreamGeometry();
            using (var ctx = g.Open())
            {
                ctx.BeginFigure(p1, true, true);
                ctx.ArcTo(p2, new Size(rOut, rOut), 0, large, SweepDirection.Clockwise, true, false);
                ctx.LineTo(p3, true, false);
                ctx.ArcTo(p4, new Size(rIn, rIn), 0, large, SweepDirection.Counterclockwise, true, false);
            }
            g.Freeze();
            return g;
        }

        private static byte Mix(byte a, byte b, double t)
        {
            double val = a + (b - a) * t;
            if (val < 0) return 0;
            if (val > 255) return 255;
            return (byte)val;
        }

        private static SolidColorBrush FreezeColor(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static void SetPos(UIElement el, double left, double top)
        {
            Canvas.SetLeft(el, left);
            Canvas.SetTop(el, top);
        }
    }

    public partial class MainWindow : Window
    {
        private static readonly string execPath =
            System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location)
            ?? AppDomain.CurrentDomain.BaseDirectory;

        public static readonly string configName = System.IO.Path.Combine(execPath, "WaccaCircleLauncher.json");
        private static readonly string gamesPath = System.IO.Path.Combine(execPath, "Games");
        private static readonly string waccaPath = System.IO.Path.Combine(execPath, "Wacca");

        private static readonly string[] imageExtensions =
            { ".bmp", ".png", ".jpg", ".jpeg", ".gif", ".ico", ".tif", ".tiff" };
        private static readonly string[] gameExtensions =
            { ".bat", ".exe", ".vbs", ".ahk", ".lnk" };

        // ---- État public compatible avec WaccaCircle.cs ----
        public static int current = 0;
        public static List<int> wheelAppNumber = new List<int>();
        public static WaccaWedgeMenu wheel;

        /// <summary>Délégué optionnel permettant à WaccaCircle.cs d'appliquer directement les valeurs d'arrowMode.</summary>
        public Action<int, int> ArrowModeApplied;

        private enum MenuKind
        {
            None,
            ArrowMode,
            QuickWheel
        }

        private sealed class CatalogItem
        {
            public string FileKey;
            public string ExePath;
            public string ImagePath;
            public string Title;
            public string Description;
            public int AppNumber;
            public BitmapSource Thumbnail;
        }

        private sealed class CachedThumb
        {
            public DateTime LastWriteUtc;
            public BitmapSource Bitmap;
        }

        private sealed class WheelSlot
        {
            public UIElement Root;
            public Border OuterGlow;
            public Border OuterBorder;
            public Image Img;
            public UIElement Placeholder;
            public TranslateTransform Translate;
            public ScaleTransform Scale;
        }

        private sealed class MiniSlot
        {
            public Border Frame;
            public Image Img;
        }

        // Constantes géométriques vérifiées : tous les slots visibles (1..5) tiennent dans InnerClipRadius (434)
        private const int SlotCount = 7;
        private const int CenterSlotIndex = 3;
        private const double BaseThumbSize = 216.0;
        private const double WheelY = WaccaVectorBackground.WheelCenterY;

        private static readonly double[] SlotX = { -70.0, 140.0, 282.0, 500.0, 718.0, 860.0, 1070.0 };
        private static readonly double[] SlotScale = { 0.38, 0.44, 0.66, 1.00, 0.66, 0.44, 0.38 };
        private static readonly double[] SlotOpacity = { 0.00, 0.56, 0.90, 1.00, 0.90, 0.56, 0.00 };
        private static readonly int[] SlotZ = { 1, 5, 15, 30, 15, 5, 1 };

        // Palettes néon (aucun rouge/bleu pur agressif)
        private static readonly Color GamesPrimary = Color.FromRgb(0xB8, 0xFF, 0x26);
        private static readonly Color GamesSecondary = Color.FromRgb(0x23, 0xC4, 0xE0);
        private static readonly Color WaccaPrimary = Color.FromRgb(0xFF, 0x2D, 0x8F);
        private static readonly Color WaccaSecondary = Color.FromRgb(0x9E, 0x4B, 0xFF);
        private static readonly Color SwitchIdleGamesBg = Color.FromArgb(0xDC, 0x0F, 0x18, 0x3A);
        private static readonly Color SwitchHoverGamesBg = Color.FromArgb(0xEE, 0x18, 0x38, 0x60);
        private static readonly Color SwitchIdleWaccaBg = Color.FromArgb(0xDC, 0x2E, 0x0B, 0x2C);
        private static readonly Color SwitchHoverWaccaBg = Color.FromArgb(0xEE, 0x4E, 0x14, 0x40);

        private readonly List<CatalogItem> _catalog = new List<CatalogItem>();
        private readonly List<CatalogItem> _baseCatalog = new List<CatalogItem>();
        private readonly Dictionary<string, CachedThumb> _thumbCache =
            new Dictionary<string, CachedThumb>(StringComparer.OrdinalIgnoreCase);

        private readonly WheelSlot[] _slots = new WheelSlot[SlotCount];
        private readonly MiniSlot[] _miniSlots = new MiniSlot[SlotCount];

        private Grid _mainGrid;
        private Canvas _sceneCanvas;
        private WaccaVectorBackground _background;
        private Canvas _wheelClipLayer;
        private Canvas _miniLayer;
        private Canvas _thumbLayer;
        private Border _emptyOverlay;
        private TextBlock _emptyText;

        private Border _modeBadge;
        private TextBlock _modeBadgeText;
        private Border _switchButton;
        private TextBlock _switchText;
        private Border _launchButton;
        private TextBlock _launchText;
        private bool _isWaccaMode = false;

        private Border _leftPlateAccent, _centerPlateAccent, _rightPlateAccent;
        private TextBlock _leftTitle, _leftDesc;
        private TextBlock _centerTitle, _centerDesc;
        private TextBlock _rightTitle, _rightDesc;
        private SolidColorBrush _titleBrush;
        private SolidColorBrush _descBrush;

        private MediaElement _bgm;
        private SoundPlayer _rotatePlayer;
        private bool _hasRotateSound = false;
        private bool _isClosing = false;
        private bool _rescueModePressed = false;
        private bool _isRotating = false;
        private int _rotationGeneration = 0;
        private int _loadGeneration = 0;
        private int _catalogIndex = 0;

        // État unifié du menu radial (corrige le conflit currentMode vs currentWheelMode)
        private MenuKind _activeMenuKind = MenuKind.None;
        private int _activeArrowMode = -1;
        private int _activeQuickMode = -1;
        private string[] _activeQuickItems = null;
        private int _currentDifficultyIndex = 0;
        private int _currentIntervalSet = WaccaMenuData.DefaultInterval;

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
                Width = Math.Min(1080.0, screenW);
                Height = Math.Min(1600.0, screenH);
                Left = (screenW - Width) / 2.0;
                Top = Math.Max(0.0, (screenH - Height) / 2.0);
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
            UseLayoutRounding = true;

            LoadConfig();
            _titleBrush = FreezeBrush(ConvertWaccaColor(ParamStoredInRam.TitleWaccaColor, Colors.White));
            _descBrush = FreezeBrush(ConvertWaccaColor(ParamStoredInRam.DescriptionWaccaColor, Color.FromRgb(0x70, 0xD8, 0xFF)));

            InitRotateSound();
            BuildScene();
            BuildBGM();

            Loaded += (s, e) =>
            {
                InitWheelMenu();
                LoadFolder(false);
                if (_bgm != null && _bgm.Source != null)
                    _bgm.Play();
            };

            Closing += (s, e) =>
            {
                _isClosing = true;
                if (_background != null)
                    _background.Stop();
            };
        }

        // =====================================================================
        // CONFIGURATION JSON (rétrocompatible Games + nouveau bloc Wacca)
        // =====================================================================

        public static void SaveConfig()
        {
            try
            {
                var data = new ParamWrittenInTheJson
                {
                    Games = new Dictionary<string, GameEntry>(ParamStoredInRam.GamesEntries, StringComparer.OrdinalIgnoreCase),
                    Wacca = new Dictionary<string, GameEntry>(ParamStoredInRam.WaccaEntries, StringComparer.OrdinalIgnoreCase),
                    TitleWaccaColor = ParamStoredInRam.TitleWaccaColor ?? new WaccaColor(0, 0, 1),
                    DescriptionWaccaColor = ParamStoredInRam.DescriptionWaccaColor ?? new WaccaColor(195, 0.72, 1),
                    FontFamily = SafeFontName(ParamStoredInRam.FontFamily),
                    WaccaReversePath = ParamStoredInRam.WaccaReversePath
                };

                string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                string tmpPath = configName + ".tmp";
                File.WriteAllText(tmpPath, json);
                File.Copy(tmpPath, configName, true);
                File.Delete(tmpPath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur sauvegarde config : " + ex.Message);
            }
        }

        public static void LoadConfig()
        {
            ParamStoredInRam.FileNames.Clear();
            ParamStoredInRam.Titles.Clear();
            ParamStoredInRam.Descriptions.Clear();
            ParamStoredInRam.AppNumber.Clear();

            if (!File.Exists(configName))
            {
                SaveConfig();
                return;
            }

            try
            {
                string json = File.ReadAllText(configName);
                var data = JsonConvert.DeserializeObject<ParamWrittenInTheJson>(json);
                if (data == null)
                {
                    SaveConfig();
                    return;
                }

                ParamStoredInRam.TitleWaccaColor = data.TitleWaccaColor ?? new WaccaColor(0, 0, 1);
                ParamStoredInRam.DescriptionWaccaColor = data.DescriptionWaccaColor ?? new WaccaColor(195, 0.72, 1);
                ParamStoredInRam.FontFamily = SafeFontName(data.FontFamily);
                ParamStoredInRam.WaccaReversePath = data.WaccaReversePath;

                ParamStoredInRam.GamesEntries = data.Games != null
                    ? new Dictionary<string, GameEntry>(data.Games, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);

                ParamStoredInRam.WaccaEntries = data.Wacca != null
                    ? new Dictionary<string, GameEntry>(data.Wacca, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Échec lecture config (" + configName + ") : " + ex.Message);
                SaveConfig();
            }
        }

        // =====================================================================
        // CONSTRUCTION 100 % VECTORIELLE DE LA SCÈNE
        // =====================================================================

        private void BuildScene()
        {
            _mainGrid = new Grid { Background = Brushes.Black };
            Content = _mainGrid;

            _sceneCanvas = new Canvas
            {
                Width = WaccaVectorBackground.DesignW,
                Height = WaccaVectorBackground.DesignH,
                Background = Brushes.Transparent
            };

            var viewbox = new Viewbox
            {
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Child = _sceneCanvas
            };
            _mainGrid.Children.Add(viewbox);

            _background = new WaccaVectorBackground();
            _background.SetFontFamily(new FontFamily(SafeFontName(ParamStoredInRam.FontFamily)));
            Panel.SetZIndex(_background, 0);
            _sceneCanvas.Children.Add(_background);

            // Couche masquée par le disque interne
            _wheelClipLayer = new Canvas
            {
                Width = WaccaVectorBackground.DesignW,
                Height = WaccaVectorBackground.DesignH
            };
            var innerClip = new EllipseGeometry(
                new Point(WaccaVectorBackground.CenterX, WaccaVectorBackground.CenterY),
                WaccaVectorBackground.InnerClipRadius,
                WaccaVectorBackground.InnerClipRadius);
            innerClip.Freeze();
            _wheelClipLayer.Clip = innerClip;
            Panel.SetZIndex(_wheelClipLayer, 20);
            _sceneCanvas.Children.Add(_wheelClipLayer);

            _miniLayer = new Canvas
            {
                Width = WaccaVectorBackground.DesignW,
                Height = WaccaVectorBackground.DesignH
            };
            _thumbLayer = new Canvas
            {
                Width = WaccaVectorBackground.DesignW,
                Height = WaccaVectorBackground.DesignH
            };
            _wheelClipLayer.Children.Add(_miniLayer);
            _wheelClipLayer.Children.Add(_thumbLayer);

            BuildMiniStrip();
            BuildMainWheelSlots();
            BuildChevronButtons();
            BuildNameplates();
            BuildLaunchButton();
            BuildModeBadgeTopLeft();
            BuildSwitchButtonTopRight();
            BuildEmptyOverlay();
        }

        private void BuildMiniStrip()
        {
            double[] sizes = { 34, 38, 42, 52, 42, 38, 34 };
            double[] xs = { 348, 392, 442, 500, 558, 608, 652 };
            double[] ys = { 308, 300, 294, 288, 294, 300, 308 };
            double[] ops = { 0.62, 0.80, 0.94, 1.00, 0.94, 0.80, 0.62 };

            for (int i = 0; i < SlotCount; i++)
            {
                int offset = i - CenterSlotIndex;
                double s = sizes[i];
                bool isCenter = (offset == 0);

                var img = new Image { Stretch = Stretch.Uniform, SnapsToDevicePixels = true };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.Linear);

                var frame = new Border
                {
                    Width = s,
                    Height = s,
                    CornerRadius = new CornerRadius(4),
                    Background = FreezeBrush(Color.FromRgb(0x10, 0x10, 0x28)),
                    BorderThickness = new Thickness(isCenter ? 2.6 : 1.4),
                    BorderBrush = FreezeBrush(isCenter ? GamesPrimary : Color.FromArgb(0xB0, 0xC8, 0xD8, 0xFF)),
                    Opacity = ops[i],
                    ClipToBounds = true,
                    Child = img,
                    Cursor = Cursors.Hand
                };
                Place(frame, xs[i] - s / 2.0, ys[i] - s / 2.0);
                Panel.SetZIndex(frame, isCenter ? 10 : (5 - Math.Abs(offset)));

                int captured = offset;
                frame.MouseLeftButtonUp += (s2, e2) =>
                {
                    e2.Handled = true;
                    if (_catalog.Count == 0) return;
                    if (captured == 0) Launch();
                    else RotateWheel(captured);
                };

                _miniLayer.Children.Add(frame);
                _miniSlots[i] = new MiniSlot { Frame = frame, Img = img };
            }
        }

        private void BuildMainWheelSlots()
        {
            const double borderWCenter = 4.4;
            const double borderWSide = 2.6;
            const double trimWCenter = 2.4;
            const double trimWSide = 1.2;
            const double trimPad = 2.0;

            for (int i = 0; i < SlotCount; i++)
            {
                int offset = i - CenterSlotIndex;
                bool isCenter = (offset == 0);

                double imgSize = BaseThumbSize - 2.0 * ((isCenter ? borderWCenter : borderWSide) + (isCenter ? trimWCenter : trimWSide) + trimPad);
                var imgClip = new RectangleGeometry(new Rect(0, 0, imgSize, imgSize), 3, 3);
                imgClip.Freeze();

                var img = new Image
                {
                    Width = imgSize,
                    Height = imgSize,
                    Stretch = Stretch.Uniform,
                    Clip = imgClip,
                    SnapsToDevicePixels = true
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);

                var placeholder = BuildVectorThumbPlaceholder(imgSize);
                placeholder.Visibility = Visibility.Collapsed;

                var contentGrid = new Grid
                {
                    Width = imgSize,
                    Height = imgSize,
                    Background = FreezeBrush(Color.FromRgb(0x0B, 0x0A, 0x1D))
                };
                contentGrid.Children.Add(placeholder);
                contentGrid.Children.Add(img);

                var innerTrim = new Border
                {
                    CornerRadius = new CornerRadius(5),
                    BorderThickness = new Thickness(isCenter ? trimWCenter : trimWSide),
                    BorderBrush = FreezeBrush(isCenter ? Colors.White : Color.FromArgb(0x90, 0xA8, 0xBC, 0xEC)),
                    Background = FreezeBrush(Color.FromRgb(0x0D, 0x0C, 0x22)),
                    Padding = new Thickness(trimPad),
                    Child = contentGrid
                };

                var outer = new Border
                {
                    Width = BaseThumbSize,
                    Height = BaseThumbSize,
                    CornerRadius = new CornerRadius(8),
                    BorderThickness = new Thickness(isCenter ? borderWCenter : borderWSide),
                    BorderBrush = FreezeBrush(isCenter ? GamesPrimary : Color.FromArgb(0xD8, 0x52, 0x62, 0x8E)),
                    Background = FreezeBrush(Color.FromRgb(0x16, 0x14, 0x30)),
                    Child = innerTrim
                };

                // Frère du Border principal dans le même Grid -> parfaitement centré quel que soit BorderThickness
                var outerGlow = new Border
                {
                    Margin = new Thickness(-7.0),
                    CornerRadius = new CornerRadius(12),
                    BorderThickness = new Thickness(isCenter ? 5.0 : 0.0),
                    BorderBrush = FreezeBrush(Color.FromArgb(0x5E, GamesPrimary.R, GamesPrimary.G, GamesPrimary.B)),
                    Visibility = isCenter ? Visibility.Visible : Visibility.Collapsed,
                    IsHitTestVisible = false
                };

                var slotRoot = new Grid
                {
                    Width = BaseThumbSize,
                    Height = BaseThumbSize,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    Cursor = Cursors.Hand,
                    ClipToBounds = false
                };
                slotRoot.Children.Add(outerGlow);
                slotRoot.Children.Add(outer);

                var scale = new ScaleTransform(SlotScale[i], SlotScale[i]);
                var translate = new TranslateTransform(SlotX[i] - BaseThumbSize / 2.0, WheelY - BaseThumbSize / 2.0);
                var group = new TransformGroup();
                group.Children.Add(scale);
                group.Children.Add(translate);

                slotRoot.RenderTransform = group;
                slotRoot.Opacity = SlotOpacity[i];
                Panel.SetZIndex(slotRoot, SlotZ[i]);

                int captured = offset;
                slotRoot.MouseLeftButtonUp += (s2, e2) =>
                {
                    e2.Handled = true;
                    if (_catalog.Count == 0) return;
                    if (captured == 0) Launch();
                    else RotateWheel(captured);
                };

                _thumbLayer.Children.Add(slotRoot);
                _slots[i] = new WheelSlot
                {
                    Root = slotRoot,
                    OuterGlow = outerGlow,
                    OuterBorder = outer,
                    Img = img,
                    Placeholder = placeholder,
                    Translate = translate,
                    Scale = scale
                };
            }
        }

        private static UIElement BuildVectorThumbPlaceholder(double size)
        {
            var c = new Canvas { Width = size, Height = size, IsHitTestVisible = false };
            double mid = size / 2.0;

            var outerDia = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(mid, mid - 46),
                    new Point(mid + 46, mid),
                    new Point(mid, mid + 46),
                    new Point(mid - 46, mid)
                },
                Stroke = FreezeBrush(Color.FromArgb(0x88, 0x92, 0xA8, 0xEC)),
                StrokeThickness = 2.4,
                Fill = FreezeBrush(Color.FromArgb(0x28, 0x2A, 0x36, 0x6E))
            };
            var innerPlay = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(mid - 10, mid - 14),
                    new Point(mid + 16, mid),
                    new Point(mid - 10, mid + 14)
                },
                Fill = FreezeBrush(Color.FromArgb(0xB0, 0xD8, 0xE6, 0xFF))
            };
            c.Children.Add(outerDia);
            c.Children.Add(innerPlay);
            return c;
        }

        private void BuildChevronButtons()
        {
            BuildChevron(372.5, WheelY, false, RotateLeft);
            BuildChevron(627.5, WheelY, true, RotateRight);
        }

        private void BuildChevron(double cx, double cy, bool right, Action onClick)
        {
            var hit = new Border
            {
                Width = 38,
                Height = 62,
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            var c = new Canvas { Width = 38, Height = 62, IsHitTestVisible = false };
            double d = right ? 1.0 : -1.0;

            var arrowPts = new PointCollection
            {
                new Point(19 + d * 11, 31),
                new Point(19 - d * 9, 13),
                new Point(19 - d * 9, 49)
            };
            arrowPts.Freeze();

            c.Children.Add(new Polygon
            {
                Points = arrowPts,
                Fill = FreezeBrush(Color.FromArgb(0xB0, 0x05, 0x04, 0x16)),
                RenderTransform = new TranslateTransform(0, 2)
            });
            var arrowPoly = new Polygon
            {
                Points = arrowPts,
                Fill = FreezeBrush(Colors.White),
                Stroke = FreezeBrush(Color.FromArgb(0xD8, 0x20, 0x26, 0x52)),
                StrokeThickness = 1.8
            };
            c.Children.Add(arrowPoly);

            hit.Child = c;
            hit.MouseEnter += (s, e) => arrowPoly.Fill = FreezeBrush(_isWaccaMode ? WaccaPrimary : GamesPrimary);
            hit.MouseLeave += (s, e) => arrowPoly.Fill = FreezeBrush(Colors.White);
            hit.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (onClick != null) onClick();
            };

            Place(hit, cx - 19, cy - 31);
            Panel.SetZIndex(hit, 42);
            _sceneCanvas.Children.Add(hit);
        }

        private void BuildNameplates()
        {
            CreateNameplate(254, 570, 168, 48, 14.0, 11.0, out _leftPlateAccent, out _leftTitle, out _leftDesc, false);
            CreateNameplate(500, 616, 304, 66, 21.0, 13.5, out _centerPlateAccent, out _centerTitle, out _centerDesc, true);
            CreateNameplate(746, 570, 168, 48, 14.0, 11.0, out _rightPlateAccent, out _rightTitle, out _rightDesc, false);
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
                CornerRadius = new CornerRadius(isCenter ? 7 : 5),
                Background = FreezeBrush(Color.FromArgb(0xDC, 0x0B, 0x0D, 0x24)),
                BorderThickness = new Thickness(isCenter ? 1.8 : 1.0),
                BorderBrush = FreezeBrush(isCenter
                    ? Color.FromArgb(0xD8, 0xE8, 0xF4, 0xFF)
                    : Color.FromArgb(0x78, 0x8A, 0x9C, 0xCC)),
                IsHitTestVisible = false
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(isCenter ? 7 : 5) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            accentBar = new Border
            {
                Background = FreezeBrush(GamesPrimary),
                CornerRadius = new CornerRadius(isCenter ? 5 : 3, 0, 0, isCenter ? 5 : 3)
            };
            Grid.SetColumn(accentBar, 0);
            grid.Children.Add(accentBar);

            var stack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 2, 8, 2)
            };
            var ff = new FontFamily(SafeFontName(ParamStoredInRam.FontFamily));

            titleTb = new TextBlock
            {
                Text = string.Empty,
                FontSize = titleSize,
                FontWeight = FontWeights.Bold,
                FontFamily = ff,
                Foreground = _titleBrush,
                TextAlignment = isCenter ? TextAlignment.Center : TextAlignment.Left,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            descTb = new TextBlock
            {
                Text = string.Empty,
                FontSize = descSize,
                FontFamily = ff,
                Foreground = _descBrush,
                TextAlignment = isCenter ? TextAlignment.Center : TextAlignment.Left,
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

        private void BuildLaunchButton()
        {
            var playTri = new Polygon
            {
                Points = new PointCollection { new Point(0, 0), new Point(14, 9), new Point(0, 18) },
                Fill = FreezeBrush(Colors.White),
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            _launchText = new TextBlock
            {
                Text = "LANCER",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = FreezeBrush(Colors.White),
                VerticalAlignment = VerticalAlignment.Center
            };

            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            row.Children.Add(playTri);
            row.Children.Add(_launchText);

            _launchButton = new Border
            {
                Width = 192,
                Height = 56,
                CornerRadius = new CornerRadius(28),
                Background = FreezeBrush(Color.FromArgb(0xDC, 0x10, 0x18, 0x3A)),
                BorderThickness = new Thickness(2.4),
                BorderBrush = FreezeBrush(GamesPrimary),
                Child = row,
                Cursor = Cursors.Hand
            };

            _launchButton.MouseEnter += (s, e) => UpdateLaunchVisual();
            _launchButton.MouseLeave += (s, e) => UpdateLaunchVisual();
            _launchButton.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                Launch();
            };

            Place(_launchButton, WaccaVectorBackground.CenterX - 96.0, 718.0);
            Panel.SetZIndex(_launchButton, 60);
            _sceneCanvas.Children.Add(_launchButton);
        }

        private void UpdateLaunchVisual()
        {
            if (_launchButton == null) return;
            bool enabled = _catalog.Count > 0;
            Color accent = _isWaccaMode ? WaccaPrimary : GamesPrimary;

            _launchButton.Opacity = enabled ? 1.0 : 0.45;
            _launchButton.IsHitTestVisible = enabled;
            _launchButton.BorderBrush = FreezeBrush(accent);
            _launchButton.Background = FreezeBrush(_launchButton.IsMouseOver
                ? Color.FromArgb(0xEE, (byte)(accent.R / 4), (byte)(accent.G / 4), (byte)(accent.B / 4 + 28))
                : Color.FromArgb(0xDC, 0x10, 0x16, 0x34));
        }

        private void BuildModeBadgeTopLeft()
        {
            _modeBadgeText = new TextBlock
            {
                Text = "GAMES • 0",
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = FreezeBrush(Color.FromRgb(0xDF, 0xEA, 0xFF)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            _modeBadge = new Border
            {
                Width = 166,
                Height = 42,
                CornerRadius = new CornerRadius(21),
                Background = FreezeBrush(Color.FromArgb(0xB8, 0x0C, 0x10, 0x28)),
                BorderBrush = FreezeBrush(Color.FromArgb(0x90, 0x7E, 0x96, 0xCC)),
                BorderThickness = new Thickness(1.6),
                Child = _modeBadgeText,
                IsHitTestVisible = false
            };

            Place(_modeBadge, 232.0, 186.0);
            Panel.SetZIndex(_modeBadge, 110);
            _sceneCanvas.Children.Add(_modeBadge);
        }

        /// <summary>
        /// Switch en haut à droite (strictement à l'intérieur de l'anneau néon) :
        ///   - Dossier "Games" actif -> affiche "Wacca"
        ///   - Après clic (dossier "Wacca" actif) -> affiche "Other Games"
        /// </summary>
        private void BuildSwitchButtonTopRight()
        {
            _switchText = new TextBlock
            {
                Text = "Wacca",
                FontSize = 17.5,
                FontWeight = FontWeights.Bold,
                Foreground = FreezeBrush(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };

            _switchButton = new Border
            {
                Width = 166,
                Height = 42,
                CornerRadius = new CornerRadius(21),
                Background = FreezeBrush(SwitchIdleGamesBg),
                BorderBrush = FreezeBrush(GamesSecondary),
                BorderThickness = new Thickness(2.2),
                Child = _switchText,
                Cursor = Cursors.Hand
            };

            _switchButton.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                ToggleGameFolder();
            };
            _switchButton.MouseEnter += (s, e) => UpdateSwitchVisual();
            _switchButton.MouseLeave += (s, e) => UpdateSwitchVisual();

            Place(_switchButton, 602.0, 186.0);
            Panel.SetZIndex(_switchButton, 120);
            _sceneCanvas.Children.Add(_switchButton);
        }

        private void UpdateSwitchVisual()
        {
            if (_switchButton == null || _switchText == null) return;
            bool hover = _switchButton.IsMouseOver;

            if (_isWaccaMode)
            {
                _switchText.Text = "Other Games";
                _switchButton.BorderBrush = FreezeBrush(WaccaPrimary);
                _switchButton.Background = FreezeBrush(hover ? SwitchHoverWaccaBg : SwitchIdleWaccaBg);
            }
            else
            {
                _switchText.Text = "Wacca";
                _switchButton.BorderBrush = FreezeBrush(GamesSecondary);
                _switchButton.Background = FreezeBrush(hover ? SwitchHoverGamesBg : SwitchIdleGamesBg);
            }
        }

        private void BuildEmptyOverlay()
        {
            _emptyText = new TextBlock
            {
                Text = string.Empty,
                FontSize = 19,
                FontWeight = FontWeights.SemiBold,
                Foreground = FreezeBrush(Color.FromRgb(0xE2, 0xEA, 0xFF)),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(20)
            };
            _emptyOverlay = new Border
            {
                Width = 420,
                Height = 148,
                CornerRadius = new CornerRadius(14),
                Background = FreezeBrush(Color.FromArgb(0xE4, 0x0C, 0x0B, 0x24)),
                BorderBrush = FreezeBrush(WaccaPrimary),
                BorderThickness = new Thickness(2.2),
                Child = _emptyText,
                Visibility = Visibility.Collapsed
            };
            Place(_emptyOverlay, WaccaVectorBackground.CenterX - 210.0, WheelY - 74.0);
            Panel.SetZIndex(_emptyOverlay, 55);
            _sceneCanvas.Children.Add(_emptyOverlay);
        }

        // =====================================================================
        // BASCULE "Wacca" <-> "Other Games" + CHARGEMENT ASYNCHRONE EN CACHE
        // =====================================================================

        public void ToggleGameFolder()
        {
            PlayRotateSfx();
            LoadFolder(!_isWaccaMode);
        }

        public void LoadFolder(bool waccaMode)
        {
            _loadGeneration++;
            int generation = _loadGeneration;

            _isWaccaMode = waccaMode;
            string folder = waccaMode ? waccaPath : gamesPath;
            var entriesDict = waccaMode ? ParamStoredInRam.WaccaEntries : ParamStoredInRam.GamesEntries;

            if (!Directory.Exists(folder))
            {
                try { Directory.CreateDirectory(folder); }
                catch (Exception ex) { Console.WriteLine("Création dossier impossible (" + folder + ") : " + ex.Message); }
            }

            _catalog.Clear();
            _baseCatalog.Clear();
            wheelAppNumber.Clear();
            ParamStoredInRam.FileNames.Clear();
            ParamStoredInRam.Titles.Clear();
            ParamStoredInRam.Descriptions.Clear();
            ParamStoredInRam.AppNumber.Clear();

            var seenExeKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var toDecodeAsync = new List<CatalogItem>();
            bool configDirty = false;

            if (Directory.Exists(folder))
            {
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
                        meta = new GameEntry { Title = baseName, Description = string.Empty, AppNumber = 1 };
                        entriesDict[key] = meta;
                        configDirty = true;
                    }

                    BitmapSource cachedBmp = TryGetCachedThumb(f);
                    var item = new CatalogItem
                    {
                        FileKey = key,
                        ExePath = executableFile,
                        ImagePath = f,
                        Title = string.IsNullOrEmpty(meta.Title) ? baseName : meta.Title,
                        Description = meta.Description ?? string.Empty,
                        AppNumber = meta.AppNumber,
                        Thumbnail = cachedBmp
                    };

                    if (cachedBmp == null)
                        toDecodeAsync.Add(item);

                    _catalog.Add(item);
                    _baseCatalog.Add(item);
                    SyncRamEntry(item);
                }
            }

            if (configDirty) SaveConfig();

            _catalogIndex = 0;
            current = 0;

            Color primary = _isWaccaMode ? WaccaPrimary : GamesPrimary;
            Color secondary = _isWaccaMode ? WaccaSecondary : GamesSecondary;
            var primaryBrush = FreezeBrush(primary);

            _background.SetPalette(primary, secondary);
            _slots[CenterSlotIndex].OuterBorder.BorderBrush = primaryBrush;
            _slots[CenterSlotIndex].OuterGlow.BorderBrush = FreezeBrush(Color.FromArgb(0x5E, primary.R, primary.G, primary.B));
            _miniSlots[CenterSlotIndex].Frame.BorderBrush = primaryBrush;
            _leftPlateAccent.Background = primaryBrush;
            _centerPlateAccent.Background = primaryBrush;
            _rightPlateAccent.Background = primaryBrush;
            _modeBadgeText.Text = string.Format("{0} • {1}", CurrentFolderName.ToUpperInvariant(), _catalog.Count);
            _modeBadge.BorderBrush = FreezeBrush(Color.FromArgb(0x98, secondary.R, secondary.G, secondary.B));

            UpdateSwitchVisual();
            UpdateLaunchVisual();

            if (_catalog.Count == 0)
            {
                _wheelClipLayer.Visibility = Visibility.Hidden;
                _emptyText.Text = string.Format(
                    "Aucun jeu trouvé dans le dossier \"{0}\".\nAjoutez une image + un exécutable (.exe, .bat, .lnk, .ahk, .vbs) du même nom.",
                    CurrentFolderName);
                _emptyOverlay.Visibility = Visibility.Visible;
                _leftTitle.Text = _leftDesc.Text = string.Empty;
                _centerTitle.Text = _centerDesc.Text = string.Empty;
                _rightTitle.Text = _rightDesc.Text = string.Empty;
                _background.SetMarquee("Dossier " + CurrentFolderName + " vide");
                return;
            }

            _emptyOverlay.Visibility = Visibility.Collapsed;
            _wheelClipLayer.Visibility = Visibility.Visible;
            RefreshWheelVisuals(0, false);

            // Décodage hors thread UI pour éviter tout gel sur de gros dossiers
            if (toDecodeAsync.Count > 0)
            {
                Task.Run(() =>
                {
                    foreach (var item in toDecodeAsync)
                    {
                        if (generation != _loadGeneration || _isClosing) return;
                        BitmapSource bmp = LoadFrozenThumbnailFromDisk(item.ImagePath);
                        if (bmp == null) continue;

                        DateTime mtime = SafeLastWriteUtc(item.ImagePath);
                        lock (_thumbCache)
                        {
                            _thumbCache[item.ImagePath] = new CachedThumb
                            {
                                LastWriteUtc = mtime,
                                Bitmap = bmp
                            };
                        }

                        var capturedItem = item;
                        var capturedBmp = bmp;
                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            if (generation != _loadGeneration || _isClosing) return;
                            capturedItem.Thumbnail = capturedBmp;
                            UpdateSlotImageIfMatches(capturedItem);
                        }));
                    }
                });
            }
        }

        private void SyncRamEntry(CatalogItem item)
        {
            wheelAppNumber.Add(item.AppNumber);
            ParamStoredInRam.FileNames.Add(item.FileKey);
            ParamStoredInRam.Titles.Add(item.Title);
            ParamStoredInRam.Descriptions.Add(item.Description);
            ParamStoredInRam.AppNumber.Add(item.AppNumber);
        }

        private void RebuildRamFromCatalog()
        {
            wheelAppNumber.Clear();
            ParamStoredInRam.FileNames.Clear();
            ParamStoredInRam.Titles.Clear();
            ParamStoredInRam.Descriptions.Clear();
            ParamStoredInRam.AppNumber.Clear();
            for (int i = 0; i < _catalog.Count; i++)
                SyncRamEntry(_catalog[i]);
        }

        private BitmapSource TryGetCachedThumb(string path)
        {
            try
            {
                DateTime mtime = SafeLastWriteUtc(path);
                lock (_thumbCache)
                {
                    CachedThumb entry;
                    if (_thumbCache.TryGetValue(path, out entry) && entry.LastWriteUtc == mtime)
                        return entry.Bitmap;
                }
            }
            catch { }
            return null;
        }

        private static DateTime SafeLastWriteUtc(string path)
        {
            try { return File.GetLastWriteTimeUtc(path); }
            catch { return DateTime.MinValue; }
        }

        private static BitmapSource LoadFrozenThumbnailFromDisk(string path)
        {
            try
            {
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.StreamSource = fs;
                    bmp.DecodePixelWidth = 256;
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur miniature '" + path + "' : " + ex.Message);
                return null;
            }
        }

        private void UpdateSlotImageIfMatches(CatalogItem item)
        {
            int count = _catalog.Count;
            if (count == 0) return;

            for (int i = 0; i < SlotCount; i++)
            {
                var slotItem = _catalog[Mod(_catalogIndex + (i - CenterSlotIndex), count)];
                if (ReferenceEquals(slotItem, item))
                {
                    _slots[i].Img.Source = item.Thumbnail;
                    _slots[i].Placeholder.Visibility = item.Thumbnail == null ? Visibility.Visible : Visibility.Collapsed;
                    _miniSlots[i].Img.Source = item.Thumbnail;
                }
            }
        }

        // =====================================================================
        // ROTATION ET ANIMATIONS GPU DE LA ROUE
        // =====================================================================

        private void RotateWheel(int delta)
        {
            if (_catalog.Count <= 1 || delta == 0 || _isRotating)
                return;

            _isRotating = true;
            int myGen = ++_rotationGeneration;

            _catalogIndex = Mod(_catalogIndex + delta, _catalog.Count);
            current = _catalogIndex;

            int animDir = delta > 0 ? 1 : -1;
            RefreshWheelVisuals(animDir, true, () =>
            {
                if (myGen == _rotationGeneration)
                    _isRotating = false;
            });
            _background.PulseSelection();
        }

        private void RefreshWheelVisuals(int animDirection, bool animate, Action onCompleted = null)
        {
            int count = _catalog.Count;
            if (count == 0)
            {
                if (onCompleted != null) onCompleted();
                return;
            }

            var dur = new Duration(TimeSpan.FromMilliseconds(125));
            var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
            bool hookedCallback = false;

            for (int i = 0; i < SlotCount; i++)
            {
                var item = _catalog[Mod(_catalogIndex + (i - CenterSlotIndex), count)];
                _slots[i].Img.Source = item.Thumbnail;
                _slots[i].Placeholder.Visibility = item.Thumbnail == null ? Visibility.Visible : Visibility.Collapsed;
                _miniSlots[i].Img.Source = item.Thumbnail;

                double targetX = SlotX[i] - BaseThumbSize / 2.0;
                double targetScale = SlotScale[i];
                double targetOpacity = SlotOpacity[i];

                if (animate && animDirection != 0)
                {
                    int fromIdx = Clamp(i + animDirection, 0, SlotCount - 1);
                    var animX = new DoubleAnimation(SlotX[fromIdx] - BaseThumbSize / 2.0, targetX, dur) { EasingFunction = easing };
                    var animSx = new DoubleAnimation(SlotScale[fromIdx], targetScale, dur) { EasingFunction = easing };
                    var animSy = new DoubleAnimation(SlotScale[fromIdx], targetScale, dur) { EasingFunction = easing };
                    var animOp = new DoubleAnimation(SlotOpacity[fromIdx], targetOpacity, dur) { EasingFunction = easing };

                    if (!hookedCallback && i == CenterSlotIndex && onCompleted != null)
                    {
                        hookedCallback = true;
                        animX.Completed += (s, e) => onCompleted();
                    }

                    _slots[i].Translate.BeginAnimation(TranslateTransform.XProperty, animX);
                    _slots[i].Scale.BeginAnimation(ScaleTransform.ScaleXProperty, animSx);
                    _slots[i].Scale.BeginAnimation(ScaleTransform.ScaleYProperty, animSy);
                    _slots[i].Root.BeginAnimation(UIElement.OpacityProperty, animOp);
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

            if (!hookedCallback && onCompleted != null)
                onCompleted();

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

        // =====================================================================
        // INTÉGRATION WaccaWedgeMenu & WaccaMenuData (CONFLIT CORRIGÉ)
        // =====================================================================

        private void InitWheelMenu()
        {
            if (wheel != null) return;
            wheel = new WaccaWedgeMenu();
            Panel.SetZIndex(wheel, 999);
            _mainGrid.Children.Add(wheel);

            wheel.Confirmed += idx =>
            {
                if (_activeMenuKind == MenuKind.ArrowMode)
                {
                    if (WaccaMenuData.IsModeImplemented(_activeArrowMode))
                    {
                        int realValue = WaccaMenuData.Apply(_activeArrowMode, idx, _currentIntervalSet);
                        ApplyArrowModeValue(_activeArrowMode, realValue);
                    }
                }
                else if (_activeMenuKind == MenuKind.QuickWheel)
                {
                    string picked = (_activeQuickItems != null && idx >= 0 && idx < _activeQuickItems.Length)
                        ? _activeQuickItems[idx]
                        : null;
                    ApplyWheelChoice(_activeQuickMode, idx, picked);
                }

                _activeMenuKind = MenuKind.None;
                wheel.Hide();
            };

            wheel.Cancelled += () =>
            {
                _activeMenuKind = MenuKind.None;
                wheel.Hide();
            };

            wheel.DefaultRequested += () =>
            {
                if (_activeMenuKind == MenuKind.ArrowMode && _activeArrowMode >= 0)
                {
                    int defVal = WaccaMenuData.GetDefaultValue(_activeArrowMode);
                    wheel.ConfigureFromSpec(WaccaMenuData.Build(_activeArrowMode, defVal, _currentIntervalSet));
                }
            };
        }

        public void OpenArrowMode(int arrowMode, int currentValue)
        {
            OpenArrowMode(arrowMode, currentValue, _currentIntervalSet);
        }

        public void OpenArrowMode(int arrowMode, int currentValue, int intervalSet)
        {
            if (wheel == null) InitWheelMenu();
            _currentIntervalSet = Clamp(intervalSet, WaccaMenuData.MinInterval, WaccaMenuData.MaxInterval);
            _activeMenuKind = MenuKind.ArrowMode;
            _activeArrowMode = arrowMode;
            wheel.ConfigureFromSpec(WaccaMenuData.Build(arrowMode, currentValue, _currentIntervalSet));
            wheel.Show();
        }

        private void ApplyArrowModeValue(int mode, int value)
        {
            if (mode == 8)
                _currentIntervalSet = Clamp(value, WaccaMenuData.MinInterval, WaccaMenuData.MaxInterval);

            if (ArrowModeApplied != null)
                ArrowModeApplied(mode, value);
        }

        public void OpenWheel(int mode)
        {
            if (wheel == null) InitWheelMenu();

            switch (mode)
            {
                case 0: // fermer
                    _activeMenuKind = MenuKind.None;
                    if (wheel.IsOpen) wheel.Hide();
                    return;

                case 1: // bascule rapide dossier Games / Wacca
                    _activeQuickItems = new[] { "Games (Other Games)", "Wacca" };
                    wheel.Configure("Dossier de jeux", "Choisissez la source des jeux",
                        _activeQuickItems, _isWaccaMode ? 1 : 0);
                    break;

                case 2: // + difficulté
                case 3: // - difficulté
                    _activeQuickItems = new[] { "NORMAL", "HARD", "EXPERT", "INFERNO" };
                    wheel.Configure("Difficulté", "Réglage de la difficulté",
                        _activeQuickItems, _currentDifficultyIndex);
                    wheel.Step(mode == 2 ? 1 : -1);
                    break;

                case 4: // tri / rechargement
                    _activeQuickItems = new[] { "Ordre par défaut", "Titre A → Z", "Titre Z → A", "Recharger le dossier" };
                    wheel.Configure("Tri & actions", "Réorganiser la roue",
                        _activeQuickItems, 0);
                    break;

                default:
                    return;
            }

            _activeMenuKind = MenuKind.QuickWheel;
            _activeQuickMode = mode;
            wheel.Show();
        }

        private void ApplyWheelChoice(int mode, int index, string item)
        {
            switch (mode)
            {
                case 1:
                    LoadFolder(index == 1);
                    break;

                case 2:
                case 3:
                    _currentDifficultyIndex = Clamp(index, 0, 3);
                    break;

                case 4:
                    ApplyCatalogSort(index);
                    break;
            }
        }

        private void ApplyCatalogSort(int sortIndex)
        {
            if (_catalog.Count == 0 && sortIndex != 3) return;

            switch (sortIndex)
            {
                case 0:
                    _catalog.Clear();
                    _catalog.AddRange(_baseCatalog);
                    break;
                case 1:
                    _catalog.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
                    break;
                case 2:
                    _catalog.Sort((a, b) => string.Compare(b.Title, a.Title, StringComparison.OrdinalIgnoreCase));
                    break;
                case 3:
                    LoadFolder(_isWaccaMode);
                    return;
            }

            _catalogIndex = 0;
            current = 0;
            RebuildRamFromCatalog();
            RefreshWheelVisuals(0, false);
        }

        public void WheelStep(int dir) { if (wheel != null && wheel.IsOpen) wheel.Step(dir); }
        public void WheelConfirm() { if (wheel != null && wheel.IsOpen) wheel.RaiseConfirmed(); }
        public void WheelCancel()
        {
            _activeMenuKind = MenuKind.None;
            if (wheel != null && wheel.IsOpen) wheel.Hide();
        }
        public bool WheelIsOpen() { return wheel != null && wheel.IsOpen; }

        // =====================================================================
        // AUDIO (non bloquant, vérifié, zéro fuite)
        // =====================================================================

        private void InitRotateSound()
        {
            string wavPath = System.IO.Path.Combine(execPath, "rotate.wav");
            if (!File.Exists(wavPath)) return;
            try
            {
                _rotatePlayer = new SoundPlayer(wavPath);
                _rotatePlayer.LoadAsync();
                _hasRotateSound = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur chargement rotate.wav : " + ex.Message);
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

            string[] names = { "bgm.flac", "bgm.mp3", "bgm.wav", "bgm.aac", "bgm.ogg", "bgm.opus" };
            string found = names.Select(n => System.IO.Path.Combine(execPath, n)).FirstOrDefault(File.Exists);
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
                _bgm.MediaFailed += (s, e) =>
                {
                    Console.WriteLine("Erreur BGM : " + (e.ErrorException != null ? e.ErrorException.Message : "inconnue"));
                };
            }
            else
            {
                Console.WriteLine("Aucun fichier BGM trouvé (bgm.flac / mp3 / wav / aac / ogg / opus).");
            }

            _mainGrid.Children.Add(_bgm);
        }

        private async Task FadeOutAndStopAsync(int durationMs = 600)
        {
            if (_bgm == null || _bgm.Source == null) return;
            try
            {
                double startVol = _bgm.Volume;
                if (startVol <= 0.001)
                {
                    _bgm.Stop();
                    return;
                }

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

        // =====================================================================
        // ACTIONS PRINCIPALES & ENTRÉES CLAVIER / SOURIS
        // =====================================================================

        public void RotateLeft()
        {
            PlayRotateSfx();
            RotateWheel(-1);
        }

        public void RotateRight()
        {
            PlayRotateSfx();
            RotateWheel(1);
        }

        public void Launch()
        {
            if (_catalog.Count == 0 || _catalogIndex < 0 || _catalogIndex >= _catalog.Count)
                return;

            string exe = _catalog[_catalogIndex].ExePath;
            if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe))
            {
                Console.WriteLine("Exécutable introuvable : " + exe);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    WorkingDirectory = System.IO.Path.GetDirectoryName(exe),
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erreur lancement '" + exe + "' : " + ex.Message);
            }
        }

        public async void CloseTheApp()
        {
            if (_isClosing) return;
            _isClosing = true;
            Hide();
            if (_background != null) _background.Stop();
            await FadeOutAndStopAsync(600);
            if (Application.Current != null)
                Application.Current.Shutdown();
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            if (e.Delta == 0) return;
            if (WheelIsOpen()) WheelStep(e.Delta > 0 ? -1 : 1);
            else if (e.Delta > 0) RotateLeft();
            else RotateRight();
            e.Handled = true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Key == Key.Left)
            {
                if (WheelIsOpen()) WheelStep(-1);
                else RotateLeft();
                e.Handled = true;
            }
            else if (e.Key == Key.Right)
            {
                if (WheelIsOpen()) WheelStep(1);
                else RotateRight();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                if (WheelIsOpen()) WheelConfirm();
                else Launch();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                if (WheelIsOpen()) WheelCancel();
                else CloseTheApp();
                e.Handled = true;
            }
            else if (e.Key == Key.Tab)
            {
                if (!WheelIsOpen())
                    ToggleGameFolder();
                e.Handled = true;
            }
            else if (e.Key >= Key.NumPad0 && e.Key <= Key.NumPad4)
            {
                OpenWheel(e.Key - Key.NumPad0);
                e.Handled = true;
            }
            else if (e.Key == Key.F)
            {
                if (_rescueModePressed) return;
                if (!string.IsNullOrWhiteSpace(ParamStoredInRam.WaccaReversePath) && File.Exists(ParamStoredInRam.WaccaReversePath))
                {
                    _rescueModePressed = true;
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = ParamStoredInRam.WaccaReversePath,
                            WorkingDirectory = System.IO.Path.GetDirectoryName(ParamStoredInRam.WaccaReversePath),
                            UseShellExecute = true
                        });
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Erreur lancement secours : " + ex.Message);
                    }
                    CloseTheApp();
                }
                e.Handled = true;
            }
            else if (e.Key == Key.RightShift)
            {
                LoadFolder(_isWaccaMode);
                e.Handled = true;
            }
            else if (e.Key == Key.Space)
            {
                if (_background != null)
                    _background.TogglePause();
                e.Handled = true;
            }
        }

        // =====================================================================
        // UTILITAIRES
        // =====================================================================

        private static string SafeFontName(string name)
        {
            return string.IsNullOrWhiteSpace(name) ? "Segoe UI" : name.Trim();
        }

        private static Color ConvertWaccaColor(WaccaColor wc, Color fallback)
        {
            if (wc == null) return fallback;
            try
            {
                byte[] rgb = wc.ToRGB();
                if (rgb != null && rgb.Length >= 3)
                    return Color.FromRgb(rgb[0], rgb[1], rgb[2]);
            }
            catch { }
            return fallback;
        }

        private static void Place(UIElement el, double x, double y)
        {
            Canvas.SetLeft(el, x);
            Canvas.SetTop(el, y);
        }

        private static SolidColorBrush FreezeBrush(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static int Mod(int value, int modulus)
        {
            int r = value % modulus;
            return r < 0 ? r + modulus : r;
        }

        private static int Clamp(int v, int lo, int hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }
}
