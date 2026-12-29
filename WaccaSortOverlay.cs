using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace SpinWheelApp
{
    /// <summary>
    /// Superposition radiale de tri (« Trier ») à la manière de WACCA.
    /// Dessinée entièrement en vecteur sur un canevas logique 1000x1000.
    ///
    /// Trois états de couleur distincts :
    ///   1) quartier au repos (blanc + liseré coloré par option),
    ///   2) quartier surligné à 9 h (barre indigo + ailes colorées épanouies),
    ///   3) pastille « appliquée » au centre du disque (indépendante du survol jusqu'à confirmation).
    /// </summary>
    public class WaccaSortOverlay : Viewbox
    {
        public static readonly string[] SortKeys = { "default", "version", "group", "title" };
        public static readonly string[] SortLabels =
        {
            "Ordre par défaut", "Trier par version", "Trier par groupe", "Trier par titre"
        };

        // Match WaccaBackground / WaccaCircleLauncher so no single animation pushes WPF back to 60 fps.
        private const int AmbientFps = 30;

        // Palette repos (State 1) : dégradé pastel -> blanc + bordures colorées dégradées.
        private static readonly Color[] RestOuter =
        {
            Color.FromRgb(0xFF, 0xE2, 0xF4), // défaut  rose pâle
            Color.FromRgb(0xD4, 0xF4, 0xFF), // version bleu-ciel pâle
            Color.FromRgb(0xF8, 0xFF, 0xCE), // groupe  jaune pâle
            Color.FromRgb(0xFF, 0xEC, 0xD0)  // titre   pêche pâle
        };
        private static readonly Color[] RestMid =
        {
            Color.FromRgb(0xFF, 0xF7, 0xFC),
            Color.FromRgb(0xF2, 0xFC, 0xFF),
            Color.FromRgb(0xFC, 0xFF, 0xF0),
            Color.FromRgb(0xFF, 0xF8, 0xEE)
        };
        private static readonly Color RestInner = Color.FromRgb(0xFF, 0xFF, 0xFF);

        // Liseré des quartiers au repos (State 1) : dégradé 3 stops.
        private static readonly Color[] RestRim =
        {
            Color.FromRgb(0xDD, 0x0C, 0x9A), // défaut  magenta-rose
            Color.FromRgb(0x40, 0xBF, 0xF3), // version bleu-ciel
            Color.FromRgb(0xEA, 0xF0, 0x36), // groupe  jaune
            Color.FromRgb(0xF6, 0xA4, 0x4E)  // titre   orange
        };
        private static readonly Color[] RestEdgeOuter =
        {
            Color.FromRgb(0xFF, 0x42, 0xBC),
            Color.FromRgb(0x84, 0xE8, 0xFF),
            Color.FromRgb(0xFF, 0xFF, 0x82),
            Color.FromRgb(0xFF, 0xCC, 0x7A)
        };
        private static readonly Color[] RestEdgeInner =
        {
            Color.FromRgb(0x9E, 0x00, 0x6C),
            Color.FromRgb(0x1B, 0x88, 0xC6),
            Color.FromRgb(0xAC, 0xBC, 0x10),
            Color.FromRgb(0xD2, 0x70, 0x16)
        };
        private static readonly Color[] RestOuterHairline =
        {
            Color.FromRgb(0x74, 0x00, 0x4E),
            Color.FromRgb(0x0E, 0x56, 0x84),
            Color.FromRgb(0x7A, 0x84, 0x08),
            Color.FromRgb(0x98, 0x4A, 0x08)
        };

        // Corps actif (State 2) : dégradé indigo-violet teinté à gauche par option.
        private static readonly Color[] ActiveOuter =
        {
            Color.FromRgb(0x52, 0x00, 0x62),
            Color.FromRgb(0x18, 0x24, 0x68),
            Color.FromRgb(0x3A, 0x36, 0x5E),
            Color.FromRgb(0x52, 0x20, 0x4C)
        };
        private static readonly Color ActiveFillMid = Color.FromRgb(0x28, 0x00, 0x46);

        // Ailes épanouies du quartier surligné (State 2) : dégradés 3 stops + bordures lumineuses.
        private static readonly Color[] WingOuterA =
        {
            Color.FromRgb(0xFF, 0x3E, 0xC0),
            Color.FromRgb(0x96, 0xF0, 0xFF),
            Color.FromRgb(0xFF, 0xFF, 0x98),
            Color.FromRgb(0xFF, 0xD6, 0x8A)
        };
        private static readonly Color[] WingA =
        {
            Color.FromRgb(0xE3, 0x00, 0x96),
            Color.FromRgb(0x52, 0xCA, 0xF8),
            Color.FromRgb(0xF4, 0xFA, 0x4E),
            Color.FromRgb(0xF7, 0xA4, 0x4A)
        };
        private static readonly Color[] WingInnerA =
        {
            Color.FromRgb(0x9A, 0x00, 0x68),
            Color.FromRgb(0x1C, 0x8B, 0xD4),
            Color.FromRgb(0xC2, 0xC4, 0x16),
            Color.FromRgb(0xCF, 0x68, 0x14)
        };
        private static readonly Color[] WingOuterB =
        {
            Color.FromRgb(0xF2, 0x24, 0xAE),
            Color.FromRgb(0x74, 0xDE, 0xFC),
            Color.FromRgb(0xFC, 0xFF, 0x7E),
            Color.FromRgb(0xFF, 0xC2, 0x6E)
        };
        private static readonly Color[] WingB =
        {
            Color.FromRgb(0xD2, 0x00, 0x88),
            Color.FromRgb(0x3A, 0xB6, 0xEE),
            Color.FromRgb(0xE6, 0xEA, 0x3C),
            Color.FromRgb(0xF2, 0x92, 0x38)
        };
        private static readonly Color[] WingInnerB =
        {
            Color.FromRgb(0x88, 0x00, 0x5C),
            Color.FromRgb(0x14, 0x76, 0xB8),
            Color.FromRgb(0xB0, 0xB2, 0x0E),
            Color.FromRgb(0xBF, 0x58, 0x10)
        };
        private static readonly Color[] WingEdgeOuter =
        {
            Color.FromRgb(0xFF, 0xA8, 0xE6),
            Color.FromRgb(0xCA, 0xF8, 0xFF),
            Color.FromRgb(0xFF, 0xFF, 0xC8),
            Color.FromRgb(0xFF, 0xEA, 0xBE)
        };

        // Pastille « appliquée » (State 3) — indépendante du survol.
        private static readonly Color[] PillColor =
        {
            Color.FromRgb(0x44, 0x7F, 0xF9), // défaut
            Color.FromRgb(0x40, 0xBF, 0xF3), // version
            Color.FromRgb(0xFA, 0xFC, 0x5C), // groupe
            Color.FromRgb(0xF6, 0xA3, 0x4C)  // titre
        };
        private static readonly Color[] PillText =
        {
            Color.FromRgb(0x00, 0x0F, 0x1C),
            Color.FromRgb(0x00, 0x18, 0x24),
            Color.FromRgb(0x1F, 0x1F, 0x00),
            Color.FromRgb(0x1B, 0x0A, 0x00)
        };

        private static readonly Color ActiveFillRight = Color.FromRgb(0x1A, 0x00, 0x30);
        private static readonly Color RestLabelColor = Color.FromRgb(0x1A, 0x1A, 0x2E);

        public event Action<string> Confirmed;
        public event Action Cancelled;
        public event Action DefaultRequested;

        private int _highlight = 0;
        private int _applied = 0;
        private bool _isClosing = false;
        public bool IsOpen { get; private set; }
        public int HighlightedIndex { get { return _highlight; } }

        // Centre EXACT du moyeu dans l'espace 1000x1000.
        private const double HubX = 500.0;
        private const double HubY = 510.0;
        private const double RingHot = 148.0;
        private const double RingGap = 141.0;
        private const double RingCyan = 135.0;
        private const double DiscR = 130.0;
        // Écartement asymétrique fidèle à WACCA : large ouverture autour du quartier actif,
        // éventail serré entre les quartiers inactifs.
        // Tight arcade fan: active wings nearly kiss neighboring wedges (~1.3°-1.5° gap).
        private const double ActiveGapDeg = 18.2;
        private const double InactiveStepDeg = 12.5;
        // Kept at -33 (instead of -42) so wings/rim stay inside r=490 without an offscreen EllipseGeometry Clip on _fan.
        private const double ActiveSlideX = -33.0;
        private const double ActiveLabelShiftX = 16.0;

        private sealed class WedgeVisual
        {
            public Canvas Host;
            public RotateTransform Rot;
            public TranslateTransform Slide;
            public TranslateTransform LabelShift;
            public TranslateTransform SheenShift;
            public Polygon Body;
            public Polygon BodyOuterRim;
            public Polygon BodyInnerRim;
            public Polygon WingTop;
            public Polygon WingBot;
            public ScaleTransform WingTopScale;
            public ScaleTransform WingBotScale;
            public GradientStop BodyStop0;
            public GradientStop BodyStop1;
            public GradientStop BodyStop2;
            public GradientStop EdgeStop0;
            public GradientStop EdgeStop1;
            public GradientStop EdgeStop2;
            public GradientStop OuterRimStop;
            public GradientStop InnerRimStop0;
            public GradientStop InnerRimStop1;
            public GradientStop WingTopStop0;
            public GradientStop WingTopStop1;
            public GradientStop WingTopStop2;
            public GradientStop WingBotStop0;
            public GradientStop WingBotStop1;
            public GradientStop WingBotStop2;
            public GradientStop WingTopEdgeStop0;
            public GradientStop WingTopEdgeStop1;
            public GradientStop WingBotEdgeStop0;
            public GradientStop WingBotEdgeStop1;
            public GradientStop SheenStop;
            public SolidColorBrush LabelBrush;
            public TextBlock Label;
            public bool IsHovered;
            public bool? IsActive;
            public int StateVersion;
        }

        private readonly Canvas _root = new Canvas { Width = 1000, Height = 1000 };
        private Border _veil;
        private Canvas _banner;
        private Canvas _hub;
        private Canvas _fan;
        private Border _setFlag;
        private Border _okPad;
        private Border _defaultTab;
        private Border _pill;
        private TextBlock _pillText;
        private Border _flash;
        private SolidColorBrush _ringCyanBrush;
        private SolidColorBrush _setFlagPulseBrush;
        private SolidColorBrush _okPadPulseBrush;
        private SolidColorBrush _defaultTabPulseBrush;
        private Storyboard _idlePulse;
        private DispatcherTimer _collapseTimer;
        private readonly List<WedgeVisual> _wedges = new List<WedgeVisual>();

        private static readonly EasingFunctionBase EaseOut = MakeCubicEase(EasingMode.EaseOut);
        private static readonly EasingFunctionBase EaseIn = MakeCubicEase(EasingMode.EaseIn);
        private static readonly QuarticEase QuarticEaseOut = MakeQuarticEase(EasingMode.EaseOut);
        private static readonly QuarticEase QuarticEaseIn = MakeQuarticEase(EasingMode.EaseIn);

        public WaccaSortOverlay()
        {
            Stretch = Stretch.Uniform;
            Width = 1000;
            Height = 1000;
            Visibility = Visibility.Collapsed;
            IsHitTestVisible = true;
            Child = _root;
            Build();
        }

        private static SolidColorBrush B(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        private static SolidColorBrush BA(byte a, Color c)
        {
            var b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B));
            b.Freeze();
            return b;
        }

        private static PointCollection Pts(params Point[] points)
        {
            var pc = new PointCollection(points);
            pc.Freeze();
            return pc;
        }

        private static void Place(FrameworkElement e, double x, double y)
        {
            Canvas.SetLeft(e, x);
            Canvas.SetTop(e, y);
        }

        private void Build()
        {
            // 1) Voile violet translucide.
            _veil = new Border
            {
                Width = 1000,
                Height = 1000,
                Background = BA(0xB8, Color.FromRgb(0x45, 0x03, 0xBA))
            };
            _veil.MouseLeftButtonUp += (s, e) => Cancel();
            _root.Children.Add(_veil);

            // L'éventail DOIT être ajouté AVANT le moyeu pour passer proprement derrière.
            BuildFan();
            BuildHub();
            BuildBanner();
            BuildSetFlag();
            BuildDefaultTab();
            BuildOkPad();
            BuildIdlePulse();
            LayoutFan(false);
        }

        // Bandeau incliné « Spécification de tri » (texte pivoté pour suivre l'inclinaison).
        private void BuildBanner()
        {
            _banner = new Canvas { Width = 360, Height = 44, IsHitTestVisible = false };

            var body = new Polygon
            {
                Points = Pts(new Point(0, 10), new Point(360, 0), new Point(360, 36), new Point(14, 44))
            };
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(0x58, 0x00, 0x91), 0.0));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(0x40, 0x00, 0x91), 1.0));
            g.Freeze();
            body.Fill = g;
            body.Stroke = BA(0xA0, Color.FromRgb(0x6C, 0xDA, 0xFB));
            body.StrokeThickness = 1.2;
            _banner.Children.Add(body);

            var txtRot = new RotateTransform(-1.5);
            txtRot.Freeze();
            var txtHost = new Grid
            {
                Width = 336,
                Height = 36,
                IsHitTestVisible = false,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = txtRot
            };

            var halo = new TextBlock
            {
                Text = "Spécification de tri",
                FontSize = 21,
                FontWeight = FontWeights.Bold,
                Foreground = BA(0x66, Color.FromRgb(0x40, 0xBF, 0xF3)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(1, 1, 0, 0),
                IsHitTestVisible = false
            };
            var txt = new TextBlock
            {
                Text = "Spécification de tri",
                FontSize = 21,
                FontWeight = FontWeights.Bold,
                Foreground = B(Color.FromRgb(0xA8, 0xF3, 0xFF)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            txtHost.Children.Add(halo);
            txtHost.Children.Add(txt);

            Place(txtHost, 15, 4);
            _banner.Children.Add(txtHost);

            Place(_banner, 450, 258);
            _root.Children.Add(_banner);
        }

        // Disque central ancré exactement en (500, 510).
        private void BuildHub()
        {
            _hub = new Canvas { Width = 1000, Height = 1000, IsHitTestVisible = false };
            Place(_hub, 0, 0);

            var ringHot = new Ellipse
            {
                Width = RingHot * 2,
                Height = RingHot * 2,
                Fill = B(Color.FromRgb(0xCA, 0x0B, 0xAA))
            };
            Place(ringHot, HubX - RingHot, HubY - RingHot);
            _hub.Children.Add(ringHot);

            var ringGap = new Ellipse
            {
                Width = RingGap * 2,
                Height = RingGap * 2,
                Fill = B(Color.FromRgb(0x39, 0x00, 0x55))
            };
            Place(ringGap, HubX - RingGap, HubY - RingGap);
            _hub.Children.Add(ringGap);

            _ringCyanBrush = new SolidColorBrush(Color.FromRgb(0x4B, 0xC8, 0xD3));
            var ringCyan = new Ellipse
            {
                Width = RingCyan * 2,
                Height = RingCyan * 2,
                Stroke = _ringCyanBrush,
                StrokeThickness = 6,
                Fill = B(Color.FromRgb(0x2C, 0x00, 0x41))
            };
            Place(ringCyan, HubX - RingCyan, HubY - RingCyan);
            _hub.Children.Add(ringCyan);

            // No Clip / ClipToBounds on disc: intersect the header rounded-rect with the disc circle once here.
            var disc = new Grid
            {
                Width = DiscR * 2,
                Height = DiscR * 2
            };
            disc.Children.Add(new Ellipse
            {
                Width = DiscR * 2,
                Height = DiscR * 2,
                Fill = B(Color.FromRgb(0xFF, 0xFF, 0xFF)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });

            var headerGeo = BuildClippedHeaderGeometry();
            disc.Children.Add(new Path
            {
                Data = headerGeo,
                Fill = B(Color.FromRgb(0xC8, 0x1E, 0xBA)),
                IsHitTestVisible = false
            });

            disc.Children.Add(new Grid
            {
                Width = 210,
                Height = 44,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 14, 0, 0),
                Children =
                {
                    new TextBlock
                    {
                        Text = "Trier",
                        FontSize = 24,
                        FontWeight = FontWeights.Bold,
                        Foreground = B(Colors.White),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                }
            });

            Place(disc, HubX - DiscR, HubY - DiscR);
            _hub.Children.Add(disc);

            _pill = new Border
            {
                Width = 200,
                Height = 42,
                CornerRadius = new CornerRadius(21),
                BorderBrush = B(Colors.White),
                BorderThickness = new Thickness(2.5)
            };
            _pillText = new TextBlock
            {
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _pill.Child = _pillText;
            Place(_pill, HubX - 100, 516 - 21);
            _hub.Children.Add(_pill);

            var caption = new TextBlock
            {
                Text = "Vous pouvez trier en « déterminant » l'élément.",
                Width = 196,
                FontSize = 11.5,
                Foreground = B(Color.FromRgb(0x65, 0x64, 0x65)),
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center
            };
            Place(caption, HubX - 98, 560);
            _hub.Children.Add(caption);

            _root.Children.Add(_hub);
        }

        private static Geometry BuildClippedHeaderGeometry()
        {
            const double x0 = 25.0;  // (260 - 210) / 2
            const double y0 = 14.0;
            const double x1 = 235.0; // x0 + 210
            const double y1 = 58.0;  // y0 + 44
            const double rt = 22.0;
            const double rb = 6.0;

            var fig = new PathFigure { StartPoint = new Point(x0 + rt, y0), IsClosed = true };
            fig.Segments.Add(new LineSegment(new Point(x1 - rt, y0), true));
            fig.Segments.Add(new ArcSegment(new Point(x1, y0 + rt), new Size(rt, rt), 0, false, SweepDirection.Clockwise, true));
            fig.Segments.Add(new LineSegment(new Point(x1, y1 - rb), true));
            fig.Segments.Add(new ArcSegment(new Point(x1 - rb, y1), new Size(rb, rb), 0, false, SweepDirection.Clockwise, true));
            fig.Segments.Add(new LineSegment(new Point(x0 + rb, y1), true));
            fig.Segments.Add(new ArcSegment(new Point(x0, y1 - rb), new Size(rb, rb), 0, false, SweepDirection.Clockwise, true));
            fig.Segments.Add(new LineSegment(new Point(x0, y0 + rt), true));
            fig.Segments.Add(new ArcSegment(new Point(x0 + rt, y0), new Size(rt, rt), 0, false, SweepDirection.Clockwise, true));

            var rawHeader = new PathGeometry();
            rawHeader.Figures.Add(fig);
            var discCircle = new EllipseGeometry(new Point(DiscR, DiscR), DiscR, DiscR);

            var combined = Geometry.Combine(discCircle, rawHeader, GeometryCombineMode.Intersect, null);
            combined.Freeze();
            return combined;
        }

        private void BuildIdlePulse()
        {
            var sb = new Storyboard
            {
                Duration = TimeSpan.FromSeconds(2.2),
                RepeatBehavior = RepeatBehavior.Forever
            };
            Timeline.SetDesiredFrameRate(sb, AmbientFps);
            AddPulse(sb, _ringCyanBrush, Color.FromRgb(0x4B, 0xC8, 0xD3), Color.FromRgb(0x8D, 0xF5, 0xFF));
            AddPulse(sb, _setFlagPulseBrush, Color.FromRgb(0xE4, 0x00, 0xA9), Color.FromRgb(0xFF, 0x56, 0xCC));
            AddPulse(sb, _okPadPulseBrush, Color.FromRgb(0xB6, 0x00, 0x9E), Color.FromRgb(0xF6, 0x42, 0xD2));
            AddPulse(sb, _defaultTabPulseBrush, Color.FromRgb(0x4B, 0x91, 0xBF), Color.FromRgb(0x73, 0xC5, 0xF5));
            _idlePulse = sb;
        }

        private static void AddPulse(Storyboard sb, SolidColorBrush target, Color baseColor, Color peakColor)
        {
            if (target == null || target.IsFrozen) return;
            var a = new ColorAnimationUsingKeyFrames
            {
                Duration = TimeSpan.FromSeconds(2.2),
                RepeatBehavior = RepeatBehavior.Forever
            };
            Timeline.SetDesiredFrameRate(a, AmbientFps);
            a.KeyFrames.Add(new LinearColorKeyFrame(baseColor, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.0))));
            a.KeyFrames.Add(new LinearColorKeyFrame(peakColor, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.1))));
            a.KeyFrames.Add(new LinearColorKeyFrame(baseColor, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.2))));
            Storyboard.SetTarget(a, target);
            Storyboard.SetTargetProperty(a, new PropertyPath(SolidColorBrush.ColorProperty));
            sb.Children.Add(a);
        }

        // Éventail radial des 4 options (gauche), centré sur (HubX, HubY).
        private void BuildFan()
        {
            // Background = null + IsHitTestVisible = true => clics hors quartiers traversent vers _veil.
            _fan = new Canvas { Width = 1000, Height = 1000, Background = null, IsHitTestVisible = true };

            for (int i = 0; i < SortKeys.Length; i++)
            {
                var w = BuildWedge(i);
                _wedges.Add(w);
                _fan.Children.Add(w.Host);
            }
            _root.Children.Add(_fan);
        }

        // Angle asymétrique relatif à 9 h (180°). En WPF, +angle = horaire (haut), -angle = anti-horaire (bas).
        private double WedgeAngle(int index)
        {
            int d = _highlight - index;
            if (d == 0) return 0.0;
            double sgn = d > 0 ? 1.0 : -1.0;
            return sgn * (ActiveGapDeg + (Math.Abs(d) - 1) * InactiveStepDeg);
        }

        private void LayoutFan(bool animate)
        {
            for (int i = 0; i < _wedges.Count; i++)
            {
                var w = _wedges[i];
                double target = WedgeAngle(i);
                w.Rot.CenterX = HubX;
                w.Rot.CenterY = HubY;
                Panel.SetZIndex(w.Host, i == _highlight ? 10 : (SortKeys.Length - Math.Abs(i - _highlight)));
                w.Host.Opacity = 1.0;

                if (animate)
                {
                    var anim = new DoubleAnimation(target, TimeSpan.FromMilliseconds(180))
                    {
                        EasingFunction = QuarticEaseOut,
                        FillBehavior = FillBehavior.HoldEnd
                    };
                    Timeline.SetDesiredFrameRate(anim, AmbientFps);
                    anim.Freeze();
                    w.Rot.BeginAnimation(RotateTransform.AngleProperty, anim);
                }
                else
                {
                    w.Rot.BeginAnimation(RotateTransform.AngleProperty, null);
                    w.Rot.Angle = target;
                }
            }
        }

        private WedgeVisual BuildWedge(int index)
        {
            var slide = new TranslateTransform(0, 0);
            var rot = new RotateTransform(0, HubX, HubY);
            var group = new TransformGroup();
            group.Children.Add(slide);
            group.Children.Add(rot);

            var c = new Canvas
            {
                Width = 1000,
                Height = 1000,
                Background = null,
                IsHitTestVisible = true,
                RenderTransform = group
            };

            var bodyFill = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            var stop0 = new GradientStop(RestOuter[index], 0.0);
            var stop1 = new GradientStop(RestMid[index], 0.36);
            var stop2 = new GradientStop(RestInner, 1.0);
            bodyFill.GradientStops.Add(stop0);
            bodyFill.GradientStops.Add(stop1);
            bodyFill.GradientStops.Add(stop2);

            var bodyStroke = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            var edge0 = new GradientStop(RestEdgeOuter[index], 0.0);
            var edge1 = new GradientStop(RestRim[index], 0.48);
            var edge2 = new GradientStop(RestEdgeInner[index], 1.0);
            bodyStroke.GradientStops.Add(edge0);
            bodyStroke.GradientStops.Add(edge1);
            bodyStroke.GradientStops.Add(edge2);

            var outerRimStop = new GradientStop(RestOuterHairline[index], 0.0);
            var outerRimBrush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            outerRimBrush.GradientStops.Add(outerRimStop);
            outerRimBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0xB0, RestOuterHairline[index].R, RestOuterHairline[index].G, RestOuterHairline[index].B), 1.0));

            var innerRim0 = new GradientStop(Color.FromArgb(0x98, 0xFF, 0xFF, 0xFF), 0.0);
            var innerRim1 = new GradientStop(Color.FromArgb(0x42, RestRim[index].R, RestRim[index].G, RestRim[index].B), 1.0);
            var innerRimBrush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            innerRimBrush.GradientStops.Add(innerRim0);
            innerRimBrush.GradientStops.Add(innerRim1);

            var wt0 = new GradientStop(Color.FromArgb(0x00, WingOuterA[index].R, WingOuterA[index].G, WingOuterA[index].B), 0.0);
            var wt1 = new GradientStop(Color.FromArgb(0x00, WingA[index].R, WingA[index].G, WingA[index].B), 0.52);
            var wt2 = new GradientStop(Color.FromArgb(0x00, WingInnerA[index].R, WingInnerA[index].G, WingInnerA[index].B), 1.0);
            var wingTopFill = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            wingTopFill.GradientStops.Add(wt0);
            wingTopFill.GradientStops.Add(wt1);
            wingTopFill.GradientStops.Add(wt2);

            var wb0 = new GradientStop(Color.FromArgb(0x00, WingOuterB[index].R, WingOuterB[index].G, WingOuterB[index].B), 0.0);
            var wb1 = new GradientStop(Color.FromArgb(0x00, WingB[index].R, WingB[index].G, WingB[index].B), 0.52);
            var wb2 = new GradientStop(Color.FromArgb(0x00, WingInnerB[index].R, WingInnerB[index].G, WingInnerB[index].B), 1.0);
            var wingBotFill = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            wingBotFill.GradientStops.Add(wb0);
            wingBotFill.GradientStops.Add(wb1);
            wingBotFill.GradientStops.Add(wb2);

            var wte0 = new GradientStop(Color.FromArgb(0x00, WingEdgeOuter[index].R, WingEdgeOuter[index].G, WingEdgeOuter[index].B), 0.0);
            var wte1 = new GradientStop(Color.FromArgb(0x00, WingInnerA[index].R, WingInnerA[index].G, WingInnerA[index].B), 1.0);
            var wingTopStroke = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            wingTopStroke.GradientStops.Add(wte0);
            wingTopStroke.GradientStops.Add(wte1);

            var wbe0 = new GradientStop(Color.FromArgb(0x00, WingEdgeOuter[index].R, WingEdgeOuter[index].G, WingEdgeOuter[index].B), 0.0);
            var wbe1 = new GradientStop(Color.FromArgb(0x00, WingInnerB[index].R, WingInnerB[index].G, WingInnerB[index].B), 1.0);
            var wingBotStroke = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            wingBotStroke.GradientStops.Add(wbe0);
            wingBotStroke.GradientStops.Add(wbe1);

            var sheenShift = new TranslateTransform(-1.4, 0);
            var sheenStop = new GradientStop(Color.FromArgb(0x46, 0xFF, 0xFF, 0xFF), 0.5);
            var sheenBrush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0.35), RelativeTransform = sheenShift };
            sheenBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 0.0));
            sheenBrush.GradientStops.Add(sheenStop);
            sheenBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1.0));

            var labelBrush = new SolidColorBrush(RestLabelColor);

            var wingTopScale = new ScaleTransform(1, 0.01, 236, 484.5);
            var wingTop = new Polygon
            {
                Points = Pts(
                    new Point(56, 416), new Point(416, 486),
                    new Point(416, 502), new Point(56, 467)),
                Fill = wingTopFill,
                Stroke = wingTopStroke,
                StrokeThickness = 1.6,
                RenderTransform = wingTopScale,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            var wingBotScale = new ScaleTransform(1, 0.01, 236, 535.5);
            var wingBot = new Polygon
            {
                Points = Pts(
                    new Point(56, 553), new Point(416, 518),
                    new Point(416, 534), new Point(56, 604)),
                Fill = wingBotFill,
                Stroke = wingBotStroke,
                StrokeThickness = 1.6,
                RenderTransform = wingBotScale,
                Visibility = Visibility.Collapsed,
                IsHitTestVisible = false
            };

            var bodyOuterRim = new Polygon
            {
                Points = Pts(
                    new Point(54.5, 465.5), new Point(416, 500.5),
                    new Point(416, 519.5), new Point(54.5, 554.5)),
                Fill = Brushes.Transparent,
                Stroke = outerRimBrush,
                StrokeThickness = 1.0,
                IsHitTestVisible = false
            };

            var body = new Polygon
            {
                Points = Pts(
                    new Point(56, 467), new Point(416, 502),
                    new Point(416, 518), new Point(56, 553)),
                Fill = bodyFill,
                Stroke = bodyStroke,
                StrokeThickness = 2.6,
                Cursor = Cursors.Hand,
                IsHitTestVisible = true
            };

            // Merged SheenPoly + BodyInnerRim (Fill renders under Stroke in WPF).
            var bodyInnerRim = new Polygon
            {
                Points = Pts(
                    new Point(60, 471), new Point(412, 504),
                    new Point(412, 516), new Point(60, 549)),
                Fill = sheenBrush,
                Stroke = innerRimBrush,
                StrokeThickness = 1.1,
                IsHitTestVisible = false
            };

            var labelShift = new TranslateTransform(0, 0);
            var labelHost = new Grid
            {
                Width = 224,
                Height = 38,
                IsHitTestVisible = false,
                RenderTransform = labelShift
            };
            var label = new TextBlock
            {
                Text = SortLabels[index],
                FontSize = 16.5,
                FontWeight = FontWeights.Bold,
                Foreground = labelBrush,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            labelHost.Children.Add(label);
            Place(labelHost, 124, 491);

            c.Children.Add(wingTop);
            c.Children.Add(wingBot);
            c.Children.Add(bodyOuterRim);
            c.Children.Add(body);
            c.Children.Add(bodyInnerRim);
            c.Children.Add(labelHost);

            var wv = new WedgeVisual
            {
                Host = c,
                Rot = rot,
                Slide = slide,
                LabelShift = labelShift,
                SheenShift = sheenShift,
                Body = body,
                BodyOuterRim = bodyOuterRim,
                BodyInnerRim = bodyInnerRim,
                WingTop = wingTop,
                WingBot = wingBot,
                WingTopScale = wingTopScale,
                WingBotScale = wingBotScale,
                BodyStop0 = stop0,
                BodyStop1 = stop1,
                BodyStop2 = stop2,
                EdgeStop0 = edge0,
                EdgeStop1 = edge1,
                EdgeStop2 = edge2,
                OuterRimStop = outerRimStop,
                InnerRimStop0 = innerRim0,
                InnerRimStop1 = innerRim1,
                WingTopStop0 = wt0,
                WingTopStop1 = wt1,
                WingTopStop2 = wt2,
                WingBotStop0 = wb0,
                WingBotStop1 = wb1,
                WingBotStop2 = wb2,
                WingTopEdgeStop0 = wte0,
                WingTopEdgeStop1 = wte1,
                WingBotEdgeStop0 = wbe0,
                WingBotEdgeStop1 = wbe1,
                SheenStop = sheenStop,
                LabelBrush = labelBrush,
                Label = label
            };

            body.MouseEnter += (s, e) =>
            {
                wv.IsHovered = true;
                if (index != _highlight && !_isClosing)
                {
                    AnimateColor(wv.BodyStop0, GradientStop.ColorProperty, BlendColor(RestOuter[index], RestRim[index], 0.25), 90);
                    AnimateColor(wv.BodyStop1, GradientStop.ColorProperty, BlendColor(RestMid[index], RestRim[index], 0.16), 90);
                    AnimateColor(wv.BodyStop2, GradientStop.ColorProperty, BlendColor(RestInner, RestRim[index], 0.10), 90);
                }
            };
            body.MouseLeave += (s, e) =>
            {
                wv.IsHovered = false;
                if (index != _highlight && !_isClosing)
                {
                    AnimateColor(wv.BodyStop0, GradientStop.ColorProperty, RestOuter[index], 120);
                    AnimateColor(wv.BodyStop1, GradientStop.ColorProperty, RestMid[index], 120);
                    AnimateColor(wv.BodyStop2, GradientStop.ColorProperty, RestInner, 120);
                }
            };
            body.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                if (_isClosing) return;
                if (index != _highlight)
                    SelectWedge(index);
                Confirm();
            };

            return wv;
        }

        private void StartWedgeSheens()
        {
            for (int i = 0; i < _wedges.Count; i++)
            {
                var kf = new DoubleAnimationUsingKeyFrames
                {
                    Duration = TimeSpan.FromSeconds(3.2),
                    BeginTime = TimeSpan.FromSeconds(i * 0.45),
                    RepeatBehavior = RepeatBehavior.Forever
                };
                Timeline.SetDesiredFrameRate(kf, AmbientFps);
                kf.KeyFrames.Add(new LinearDoubleKeyFrame(-1.4, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(0.0))));
                kf.KeyFrames.Add(new LinearDoubleKeyFrame(1.4, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.2))));
                kf.KeyFrames.Add(new LinearDoubleKeyFrame(1.4, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3.2))));
                kf.Freeze();
                _wedges[i].SheenShift.BeginAnimation(TranslateTransform.XProperty, kf);
            }
        }

        private void StopWedgeSheens()
        {
            for (int i = 0; i < _wedges.Count; i++)
            {
                _wedges[i].SheenShift.BeginAnimation(TranslateTransform.XProperty, null);
                _wedges[i].SheenShift.X = -1.4;
            }
        }

        private static void SetColorDirect(Animatable target, DependencyProperty prop, Color value)
        {
            if (target == null || target.IsFrozen) return;
            target.BeginAnimation(prop, null);
            target.SetValue(prop, value);
        }

        private static DoubleAnimation LocalAnim(double to, int ms, EasingMode mode)
        {
            var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms))
            {
                EasingFunction = mode == EasingMode.EaseIn ? QuarticEaseIn : QuarticEaseOut,
                FillBehavior = FillBehavior.HoldEnd
            };
            Timeline.SetDesiredFrameRate(a, AmbientFps);
            a.Freeze();
            return a;
        }

        private static DoubleAnimation LocalAnimFromTo(double from, double to, int ms, EasingMode mode)
        {
            var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
            {
                EasingFunction = mode == EasingMode.EaseIn ? QuarticEaseIn : QuarticEaseOut,
                FillBehavior = FillBehavior.HoldEnd
            };
            Timeline.SetDesiredFrameRate(a, AmbientFps);
            a.Freeze();
            return a;
        }

        // Drapeau magenta « ◀ SET » à droite du disque.
        private void BuildSetFlag()
        {
            _setFlagPulseBrush = new SolidColorBrush(Color.FromRgb(0xE4, 0x00, 0xA9));
            var grid = new Grid();
            var hover = new Border { Background = new SolidColorBrush(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF)), IsHitTestVisible = false };
            grid.Children.Add(hover);
            grid.Children.Add(new TextBlock
            {
                Text = "◀ SET",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                FontStyle = FontStyles.Italic,
                Foreground = B(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            });

            _setFlag = new Border
            {
                Width = 120,
                Height = 46,
                CornerRadius = new CornerRadius(4),
                Background = _setFlagPulseBrush,
                BorderBrush = BA(0x90, Colors.White),
                BorderThickness = new Thickness(1.2),
                RenderTransformOrigin = new Point(0, 0.5),
                Cursor = Cursors.Hand,
                Child = grid
            };
            AttachOverlayFeedback(_setFlag, hover, () => Confirm());
            Place(_setFlag, 626, 432);
            _root.Children.Add(_setFlag);
        }

        // Onglet vertical bleu « défaut » centré verticalement sur HubY = 510, texte pivoté à 90°.
        private void BuildDefaultTab()
        {
            _defaultTabPulseBrush = new SolidColorBrush(Color.FromRgb(0x4B, 0x91, 0xBF));
            var hostGrid = new Grid();
            var hover = new Border
            {
                CornerRadius = new CornerRadius(8, 0, 0, 8),
                Background = new SolidColorBrush(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF)),
                IsHitTestVisible = false
            };
            hostGrid.Children.Add(hover);

            var sp = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            sp.Children.Add(new Ellipse
            {
                Width = 24,
                Height = 24,
                Stroke = B(Colors.White),
                StrokeThickness = 2.4,
                Fill = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            });

            var rot90 = new RotateTransform(90);
            rot90.Freeze();
            sp.Children.Add(new TextBlock
            {
                Text = "défaut",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = B(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                LayoutTransform = rot90
            });
            hostGrid.Children.Add(sp);

            _defaultTab = new Border
            {
                Width = 46,
                Height = 220,
                Background = _defaultTabPulseBrush,
                BorderBrush = BA(0x90, Colors.White),
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(8, 0, 0, 8),
                Cursor = Cursors.Hand,
                Child = hostGrid
            };
            AttachOverlayFeedback(_defaultTab, hover, () =>
            {
                if (_isClosing) return;
                _highlight = 0;
                RefreshStates(true);
                LayoutFan(true);
                PlayStep();
                if (DefaultRequested != null) DefaultRequested();
            });
            Place(_defaultTab, 910 - 23, HubY - 110);
            _root.Children.Add(_defaultTab);
        }

        // Pad de confirmation magenta « OK » centré exactement en (500, 868).
        private void BuildOkPad()
        {
            _okPadPulseBrush = new SolidColorBrush(Color.FromRgb(0xB6, 0x00, 0x9E));
            var grid = new Grid();
            var hover = new Border
            {
                CornerRadius = new CornerRadius(30),
                Background = new SolidColorBrush(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF)),
                IsHitTestVisible = false
            };
            grid.Children.Add(hover);
            grid.Children.Add(new TextBlock
            {
                Text = "OK",
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = B(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            });

            _okPad = new Border
            {
                Width = 150,
                Height = 60,
                CornerRadius = new CornerRadius(30),
                Background = _okPadPulseBrush,
                BorderBrush = BA(0xB0, Colors.White),
                BorderThickness = new Thickness(1.6),
                Cursor = Cursors.Hand,
                Child = grid
            };
            AttachOverlayFeedback(_okPad, hover, () => Confirm());
            Place(_okPad, HubX - 75, 868 - 30);
            _root.Children.Add(_okPad);
        }

        private void AttachOverlayFeedback(Border target, Border hoverOverlay, Action onClick)
        {
            var hoverBg = (SolidColorBrush)hoverOverlay.Background;
            target.MouseEnter += (s, e) => AnimateColor(hoverBg, SolidColorBrush.ColorProperty, Color.FromArgb(0x36, 0xFF, 0xFF, 0xFF), 90);
            target.MouseLeave += (s, e) => AnimateColor(hoverBg, SolidColorBrush.ColorProperty, Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 120);
            target.MouseLeftButtonDown += (s, e) => AnimateColor(hoverBg, SolidColorBrush.ColorProperty, Color.FromArgb(0x6E, 0xFF, 0xFF, 0xFF), 50);
            target.TouchDown += (s, e) => AnimateColor(hoverBg, SolidColorBrush.ColorProperty, Color.FromArgb(0x6E, 0xFF, 0xFF, 0xFF), 50);
            target.TouchLeave += (s, e) => AnimateColor(hoverBg, SolidColorBrush.ColorProperty, Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 120);
            target.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                AnimateColor(hoverBg, SolidColorBrush.ColorProperty, Color.FromArgb(0x28, 0xFF, 0xFF, 0xFF), 80);
                if (onClick != null) onClick();
            };
        }

        // ---- API publique ------------------------------------------------------------
        public void Show(string currentSortMode)
        {
            StopCollapseTimer();
            ResetTransforms();
            _isClosing = false;
            _applied = IndexOfMode(currentSortMode);
            _highlight = _applied;
            UpdateAppliedPill();
            RefreshStates(false, true);
            LayoutFan(false);
            Visibility = Visibility.Visible;
            IsOpen = true;
            if (_idlePulse != null) _idlePulse.Begin();
            PlayOpen();
            StartWedgeSheens();
        }

        public void Hide()
        {
            StopWedgeSheens();
            StopCollapseTimer();
            if (_idlePulse != null) _idlePulse.Stop();
            _isClosing = false;
            Visibility = Visibility.Collapsed;
            IsOpen = false;
        }

        public void Step(int dir)
        {
            if (!IsOpen || _isClosing) return;
            int n = SortKeys.Length;
            int next = ((_highlight + dir) % n + n) % n;
            if (next == _highlight)
            {
                PlayBoundaryWobble();
                return;
            }
            _highlight = next;
            RefreshStates(true);
            LayoutFan(true);
            PlayStep();
        }

        public void SelectWedge(int index)
        {
            if (index < 0 || index >= SortKeys.Length || _isClosing || index == _highlight) return;
            _highlight = index;
            RefreshStates(true);
            LayoutFan(true);
            PlayStep();
        }

        public void Confirm()
        {
            if (!IsOpen || _isClosing) return;
            _applied = _highlight;
            UpdateAppliedPill();
            if (Confirmed != null) Confirmed(SortKeys[_applied]);
            PlayConfirmAndClose();
        }

        public void Cancel()
        {
            if (!IsOpen || _isClosing) return;
            PlayCancelAndClose();
            if (Cancelled != null) Cancelled();
        }

        public void SetApplied(string sortMode)
        {
            _applied = IndexOfMode(sortMode);
            UpdateAppliedPill();
        }

        private void UpdateAppliedPill()
        {
            if (_pill == null) return;
            _pill.Background = B(PillColor[_applied]);
            _pillText.Text = SortLabels[_applied];
            _pillText.Foreground = B(PillText[_applied]);
        }

        private void RefreshStates(bool animate, bool force = false)
        {
            int ms = animate ? 150 : 0;
            for (int i = 0; i < _wedges.Count; i++)
            {
                var w = _wedges[i];
                bool active = (i == _highlight);
                if (!force && w.IsActive == active) continue;

                w.IsActive = active;
                int ver = ++w.StateVersion;

                if (active)
                {
                    w.WingTop.Visibility = Visibility.Visible;
                    w.WingBot.Visibility = Visibility.Visible;

                    Color rim0 = Color.FromArgb(0xEC, WingEdgeOuter[i].R, WingEdgeOuter[i].G, WingEdgeOuter[i].B);
                    Color rim1 = Color.FromArgb(0x90, WingA[i].R, WingA[i].G, WingA[i].B);
                    Color wt0 = Color.FromArgb(0xF6, WingOuterA[i].R, WingOuterA[i].G, WingOuterA[i].B);
                    Color wt1 = Color.FromArgb(0xF0, WingA[i].R, WingA[i].G, WingA[i].B);
                    Color wt2 = Color.FromArgb(0xCC, WingInnerA[i].R, WingInnerA[i].G, WingInnerA[i].B);
                    Color wb0 = Color.FromArgb(0xF6, WingOuterB[i].R, WingOuterB[i].G, WingOuterB[i].B);
                    Color wb1 = Color.FromArgb(0xF0, WingB[i].R, WingB[i].G, WingB[i].B);
                    Color wb2 = Color.FromArgb(0xCC, WingInnerB[i].R, WingInnerB[i].G, WingInnerB[i].B);
                    Color we0 = Color.FromArgb(0xE8, WingEdgeOuter[i].R, WingEdgeOuter[i].G, WingEdgeOuter[i].B);
                    Color we1A = Color.FromArgb(0x90, WingInnerA[i].R, WingInnerA[i].G, WingInnerA[i].B);
                    Color we1B = Color.FromArgb(0x90, WingInnerB[i].R, WingInnerB[i].G, WingInnerB[i].B);
                    Color sheenCol = Color.FromArgb(0x30, WingEdgeOuter[i].R, WingEdgeOuter[i].G, WingEdgeOuter[i].B);

                    if (animate)
                    {
                        AnimateColor(w.BodyStop0, GradientStop.ColorProperty, ActiveOuter[i], ms);
                        AnimateColor(w.BodyStop1, GradientStop.ColorProperty, ActiveFillMid, ms);
                        AnimateColor(w.BodyStop2, GradientStop.ColorProperty, ActiveFillRight, ms);
                        AnimateColor(w.EdgeStop0, GradientStop.ColorProperty, WingEdgeOuter[i], ms);
                        AnimateColor(w.EdgeStop1, GradientStop.ColorProperty, WingA[i], ms);
                        AnimateColor(w.EdgeStop2, GradientStop.ColorProperty, WingInnerA[i], ms);
                        AnimateColor(w.OuterRimStop, GradientStop.ColorProperty, WingEdgeOuter[i], ms);
                        AnimateColor(w.InnerRimStop0, GradientStop.ColorProperty, rim0, ms);
                        AnimateColor(w.InnerRimStop1, GradientStop.ColorProperty, rim1, ms);
                        AnimateColor(w.LabelBrush, SolidColorBrush.ColorProperty, Colors.White, 90);
                        AnimateColor(w.WingTopStop0, GradientStop.ColorProperty, wt0, ms);
                        AnimateColor(w.WingTopStop1, GradientStop.ColorProperty, wt1, ms);
                        AnimateColor(w.WingTopStop2, GradientStop.ColorProperty, wt2, ms);
                        AnimateColor(w.WingBotStop0, GradientStop.ColorProperty, wb0, ms);
                        AnimateColor(w.WingBotStop1, GradientStop.ColorProperty, wb1, ms);
                        AnimateColor(w.WingBotStop2, GradientStop.ColorProperty, wb2, ms);
                        AnimateColor(w.WingTopEdgeStop0, GradientStop.ColorProperty, we0, ms);
                        AnimateColor(w.WingTopEdgeStop1, GradientStop.ColorProperty, we1A, ms);
                        AnimateColor(w.WingBotEdgeStop0, GradientStop.ColorProperty, we0, ms);
                        AnimateColor(w.WingBotEdgeStop1, GradientStop.ColorProperty, we1B, ms);
                        AnimateColor(w.SheenStop, GradientStop.ColorProperty, sheenCol, ms);
                        var wingOpen = LocalAnimFromTo(0.2, 1.0, 160, EasingMode.EaseOut);
                        w.WingTopScale.BeginAnimation(ScaleTransform.ScaleYProperty, wingOpen);
                        w.WingBotScale.BeginAnimation(ScaleTransform.ScaleYProperty, wingOpen);
                        w.Slide.BeginAnimation(TranslateTransform.XProperty, LocalAnim(ActiveSlideX, 175, EasingMode.EaseOut));
                        w.LabelShift.BeginAnimation(TranslateTransform.XProperty, LocalAnim(ActiveLabelShiftX, 175, EasingMode.EaseOut));
                    }
                    else
                    {
                        SetColorDirect(w.BodyStop0, GradientStop.ColorProperty, ActiveOuter[i]);
                        SetColorDirect(w.BodyStop1, GradientStop.ColorProperty, ActiveFillMid);
                        SetColorDirect(w.BodyStop2, GradientStop.ColorProperty, ActiveFillRight);
                        SetColorDirect(w.EdgeStop0, GradientStop.ColorProperty, WingEdgeOuter[i]);
                        SetColorDirect(w.EdgeStop1, GradientStop.ColorProperty, WingA[i]);
                        SetColorDirect(w.EdgeStop2, GradientStop.ColorProperty, WingInnerA[i]);
                        SetColorDirect(w.OuterRimStop, GradientStop.ColorProperty, WingEdgeOuter[i]);
                        SetColorDirect(w.InnerRimStop0, GradientStop.ColorProperty, rim0);
                        SetColorDirect(w.InnerRimStop1, GradientStop.ColorProperty, rim1);
                        SetColorDirect(w.LabelBrush, SolidColorBrush.ColorProperty, Colors.White);
                        SetColorDirect(w.WingTopStop0, GradientStop.ColorProperty, wt0);
                        SetColorDirect(w.WingTopStop1, GradientStop.ColorProperty, wt1);
                        SetColorDirect(w.WingTopStop2, GradientStop.ColorProperty, wt2);
                        SetColorDirect(w.WingBotStop0, GradientStop.ColorProperty, wb0);
                        SetColorDirect(w.WingBotStop1, GradientStop.ColorProperty, wb1);
                        SetColorDirect(w.WingBotStop2, GradientStop.ColorProperty, wb2);
                        SetColorDirect(w.WingTopEdgeStop0, GradientStop.ColorProperty, we0);
                        SetColorDirect(w.WingTopEdgeStop1, GradientStop.ColorProperty, we1A);
                        SetColorDirect(w.WingBotEdgeStop0, GradientStop.ColorProperty, we0);
                        SetColorDirect(w.WingBotEdgeStop1, GradientStop.ColorProperty, we1B);
                        SetColorDirect(w.SheenStop, GradientStop.ColorProperty, sheenCol);
                        w.WingTopScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                        w.WingBotScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                        w.Slide.BeginAnimation(TranslateTransform.XProperty, null);
                        w.LabelShift.BeginAnimation(TranslateTransform.XProperty, null);
                        w.WingTopScale.ScaleY = 1.0;
                        w.WingBotScale.ScaleY = 1.0;
                        w.Slide.X = ActiveSlideX;
                        w.LabelShift.X = ActiveLabelShiftX;
                    }
                    w.Body.StrokeThickness = 2.8;
                    w.BodyInnerRim.StrokeThickness = 1.4;
                }
                else
                {
                    Color fill0 = w.IsHovered ? BlendColor(RestOuter[i], RestRim[i], 0.25) : RestOuter[i];
                    Color fill1 = w.IsHovered ? BlendColor(RestMid[i], RestRim[i], 0.16) : RestMid[i];
                    Color fill2 = w.IsHovered ? BlendColor(RestInner, RestRim[i], 0.10) : RestInner;
                    Color rim0 = Color.FromArgb(0x98, 0xFF, 0xFF, 0xFF);
                    Color rim1 = Color.FromArgb(0x42, RestRim[i].R, RestRim[i].G, RestRim[i].B);
                    Color wt0 = Color.FromArgb(0x00, WingOuterA[i].R, WingOuterA[i].G, WingOuterA[i].B);
                    Color wt1 = Color.FromArgb(0x00, WingA[i].R, WingA[i].G, WingA[i].B);
                    Color wt2 = Color.FromArgb(0x00, WingInnerA[i].R, WingInnerA[i].G, WingInnerA[i].B);
                    Color wb0 = Color.FromArgb(0x00, WingOuterB[i].R, WingOuterB[i].G, WingOuterB[i].B);
                    Color wb1 = Color.FromArgb(0x00, WingB[i].R, WingB[i].G, WingB[i].B);
                    Color wb2 = Color.FromArgb(0x00, WingInnerB[i].R, WingInnerB[i].G, WingInnerB[i].B);
                    Color we0 = Color.FromArgb(0x00, WingEdgeOuter[i].R, WingEdgeOuter[i].G, WingEdgeOuter[i].B);
                    Color we1A = Color.FromArgb(0x00, WingInnerA[i].R, WingInnerA[i].G, WingInnerA[i].B);
                    Color we1B = Color.FromArgb(0x00, WingInnerB[i].R, WingInnerB[i].G, WingInnerB[i].B);
                    Color sheenCol = Color.FromArgb(0x48, 0xFF, 0xFF, 0xFF);

                    if (animate)
                    {
                        AnimateColor(w.BodyStop0, GradientStop.ColorProperty, fill0, ms);
                        AnimateColor(w.BodyStop1, GradientStop.ColorProperty, fill1, ms);
                        AnimateColor(w.BodyStop2, GradientStop.ColorProperty, fill2, ms);
                        AnimateColor(w.EdgeStop0, GradientStop.ColorProperty, RestEdgeOuter[i], ms);
                        AnimateColor(w.EdgeStop1, GradientStop.ColorProperty, RestRim[i], ms);
                        AnimateColor(w.EdgeStop2, GradientStop.ColorProperty, RestEdgeInner[i], ms);
                        AnimateColor(w.OuterRimStop, GradientStop.ColorProperty, RestOuterHairline[i], ms);
                        AnimateColor(w.InnerRimStop0, GradientStop.ColorProperty, rim0, ms);
                        AnimateColor(w.InnerRimStop1, GradientStop.ColorProperty, rim1, ms);
                        AnimateColor(w.LabelBrush, SolidColorBrush.ColorProperty, RestLabelColor, 90);
                        AnimateColor(w.WingTopStop0, GradientStop.ColorProperty, wt0, ms);
                        AnimateColor(w.WingTopStop1, GradientStop.ColorProperty, wt1, ms);
                        AnimateColor(w.WingTopStop2, GradientStop.ColorProperty, wt2, ms);
                        AnimateColor(w.WingBotStop0, GradientStop.ColorProperty, wb0, ms);
                        AnimateColor(w.WingBotStop1, GradientStop.ColorProperty, wb1, ms);
                        AnimateColor(w.WingBotStop2, GradientStop.ColorProperty, wb2, ms);
                        AnimateColor(w.WingTopEdgeStop0, GradientStop.ColorProperty, we0, ms);
                        AnimateColor(w.WingTopEdgeStop1, GradientStop.ColorProperty, we1A, ms);
                        AnimateColor(w.WingBotEdgeStop0, GradientStop.ColorProperty, we0, ms);
                        AnimateColor(w.WingBotEdgeStop1, GradientStop.ColorProperty, we1B, ms);
                        AnimateColor(w.SheenStop, GradientStop.ColorProperty, sheenCol, ms);

                        var closeTop = new DoubleAnimation(0.01, TimeSpan.FromMilliseconds(110))
                        {
                            EasingFunction = QuarticEaseIn,
                            FillBehavior = FillBehavior.HoldEnd
                        };
                        Timeline.SetDesiredFrameRate(closeTop, AmbientFps);
                        closeTop.Completed += (s, e) =>
                        {
                            if (w.StateVersion == ver && w.IsActive != true)
                            {
                                w.WingTop.Visibility = Visibility.Collapsed;
                                w.WingBot.Visibility = Visibility.Collapsed;
                            }
                        };
                        w.WingTopScale.BeginAnimation(ScaleTransform.ScaleYProperty, closeTop);
                        w.WingBotScale.BeginAnimation(ScaleTransform.ScaleYProperty, LocalAnim(0.01, 110, EasingMode.EaseIn));
                        w.Slide.BeginAnimation(TranslateTransform.XProperty, LocalAnim(0.0, 165, EasingMode.EaseOut));
                        w.LabelShift.BeginAnimation(TranslateTransform.XProperty, LocalAnim(0.0, 165, EasingMode.EaseOut));
                    }
                    else
                    {
                        SetColorDirect(w.BodyStop0, GradientStop.ColorProperty, fill0);
                        SetColorDirect(w.BodyStop1, GradientStop.ColorProperty, fill1);
                        SetColorDirect(w.BodyStop2, GradientStop.ColorProperty, fill2);
                        SetColorDirect(w.EdgeStop0, GradientStop.ColorProperty, RestEdgeOuter[i]);
                        SetColorDirect(w.EdgeStop1, GradientStop.ColorProperty, RestRim[i]);
                        SetColorDirect(w.EdgeStop2, GradientStop.ColorProperty, RestEdgeInner[i]);
                        SetColorDirect(w.OuterRimStop, GradientStop.ColorProperty, RestOuterHairline[i]);
                        SetColorDirect(w.InnerRimStop0, GradientStop.ColorProperty, rim0);
                        SetColorDirect(w.InnerRimStop1, GradientStop.ColorProperty, rim1);
                        SetColorDirect(w.LabelBrush, SolidColorBrush.ColorProperty, RestLabelColor);
                        SetColorDirect(w.WingTopStop0, GradientStop.ColorProperty, wt0);
                        SetColorDirect(w.WingTopStop1, GradientStop.ColorProperty, wt1);
                        SetColorDirect(w.WingTopStop2, GradientStop.ColorProperty, wt2);
                        SetColorDirect(w.WingBotStop0, GradientStop.ColorProperty, wb0);
                        SetColorDirect(w.WingBotStop1, GradientStop.ColorProperty, wb1);
                        SetColorDirect(w.WingBotStop2, GradientStop.ColorProperty, wb2);
                        SetColorDirect(w.WingTopEdgeStop0, GradientStop.ColorProperty, we0);
                        SetColorDirect(w.WingTopEdgeStop1, GradientStop.ColorProperty, we1A);
                        SetColorDirect(w.WingBotEdgeStop0, GradientStop.ColorProperty, we0);
                        SetColorDirect(w.WingBotEdgeStop1, GradientStop.ColorProperty, we1B);
                        SetColorDirect(w.SheenStop, GradientStop.ColorProperty, sheenCol);
                        w.WingTopScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                        w.WingBotScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                        w.Slide.BeginAnimation(TranslateTransform.XProperty, null);
                        w.LabelShift.BeginAnimation(TranslateTransform.XProperty, null);
                        w.WingTopScale.ScaleY = 0.01;
                        w.WingBotScale.ScaleY = 0.01;
                        w.WingTop.Visibility = Visibility.Collapsed;
                        w.WingBot.Visibility = Visibility.Collapsed;
                        w.Slide.X = 0.0;
                        w.LabelShift.X = 0.0;
                    }
                    w.Body.StrokeThickness = 2.6;
                    w.BodyInnerRim.StrokeThickness = 1.1;
                }
            }
        }

        private static int IndexOfMode(string mode)
        {
            for (int i = 0; i < SortKeys.Length; i++)
                if (string.Equals(SortKeys[i], mode, StringComparison.OrdinalIgnoreCase))
                    return i;
            return 0;
        }

        private static Color BlendColor(Color a, Color b, double t)
        {
            return Color.FromRgb(
                (byte)Math.Round(a.R + (b.R - a.R) * t),
                (byte)Math.Round(a.G + (b.G - a.G) * t),
                (byte)Math.Round(a.B + (b.B - a.B) * t));
        }

        private static void AnimateColor(Animatable target, DependencyProperty prop, Color to, int ms)
        {
            if (target == null || target.IsFrozen) return;
            var a = new ColorAnimation(to, TimeSpan.FromMilliseconds(Math.Max(1, ms)))
            {
                FillBehavior = FillBehavior.HoldEnd
            };
            Timeline.SetDesiredFrameRate(a, AmbientFps);
            a.Freeze();
            target.BeginAnimation(prop, a);
        }

        // ---- Animations --------------------------------------------------------------
        private static CubicEase MakeCubicEase(EasingMode mode)
        {
            var e = new CubicEase { EasingMode = mode };
            e.Freeze();
            return e;
        }

        private static QuarticEase MakeQuarticEase(EasingMode mode)
        {
            var e = new QuarticEase { EasingMode = mode };
            e.Freeze();
            return e;
        }

        private static DoubleAnimation DAnim(double from, double to, int ms, int delayMs, EasingFunctionBase ease)
        {
            var a = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(ms))
            {
                BeginTime = TimeSpan.FromMilliseconds(delayMs),
                FillBehavior = FillBehavior.HoldEnd
            };
            if (ease != null) a.EasingFunction = ease;
            Timeline.SetDesiredFrameRate(a, AmbientFps);
            a.Freeze();
            return a;
        }

        private static DoubleAnimation DAnim(double to, int ms, int delayMs, EasingFunctionBase ease)
        {
            var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms))
            {
                BeginTime = TimeSpan.FromMilliseconds(delayMs),
                FillBehavior = FillBehavior.HoldEnd
            };
            if (ease != null) a.EasingFunction = ease;
            Timeline.SetDesiredFrameRate(a, AmbientFps);
            a.Freeze();
            return a;
        }

        private static DoubleAnimationUsingKeyFrames KeyAnim(params Tuple<double, int>[] frames)
        {
            var k = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
            Timeline.SetDesiredFrameRate(k, AmbientFps);
            foreach (var f in frames)
                k.KeyFrames.Add(new EasingDoubleKeyFrame(f.Item1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(f.Item2)), EaseOut));
            k.Freeze();
            return k;
        }

        private static ScaleTransform EnsureScale(FrameworkElement el)
        {
            var st = el.RenderTransform as ScaleTransform;
            if (st == null)
            {
                st = new ScaleTransform(1, 1);
                el.RenderTransformOrigin = new Point(0.5, 0.5);
                el.RenderTransform = st;
            }
            return st;
        }

        private static ScaleTransform EnsureScaleAtHub(FrameworkElement el)
        {
            var st = el.RenderTransform as ScaleTransform;
            if (st == null)
            {
                st = new ScaleTransform(1, 1, HubX, HubY);
                el.RenderTransform = st;
            }
            st.CenterX = HubX;
            st.CenterY = HubY;
            return st;
        }

        private static RotateTransform EnsureRotateAtHub(FrameworkElement el)
        {
            var rt = el.RenderTransform as RotateTransform;
            if (rt == null)
            {
                rt = new RotateTransform(0, HubX, HubY);
                el.RenderTransform = rt;
            }
            rt.CenterX = HubX;
            rt.CenterY = HubY;
            return rt;
        }

        private static TranslateTransform EnsureTranslate(FrameworkElement el)
        {
            var tt = el.RenderTransform as TranslateTransform;
            if (tt == null)
            {
                tt = new TranslateTransform();
                el.RenderTransform = tt;
            }
            return tt;
        }

        private void PlayOpen()
        {
            var hubScale = EnsureScaleAtHub(_hub);
            var flagT = EnsureTranslate(_setFlag);
            var bannerT = EnsureTranslate(_banner);
            var fanRot = EnsureRotateAtHub(_fan);
            var okScale = EnsureScale(_okPad);

            // Pre-seed starting values so delayed animations don't flash at 100% first.
            _veil.Opacity = 0.0;
            _hub.Opacity = 0.0; hubScale.ScaleX = 0.62; hubScale.ScaleY = 0.62;
            _setFlag.Opacity = 0.0; flagT.X = -24;
            _banner.Opacity = 0.0; bannerT.X = 90;
            _fan.Opacity = 0.0; fanRot.Angle = 55;
            _defaultTab.Opacity = 0.0;
            _okPad.Opacity = 0.0; okScale.ScaleX = 0.5; okScale.ScaleY = 0.5;

            _veil.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 120, 0, EaseOut));

            var hubPop = KeyAnim(Tuple.Create(0.62, 0), Tuple.Create(1.04, 190), Tuple.Create(1.0, 260));
            hubScale.BeginAnimation(ScaleTransform.ScaleXProperty, hubPop);
            hubScale.BeginAnimation(ScaleTransform.ScaleYProperty, hubPop);
            _hub.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 170, 60, EaseOut));

            _setFlag.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 110, 40, EaseOut));
            flagT.BeginAnimation(TranslateTransform.XProperty, DAnim(-24, 0, 150, 40, EaseOut));

            _banner.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 150, 90, EaseOut));
            bannerT.BeginAnimation(TranslateTransform.XProperty, DAnim(90, 0, 180, 90, EaseOut));

            _fan.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 180, 150, EaseOut));
            fanRot.BeginAnimation(RotateTransform.AngleProperty, DAnim(55, 0, 220, 150, QuarticEaseOut));

            _defaultTab.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 140, 210, EaseOut));

            _okPad.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 140, 210, EaseOut));
            okScale.BeginAnimation(ScaleTransform.ScaleXProperty, DAnim(0.5, 1.0, 160, 210, EaseOut));
            okScale.BeginAnimation(ScaleTransform.ScaleYProperty, DAnim(0.5, 1.0, 160, 210, EaseOut));
        }

        private void PlayStep()
        {
            var hubScale = EnsureScaleAtHub(_hub);
            var bump = KeyAnim(Tuple.Create(1.0, 0), Tuple.Create(1.03, 60), Tuple.Create(1.0, 140));
            hubScale.BeginAnimation(ScaleTransform.ScaleXProperty, bump);
            hubScale.BeginAnimation(ScaleTransform.ScaleYProperty, bump);

            var flagT = EnsureTranslate(_setFlag);
            flagT.BeginAnimation(TranslateTransform.XProperty,
                KeyAnim(Tuple.Create(0.0, 0), Tuple.Create(10.0, 65), Tuple.Create(0.0, 160)));
        }

        private void PlayBoundaryWobble()
        {
            var rot = EnsureRotateAtHub(_fan);
            rot.BeginAnimation(RotateTransform.AngleProperty,
                KeyAnim(Tuple.Create(0.0, 0), Tuple.Create(6.0, 65), Tuple.Create(-6.0, 135), Tuple.Create(0.0, 210)));
        }

        private void PlayConfirmAndClose()
        {
            _isClosing = true;
            if (_idlePulse != null) _idlePulse.Stop();
            StopWedgeSheens();

            if (_flash != null && _hub.Children.Contains(_flash))
                _hub.Children.Remove(_flash);

            _flash = new Border
            {
                Width = 200,
                Height = 42,
                CornerRadius = new CornerRadius(21),
                Background = B(Colors.White),
                IsHitTestVisible = false
            };
            Place(_flash, HubX - 100, 516 - 21);
            _hub.Children.Add(_flash);
            _flash.BeginAnimation(OpacityProperty,
                KeyAnim(Tuple.Create(0.0, 0), Tuple.Create(0.95, 35), Tuple.Create(0.0, 120)));

            var fanRot = EnsureRotateAtHub(_fan);
            fanRot.BeginAnimation(RotateTransform.AngleProperty, DAnim(0, 45, 140, 70, EaseIn));
            _fan.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 140, 70, EaseIn));

            _banner.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 130, 70, EaseIn));
            _veil.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 160, 100, EaseIn));
            _defaultTab.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 110, 70, EaseIn));
            _okPad.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 110, 70, EaseIn));
            _setFlag.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 110, 70, EaseIn));

            var hubScale = EnsureScaleAtHub(_hub);
            hubScale.BeginAnimation(ScaleTransform.ScaleXProperty, DAnim(1.0, 0.35, 160, 250, EaseIn));
            hubScale.BeginAnimation(ScaleTransform.ScaleYProperty, DAnim(1.0, 0.35, 160, 250, EaseIn));
            _hub.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 160, 270, EaseIn));

            ScheduleCollapse(440);
        }

        private void PlayCancelAndClose()
        {
            _isClosing = true;
            if (_idlePulse != null) _idlePulse.Stop();
            StopWedgeSheens();

            _fan.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 140, 0, EaseIn));
            _banner.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 140, 0, EaseIn));
            _defaultTab.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 120, 0, EaseIn));
            _okPad.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 120, 0, EaseIn));
            _setFlag.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 120, 0, EaseIn));
            _veil.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 160, 0, EaseIn));

            var hubScale = EnsureScaleAtHub(_hub);
            hubScale.BeginAnimation(ScaleTransform.ScaleXProperty, DAnim(1.0, 0.4, 160, 0, EaseIn));
            hubScale.BeginAnimation(ScaleTransform.ScaleYProperty, DAnim(1.0, 0.4, 160, 0, EaseIn));
            _hub.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 160, 0, EaseIn));

            ScheduleCollapse(200);
        }

        private void StopCollapseTimer()
        {
            if (_collapseTimer != null)
            {
                _collapseTimer.Stop();
                _collapseTimer = null;
            }
        }

        private void ScheduleCollapse(int ms)
        {
            StopCollapseTimer();
            _collapseTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(ms)
            };
            _collapseTimer.Tick += (s, e) =>
            {
                StopCollapseTimer();
                Hide();
                ResetTransforms();
            };
            _collapseTimer.Start();
        }

        private void ResetTransforms()
        {
            if (_flash != null && _hub.Children.Contains(_flash))
            {
                _hub.Children.Remove(_flash);
                _flash = null;
            }

            UIElement[] els = { _veil, _banner, _fan, _hub, _defaultTab, _okPad, _setFlag };
            foreach (var el in els)
            {
                el.BeginAnimation(OpacityProperty, null);
                el.Opacity = 1.0;
            }
            if (_pill != null)
            {
                _pill.BeginAnimation(OpacityProperty, null);
                _pill.Opacity = 1.0;
            }

            var hs = EnsureScaleAtHub(_hub);
            hs.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            hs.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            hs.ScaleX = 1; hs.ScaleY = 1;

            var os = EnsureScale(_okPad);
            os.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            os.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            os.ScaleX = 1; os.ScaleY = 1;

            var ft = EnsureTranslate(_setFlag);
            ft.BeginAnimation(TranslateTransform.XProperty, null);
            ft.X = 0;

            var bt = EnsureTranslate(_banner);
            bt.BeginAnimation(TranslateTransform.XProperty, null);
            bt.BeginAnimation(TranslateTransform.YProperty, null);
            bt.X = 0; bt.Y = 0;

            var fr = EnsureRotateAtHub(_fan);
            fr.BeginAnimation(RotateTransform.AngleProperty, null);
            fr.Angle = 0;
        }
    }
}
