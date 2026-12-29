using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace SpinWheelApp
{
    /// <summary>
    /// Reproduction 100 % vectorielle de l'écran circulaire WACCA (remplace background.mp4) :
    ///   - fond radial sombre + bandes diagonales techniques + 12 séparateurs radiaux
    ///   - bandeau supérieur incurvé bleu-cyan (arche mini-vignettes / zone switch)
    ///   - couloir sombre horizontal encadré de rails blancs et liserés néon
    ///   - halo de sélection respirant centré exactement derrière la pochette centrale
    ///   - barre inférieure jaune -> spectre néon + ticker défilant (marquee)
    ///   - plancher sombre violet avec arc lumineux rose -> cyan + badge sunburst 決定
    ///   - anneau externe néon arc-en-ciel rotatif mis en cache GPU (BitmapCache)
    ///   - 4 flèches directionnelles N/E/S/O isolées sur leur propre calque masquable
    /// </summary>
    public class WaccaBackground : Viewbox
    {
        // ---- espace de conception -----------------------------------------
        public const double DesignW = 1000.0;
        public const double DesignH = 1000.0;
        public const double CenterX = 500.0;
        public const double CenterY = 500.0;
        public const double WheelCenterY = 496.0;

        public const double OuterClipRadius = 490.0;
        public const double RingOuterRadius = 486.0;
        public const double RingInnerRadius = 450.0;
        public const double InnerClipRadius = 446.0;

        // ---- paramètres publics -------------------------------------------
        public double RingSpeedSeconds = 6.0;
        public double SunburstSpeedSeconds = 9.0;
        public double GlowPeriodSeconds = 1.8;
        public int RingSegments = 144;

        // ---- calques visuels ----------------------------------------------
        private readonly Canvas _root = new Canvas { Width = DesignW, Height = DesignH };
        private readonly Canvas _interior = new Canvas { Width = DesignW, Height = DesignH };
        private readonly Canvas _ringHost = new Canvas { Width = DesignW, Height = DesignH, IsHitTestVisible = false };
        private readonly RotateTransform _ringRot = new RotateTransform(0, CenterX, CenterY);
        private readonly Canvas _arrowsHost = new Canvas { Width = DesignW, Height = DesignH, IsHitTestVisible = false };

        private Ellipse _glow;
        private RadialGradientBrush _glowBrush;
        private GradientStop _glowStopInner;
        private GradientStop _glowStopMid;
        private GradientStop _glowStopOuter;
        private readonly ScaleTransform _glowScale = new ScaleTransform(1.0, 1.0);

        private Border _highwayGlowLineTop;
        private Border _highwayGlowLineBottom;

        // Le sunburst rotatif (12 pointes + ellipse jaune centrale) a été supprimé :
        // il est remplacé par le pad magenta « 決定 » translucide du launcher (STEP 4).
        private SolidColorBrush _stampBrush;

        private Canvas _marqueeClip;
        private TextBlock _marquee;
        private readonly TranslateTransform _marqueeTr = new TranslateTransform();
        private string _lastMarqueeText = "";

        private double _ringTint = 1.0;                            // 1 = arc-en-ciel complet
        private bool _isRunning = false;
        private Color _accent = Color.FromRgb(0x80, 0xFF, 0x5A);       // wheel glow (matches SetAccent)
        private Color _stamp = Color.FromRgb(0xFF, 0x2D, 0x8F);        // rose 決定
        private Color _themeAccent = Color.FromRgb(0x00, 0x7A, 0xCC);  // Games blue base
        private Color _themeFooter = Color.FromRgb(0x7C, 0xFF, 0x6B);  // replaces the yellow bar

        // Cached layer refs (refreshed when SetThemeColors runs)
        private Canvas _bgHost;
        private Canvas _archHost;
        private Canvas _deckHost;

        // Mutable stops & brushes driven by SetThemeColors(...)
        private GradientStop _bgStop0, _bgStop1, _bgStop2;
        private SolidColorBrush _stripeBrush, _techRingBrush, _divBrush;

        private GradientStop _archStop0, _archStop1, _archStop2, _archStop3, _archStop4;
        private SolidColorBrush _archStrokeBrush, _archFacetBrush, _capBorderBrush;
        private GradientStop _capStop0, _capStop1;

        private GradientStop _hwStop0, _hwStop1, _hwStop2;
        private SolidColorBrush _hwGridBrush;

        private GradientStop _deckStop0, _deckStop1, _deckStop2, _deckStop3;
        private SolidColorBrush _deckBottomLineBrush;
        private GradientStop _footStop0, _footStop1;

        public WaccaBackground()
        {
            Width = DesignW;
            Height = DesignH;
            Stretch = Stretch.Uniform;
            IsHitTestVisible = false;
            Child = _root;

            var outerClip = new EllipseGeometry(new Point(CenterX, CenterY), OuterClipRadius, OuterClipRadius);
            outerClip.Freeze();
            _root.Clip = outerClip;

            var innerClip = new EllipseGeometry(new Point(CenterX, CenterY), InnerClipRadius, InnerClipRadius);
            innerClip.Freeze();
            _interior.Clip = innerClip;

            BuildInteriorBackdrop();
            BuildTopRibbonArch();
            BuildHighwayBand();
            BuildGlow();
            BuildBottomDeck();
            BuildMarquee();
            _root.Children.Add(_interior);

            BuildRing();
            BuildSegmentsAndArrows();

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (!_isRunning)
                Start();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            Stop();
        }
        private void BuildInteriorBackdrop()
        {
            var bgHost = new Canvas { Width = DesignW, Height = DesignH, IsHitTestVisible = false };

            _bgStop0 = new GradientStop(Color.FromRgb(0x1E, 0x16, 0x4E), 0.0);
            _bgStop1 = new GradientStop(Color.FromRgb(0x0B, 0x08, 0x24), 0.55);
            _bgStop2 = new GradientStop(Color.FromRgb(0x04, 0x03, 0x10), 1.0);

            var bgBrush = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.5, 0.28),
                Center = new Point(0.5, 0.48),
                RadiusX = 0.65,
                RadiusY = 0.65
            };
            bgBrush.GradientStops.Add(_bgStop0);
            bgBrush.GradientStops.Add(_bgStop1);
            bgBrush.GradientStops.Add(_bgStop2);
            // do NOT Freeze() - mutated by SetThemeColors()

            var baseDisc = new Ellipse
            {
                Width = InnerClipRadius * 2,
                Height = InnerClipRadius * 2,
                Fill = bgBrush
            };
            Place(baseDisc, CenterX - InnerClipRadius, CenterY - InnerClipRadius);
            bgHost.Children.Add(baseDisc);

            _stripeBrush = new SolidColorBrush(Color.FromArgb(0x12, 0x6E, 0xA8, 0xFF));
            for (int x = -300; x < 1200; x += 92)
            {
                var fig = new PathFigure { StartPoint = new Point(x, 0), IsClosed = true };
                fig.Segments.Add(new LineSegment(new Point(x + 34, 0), true));
                fig.Segments.Add(new LineSegment(new Point(x - 220, 1000), true));
                fig.Segments.Add(new LineSegment(new Point(x - 254, 1000), true));
                var geo = new PathGeometry();
                geo.Figures.Add(fig);
                geo.Freeze();
                bgHost.Children.Add(new Path { Data = geo, Fill = _stripeBrush });
            }

            double[] techRadii = { 215, 295, 378 };
            _techRingBrush = new SolidColorBrush(Color.FromArgb(0x20, 0x7A, 0xB8, 0xFF));
            foreach (double r in techRadii)
            {
                var ring = new Ellipse
                {
                    Width = r * 2,
                    Height = r * 2,
                    Stroke = _techRingBrush,
                    StrokeThickness = 1.0,
                    Fill = Brushes.Transparent
                };
                Place(ring, CenterX - r, CenterY - r);
                bgHost.Children.Add(ring);
            }

            // 12 séparateurs radiaux (alignés sur 12h, sens horaire)
            _divBrush = new SolidColorBrush(Color.FromArgb(0x28, 0x96, 0xAA, 0xE6));
            for (int i = 0; i < 12; i++)
            {
                double a = i * 30.0 * Math.PI / 180.0 - Math.PI / 2.0;
                double r0 = 240.0;
                double r1 = InnerClipRadius;
                bgHost.Children.Add(new Line
                {
                    X1 = CenterX + r0 * Math.Cos(a),
                    Y1 = CenterY + r0 * Math.Sin(a),
                    X2 = CenterX + r1 * Math.Cos(a),
                    Y2 = CenterY + r1 * Math.Sin(a),
                    Stroke = _divBrush,
                    StrokeThickness = 1.0
                });
            }

            bgHost.CacheMode = new BitmapCache();
            _bgHost = bgHost;
            _interior.Children.Add(bgHost);
        }

        private void BuildTopRibbonArch()
        {
            var archHost = new Canvas { Width = DesignW, Height = DesignH, IsHitTestVisible = false };

            _archStop0 = new GradientStop(Color.FromArgb(0xD8, 0x05, 0x26, 0x62), 0.0);
            _archStop1 = new GradientStop(Color.FromArgb(0xEC, 0x00, 0x7A, 0xCC), 0.25);
            _archStop2 = new GradientStop(Color.FromArgb(0xF0, 0x00, 0xB8, 0xF0), 0.50);
            _archStop3 = new GradientStop(Color.FromArgb(0xEC, 0x00, 0x7A, 0xCC), 0.75);
            _archStop4 = new GradientStop(Color.FromArgb(0xD8, 0x05, 0x26, 0x62), 1.0);

            var grad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            grad.GradientStops.Add(_archStop0);
            grad.GradientStops.Add(_archStop1);
            grad.GradientStops.Add(_archStop2);
            grad.GradientStops.Add(_archStop3);
            grad.GradientStops.Add(_archStop4);
            // do NOT Freeze() - mutated by SetThemeColors()

            var topBar = new PathFigure { StartPoint = new Point(40, 290), IsClosed = true };
            topBar.Segments.Add(new QuadraticBezierSegment(new Point(500, 224), new Point(960, 290), true));
            topBar.Segments.Add(new LineSegment(new Point(960, 356), true));
            topBar.Segments.Add(new QuadraticBezierSegment(new Point(500, 304), new Point(40, 356), true));
            var archGeo = new PathGeometry();
            archGeo.Figures.Add(topBar);
            archGeo.Freeze();
            archHost.Children.Add(new Path { Data = archGeo, Fill = grad });

            var topLineFig = new PathFigure { StartPoint = new Point(40, 290), IsClosed = false };
            topLineFig.Segments.Add(new QuadraticBezierSegment(new Point(500, 224), new Point(960, 290), true));
            var topLineGeo = new PathGeometry();
            topLineGeo.Figures.Add(topLineFig);
            topLineGeo.Freeze();
            _archStrokeBrush = new SolidColorBrush(Color.FromArgb(0xC0, 0xCC, 0xF4, 0xFF));
            archHost.Children.Add(new Path
            {
                Data = topLineGeo,
                Stroke = _archStrokeBrush,
                StrokeThickness = 2.0
            });

            _archFacetBrush = new SolidColorBrush(Color.FromArgb(0x38, 0x03, 0x10, 0x30));
            for (int i = 0; i < 6; i++)
            {
                double x = 145 + i * 124;
                var f = new PathFigure { StartPoint = new Point(x, 266), IsClosed = true };
                f.Segments.Add(new LineSegment(new Point(x + 28, 266), true));
                f.Segments.Add(new LineSegment(new Point(x + 6, 344), true));
                f.Segments.Add(new LineSegment(new Point(x - 22, 344), true));
                var g = new PathGeometry();
                g.Figures.Add(f);
                g.Freeze();
                archHost.Children.Add(new Path { Data = g, Fill = _archFacetBrush });
            }

            _capStop0 = new GradientStop(Color.FromArgb(0xE0, 0x0A, 0x0E, 0x26), 0.0);
            _capStop1 = new GradientStop(Color.FromArgb(0xA0, 0x14, 0x1E, 0x4A), 1.0);
            var capGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            capGrad.GradientStops.Add(_capStop0);
            capGrad.GradientStops.Add(_capStop1);
            // do NOT Freeze() - mutated by SetThemeColors()

            _capBorderBrush = new SolidColorBrush(Color.FromArgb(0x70, 0xA0, 0xD4, 0xFF));
            var cap = new Border
            {
                Width = 440,
                Height = 64,
                CornerRadius = new CornerRadius(14),
                Background = capGrad,
                BorderBrush = _capBorderBrush,
                BorderThickness = new Thickness(1.5),
                Child = new TextBlock
                {
                    Text = "WaccaCircle",
                    FontSize = 20, // bump to 22-24 if you want it slightly larger
                    FontWeight = FontWeights.Bold,
                    Foreground = FreezeBrush(Color.FromRgb(0xE8, 0xF2, 0xFF)),
                    TextAlignment = TextAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            Place(cap, CenterX - 220, 132);
            archHost.Children.Add(cap);

            archHost.CacheMode = new BitmapCache();
            _archHost = archHost;
            _interior.Children.Add(archHost);
        }

        private void BuildHighwayBand()
        {
            var hwHost = new Canvas { Width = DesignW, Height = DesignH, IsHitTestVisible = false };

            _hwStop0 = new GradientStop(Color.FromArgb(0xD8, 0x05, 0x09, 0x1C), 0.0);
            _hwStop1 = new GradientStop(Color.FromArgb(0xB8, 0x10, 0x16, 0x38), 0.5);
            _hwStop2 = new GradientStop(Color.FromArgb(0xDC, 0x06, 0x08, 0x18), 1.0);
            var bandGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            bandGrad.GradientStops.Add(_hwStop0);
            bandGrad.GradientStops.Add(_hwStop1);
            bandGrad.GradientStops.Add(_hwStop2);
            // do NOT Freeze()

            var band = new Rectangle { Width = DesignW, Height = 276, Fill = bandGrad };
            Place(band, 0, 358);
            hwHost.Children.Add(band);

            _hwGridBrush = new SolidColorBrush(Color.FromArgb(0x1E, 0x8A, 0xB8, 0xFF));
            for (int y = 398; y <= 598; y += 50)
                hwHost.Children.Add(new Line { X1 = 0, Y1 = y, X2 = DesignW, Y2 = y, Stroke = _hwGridBrush, StrokeThickness = 1.0 });

            var railBrush = FreezeBrush(Color.FromArgb(0xEC, 0xF0, 0xF6, 0xFF));
            var railTop = new Rectangle { Width = DesignW, Height = 4, Fill = railBrush };
            Place(railTop, 0, 356);
            hwHost.Children.Add(railTop);

            var railBottom = new Rectangle { Width = DesignW, Height = 4, Fill = railBrush };
            Place(railBottom, 0, 632);
            hwHost.Children.Add(railBottom);

            var accentRail = FreezeBrush(Color.FromArgb(0xB8, _accent.R, _accent.G, _accent.B));
            _highwayGlowLineTop = new Border { Width = DesignW, Height = 3, Background = accentRail };
            Place(_highwayGlowLineTop, 0, 360);
            hwHost.Children.Add(_highwayGlowLineTop);

            _highwayGlowLineBottom = new Border { Width = DesignW, Height = 3, Background = accentRail };
            Place(_highwayGlowLineBottom, 0, 629);
            hwHost.Children.Add(_highwayGlowLineBottom);

            _interior.Children.Add(hwHost);
        }
        private void BuildGlow()
        {
            double rg = 196.0;
            _glow = new Ellipse
            {
                Width = rg * 2.0,
                Height = rg * 2.0,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _glowScale,
                IsHitTestVisible = false
            };
            Place(_glow, CenterX - rg, WheelCenterY - rg);
            _interior.Children.Add(_glow);
            SetAccent(_accent);
        }

        private void BuildBottomDeck()
        {
            var deckHost = new Canvas { Width = DesignW, Height = DesignH, IsHitTestVisible = false };

            _deckStop0 = new GradientStop(_themeFooter, 0.0);
            _deckStop1 = new GradientStop(Lerp(_themeFooter, Colors.Black, 0.12), 0.44);
            _deckStop2 = new GradientStop(Color.FromRgb(0x2B, 0x13, 0x52), 0.54);
            _deckStop3 = new GradientStop(Color.FromRgb(0x11, 0x09, 0x28), 1.0);

            var barBg = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            barBg.GradientStops.Add(_deckStop0);
            barBg.GradientStops.Add(_deckStop1);
            barBg.GradientStops.Add(_deckStop2);
            barBg.GradientStops.Add(_deckStop3);
            // do NOT Freeze()

            var deckRect = new Rectangle { Width = DesignW, Height = 52, Fill = barBg };
            Place(deckRect, 0, 714);
            deckHost.Children.Add(deckRect);

            var stripeAccent = FreezeBrush(Color.FromArgb(0x28, 0xFF, 0xFF, 0xFF));
            for (int x = 80; x < 480; x += 48)
            {
                var f = new PathFigure { StartPoint = new Point(x, 714), IsClosed = true };
                f.Segments.Add(new LineSegment(new Point(x + 22, 714), true));
                f.Segments.Add(new LineSegment(new Point(x + 4, 766), true));
                f.Segments.Add(new LineSegment(new Point(x - 18, 766), true));
                var g = new PathGeometry();
                g.Figures.Add(f);
                g.Freeze();
                deckHost.Children.Add(new Path { Data = g, Fill = stripeAccent });
            }

            deckHost.Children.Add(new Line
            {
                X1 = 0,
                Y1 = 714,
                X2 = DesignW,
                Y2 = 714,
                Stroke = FreezeBrush(Color.FromArgb(0xB0, 0xFF, 0xFF, 0xFF)),
                StrokeThickness = 1.5
            });
            _deckBottomLineBrush = new SolidColorBrush(Color.FromArgb(0x90, 0x00, 0xD4, 0xFF));
            deckHost.Children.Add(new Line
            {
                X1 = 0,
                Y1 = 766,
                X2 = DesignW,
                Y2 = 766,
                Stroke = _deckBottomLineBrush,
                StrokeThickness = 1.5
            });

            var specGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            specGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0x2D, 0x8F), 0.0));
            specGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0x99, 0x00), 0.30));
            specGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0xEE, 0x00), 0.55));
            specGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0x37, 0xE3, 0x6B), 0.80));
            specGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0x00, 0xD8, 0xFF), 1.0));
            specGrad.Freeze();

            var spectrumPill = new Border
            {
                Width = 300,
                Height = 14,
                CornerRadius = new CornerRadius(7),
                Background = specGrad,
                BorderBrush = FreezeBrush(Color.FromArgb(0xC0, 0xFF, 0xFF, 0xFF)),
                BorderThickness = new Thickness(1.0)
            };
            Place(spectrumPill, 536, 733);
            deckHost.Children.Add(spectrumPill);

            _footStop0 = new GradientStop(Color.FromArgb(0x6E, 0x16, 0x0A, 0x36), 0.0);
            _footStop1 = new GradientStop(Color.FromArgb(0x8A, 0x0B, 0x04, 0x1C), 1.0);
            var footGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            footGrad.GradientStops.Add(_footStop0);
            footGrad.GradientStops.Add(_footStop1);
            // do NOT Freeze()

            var footerRect = new Rectangle { Width = DesignW, Height = 200, Fill = footGrad };
            Place(footerRect, 0, 766);
            deckHost.Children.Add(footerRect);

            var rimGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            rimGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0x2D, 0x8F), 0.0));
            rimGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0x52, 0xC6), 0.45));
            rimGrad.GradientStops.Add(new GradientStop(Color.FromRgb(0x23, 0xC4, 0xE0), 1.0));
            rimGrad.Freeze();

            var arcFig = new PathFigure { StartPoint = new Point(110, 822), IsClosed = false };
            arcFig.Segments.Add(new QuadraticBezierSegment(new Point(500, 804), new Point(890, 822), true));
            var arcGeo = new PathGeometry();
            arcGeo.Figures.Add(arcFig);
            arcGeo.Freeze();
            deckHost.Children.Add(new Path { Data = arcGeo, Stroke = rimGrad, StrokeThickness = 3.0 });

            BuildLowerHalfGeometry(deckHost);

            deckHost.CacheMode = new BitmapCache();
            _deckHost = deckHost;
            _interior.Children.Add(deckHost);
        }

        /// <summary>
        /// STEP 2 : prolonge la géométrie du décor (grille diagonale, petits carrés
        /// évidés/translucides, diviseurs radiaux, symboles + et ×) sur toute la
        /// moitié inférieure, dans les tons bleu-nuit (#101535 / #11072A / #0B0824),
        /// plus les panneaux de trame (halftone) aux extrémités gauche/droite du bandeau.
        /// Tout est gelé (Freeze) et non-hit-testable ; la couche garde son BitmapCache.
        /// </summary>
        private void BuildLowerHalfGeometry(Canvas host)
        {
            var navyLine = FreezeBrush(Color.FromArgb(0x2E, 0x10, 0x15, 0x35));
            var navyLine2 = FreezeBrush(Color.FromArgb(0x26, 0x11, 0x07, 0x2A));
            var deepLine = FreezeBrush(Color.FromArgb(0x22, 0x0B, 0x08, 0x24));
            var squareFill = FreezeBrush(Color.FromArgb(0x18, 0x10, 0x15, 0x35));
            var squareStroke = FreezeBrush(Color.FromArgb(0x3A, 0x2A, 0x3A, 0x6E));
            var plusStroke = FreezeBrush(Color.FromArgb(0x33, 0x4B, 0xC8, 0xD3));
            var crossStroke = FreezeBrush(Color.FromArgb(0x2B, 0xC8, 0x1E, 0xBA));

            // --- grille diagonale (descend jusqu'en bas du disque) ---
            for (int k = -14; k <= 14; k++)
            {
                double off = k * 62.0;
                var g = new Line
                {
                    X1 = 500 + off - 260, Y1 = 700,
                    X2 = 500 + off + 260, Y2 = 1000,
                    Stroke = (k % 2 == 0) ? navyLine : navyLine2,
                    StrokeThickness = 1.0,
                    IsHitTestVisible = false
                };
                host.Children.Add(g);
            }

            // --- diviseurs radiaux depuis le centre vers la moitié inférieure ---
            for (int i = 0; i < 12; i++)
            {
                double ang = (180.0 + i * (180.0 / 11.0)) * Math.PI / 180.0;
                double dx = Math.Cos(ang), dy = Math.Sin(ang);
                host.Children.Add(new Line
                {
                    X1 = CenterX + dx * 150.0, Y1 = CenterY + dy * 150.0,
                    X2 = CenterX + dx * 440.0, Y2 = CenterY + dy * 440.0,
                    Stroke = deepLine,
                    StrokeThickness = 1.0,
                    IsHitTestVisible = false
                });
            }

            // --- petits carrés évidés / translucides éparpillés ---
            int[] sqX = { 120, 196, 268, 340, 660, 732, 804, 880, 160, 840, 300, 700 };
            int[] sqY = { 800, 838, 872, 906, 806, 842, 878, 902, 940, 946, 962, 958 };
            int[] sqS = { 16, 12, 20, 14, 18, 12, 22, 14, 16, 12, 20, 16 };
            for (int i = 0; i < sqX.Length; i++)
            {
                var sq = new Rectangle
                {
                    Width = sqS[i],
                    Height = sqS[i],
                    Fill = squareFill,
                    Stroke = squareStroke,
                    StrokeThickness = 1.0,
                    IsHitTestVisible = false,
                    RenderTransform = new RotateTransform(45, sqS[i] / 2.0, sqS[i] / 2.0)
                };
                Place(sq, sqX[i], sqY[i]);
                host.Children.Add(sq);
            }

            // --- symboles + et × traversants ---
            for (int i = 0; i < 8; i++)
            {
                double cx = 150 + i * 100.0;
                double cy = 780 + (i % 3) * 62.0;
                double s = 9.0;
                bool isPlus = (i % 2 == 0);
                var brush = isPlus ? plusStroke : crossStroke;
                if (isPlus)
                {
                    host.Children.Add(new Line { X1 = cx - s, Y1 = cy, X2 = cx + s, Y2 = cy, Stroke = brush, StrokeThickness = 1.4, IsHitTestVisible = false });
                    host.Children.Add(new Line { X1 = cx, Y1 = cy - s, X2 = cx, Y2 = cy + s, Stroke = brush, StrokeThickness = 1.4, IsHitTestVisible = false });
                }
                else
                {
                    host.Children.Add(new Line { X1 = cx - s, Y1 = cy - s, X2 = cx + s, Y2 = cy + s, Stroke = brush, StrokeThickness = 1.4, IsHitTestVisible = false });
                    host.Children.Add(new Line { X1 = cx - s, Y1 = cy + s, X2 = cx + s, Y2 = cy - s, Stroke = brush, StrokeThickness = 1.4, IsHitTestVisible = false });
                }
            }

            // --- panneaux de trame (halftone) aux extrémités du bandeau sombre ---
            var dotBrush = FreezeBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF));
            for (int side = 0; side < 2; side++)
            {
                double originX = (side == 0) ? 12.0 : 900.0;
                for (int r = 0; r < 5; r++)
                {
                    for (int c = 0; c < 5; c++)
                    {
                        var dot = new Ellipse
                        {
                            Width = 3.2,
                            Height = 3.2,
                            Fill = dotBrush,
                            IsHitTestVisible = false
                        };
                        Place(dot, originX + c * 8.0, 720 + r * 8.0);
                        host.Children.Add(dot);
                    }
                }
            }
        }

        private void BuildMarquee()
        {
            var tickerBg = new Border
            {
                Width = 500,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                Background = FreezeBrush(Color.FromArgb(0xB0, 0x08, 0x04, 0x18)),
                BorderBrush = FreezeBrush(Color.FromArgb(0x55, 0x9F, 0xB8, 0xFF)),
                BorderThickness = new Thickness(1.0)
            };
            Place(tickerBg, CenterX - 250, 774);
            _interior.Children.Add(tickerBg);

            _marqueeClip = new Canvas
            {
                Width = 476,
                Height = 28,
                ClipToBounds = true,
                IsHitTestVisible = false
            };
            Place(_marqueeClip, CenterX - 238, 774);

            _marquee = new TextBlock
            {
                Text = "",
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Foreground = FreezeBrush(Color.FromRgb(0xC2, 0xD2, 0xFF)),
                RenderTransform = _marqueeTr
            };
            Canvas.SetTop(_marquee, 2);
            _marqueeClip.Children.Add(_marquee);
            _interior.Children.Add(_marqueeClip);
        }

        // BuildSunburst() supprimé (STEP 2) : le sunburst rotatif 12 pointes + ellipse
        // jaune centrale ne fait plus partie du décor vectoriel (aucun appel restant).
        // Le pad « 決定 » est désormais redessiné par le launcher (pad magenta
        // translucide, STEP 4).
        private const int RingWedgeCount = 24;
        private Path[] _ringPaths;

        private void BuildRing()
        {
            _ringHost.Children.Clear();
            _ringPaths = new Path[RingWedgeCount];
            double step = 360.0 / RingWedgeCount;
            const double overlap = 0.35; // prevents sub-pixel AA seams while rotating

            for (int i = 0; i < RingWedgeCount; i++)
            {
                double a0 = i * step;
                double a1 = a0 + step;
                double r0 = a0 * Math.PI / 180.0 - Math.PI / 2.0;
                double r1 = (a1 + overlap) * Math.PI / 180.0 - Math.PI / 2.0;

                Point oA = new Point(CenterX + RingOuterRadius * Math.Cos(r0), CenterY + RingOuterRadius * Math.Sin(r0));
                Point oB = new Point(CenterX + RingOuterRadius * Math.Cos(r1), CenterY + RingOuterRadius * Math.Sin(r1));
                Point iB = new Point(CenterX + RingInnerRadius * Math.Cos(r1), CenterY + RingInnerRadius * Math.Sin(r1));
                Point iA = new Point(CenterX + RingInnerRadius * Math.Cos(r0), CenterY + RingInnerRadius * Math.Sin(r0));

                var fig = new PathFigure { StartPoint = oA, IsClosed = true };
                fig.Segments.Add(new ArcSegment(oB, new Size(RingOuterRadius, RingOuterRadius), 0, false, SweepDirection.Clockwise, true));
                fig.Segments.Add(new LineSegment(iB, true));
                fig.Segments.Add(new ArcSegment(iA, new Size(RingInnerRadius, RingInnerRadius), 0, false, SweepDirection.Counterclockwise, true));
                var geo = new PathGeometry();
                geo.Figures.Add(fig);
                geo.Freeze();

                var p = new Path { Data = geo, IsHitTestVisible = false };
                _ringPaths[i] = p;
                _ringHost.Children.Add(p);
            }

            RebuildRingColors();

            _ringHost.RenderTransform = _ringRot;
            _ringHost.CacheMode = null;
            _root.Children.Add(_ringHost);

            var sep = new Ellipse
            {
                Width = RingInnerRadius * 2,
                Height = RingInnerRadius * 2,
                Stroke = FreezeBrush(Color.FromArgb(0xC0, 0x06, 0x08, 0x16)),
                StrokeThickness = 4.0,
                Fill = Brushes.Transparent,
                IsHitTestVisible = false
            };
            Place(sep, CenterX - RingInnerRadius, CenterY - RingInnerRadius);
            _root.Children.Add(sep);

            var bezel = new Ellipse
            {
                Width = InnerClipRadius * 2,
                Height = InnerClipRadius * 2,
                Stroke = FreezeBrush(Color.FromArgb(0xB8, 0xD4, 0xE4, 0xFF)),
                StrokeThickness = 2.5,
                Fill = Brushes.Transparent,
                IsHitTestVisible = false
            };
            Place(bezel, CenterX - InnerClipRadius, CenterY - InnerClipRadius);
            _root.Children.Add(bezel);
        }

        private void RebuildRingColors()
        {
            if (_ringPaths == null) return;
            double step = 360.0 / RingWedgeCount;
            double rMid = (RingInnerRadius + RingOuterRadius) * 0.5;
            var neutral = Color.FromRgb(0x9F, 0xB0, 0xE8);

            for (int i = 0; i < RingWedgeCount; i++)
            {
                double a0 = i * step;
                double a1 = a0 + step;

                Color c0 = HsvToColor(a0, 0.88 * _ringTint, 1.0);
                Color c1 = HsvToColor(a1, 0.88 * _ringTint, 1.0);
                if (_ringTint < 1.0)
                {
                    c0 = Lerp(neutral, c0, _ringTint);
                    c1 = Lerp(neutral, c1, _ringTint);
                }

                double r0 = a0 * Math.PI / 180.0 - Math.PI / 2.0;
                double r1 = a1 * Math.PI / 180.0 - Math.PI / 2.0;

                var brush = new LinearGradientBrush
                {
                    MappingMode = BrushMappingMode.Absolute,
                    StartPoint = new Point(CenterX + rMid * Math.Cos(r0), CenterY + rMid * Math.Sin(r0)),
                    EndPoint = new Point(CenterX + rMid * Math.Cos(r1), CenterY + rMid * Math.Sin(r1))
                };
                brush.GradientStops.Add(new GradientStop(c0, 0.0));
                brush.GradientStops.Add(new GradientStop(c1, 1.0));
                brush.Freeze();

                _ringPaths[i].Fill = brush;
            }
        }

        private static Path WedgePath(double cx, double cy, double rIn, double rOut,
                                      double aDeg0, double aDeg1, Color color)
        {
            double a0 = aDeg0 * Math.PI / 180.0 - Math.PI / 2.0;
            double a1 = aDeg1 * Math.PI / 180.0 - Math.PI / 2.0;
            Point oA = new Point(cx + rOut * Math.Cos(a0), cy + rOut * Math.Sin(a0));
            Point oB = new Point(cx + rOut * Math.Cos(a1), cy + rOut * Math.Sin(a1));
            Point iB = new Point(cx + rIn * Math.Cos(a1), cy + rIn * Math.Sin(a1));
            Point iA = new Point(cx + rIn * Math.Cos(a0), cy + rIn * Math.Sin(a0));

            var fig = new PathFigure { StartPoint = oA, IsClosed = true };
            fig.Segments.Add(new ArcSegment(oB, new Size(rOut, rOut), 0, false, SweepDirection.Clockwise, true));
            fig.Segments.Add(new LineSegment(iB, true));
            fig.Segments.Add(new ArcSegment(iA, new Size(rIn, rIn), 0, false, SweepDirection.Counterclockwise, true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();

            return new Path { Data = geo, Fill = FreezeBrush(color) };
        }

        private void BuildSegmentsAndArrows()
        {
            _arrowsHost.Children.Clear();
            ArrowNub(0);
            ArrowNub(90);
            ArrowNub(180);
            ArrowNub(270);
            _root.Children.Add(_arrowsHost);
        }

        private void ArrowNub(double aDeg)
        {
            double a = aDeg * Math.PI / 180.0 - Math.PI / 2.0;
            double r = InnerClipRadius - 22.0;
            double bx = CenterX + r * Math.Cos(a);
            double by = CenterY + r * Math.Sin(a);
            double pa = a + Math.PI / 2.0;
            const double half = 14.0, depth = 18.0;

            var tip = new Point(CenterX + (r + depth) * Math.Cos(a), CenterY + (r + depth) * Math.Sin(a));
            var l = new Point(bx + half * Math.Cos(pa), by + half * Math.Sin(pa));
            var rr = new Point(bx - half * Math.Cos(pa), by - half * Math.Sin(pa));

            _arrowsHost.Children.Add(new Polygon
            {
                Points = new PointCollection { tip, l, rr },
                Fill = FreezeBrush(Color.FromArgb(0xD8, 0xCF, 0xD8, 0xF5))
            });
        }

        // ---- contrôle des animations --------------------------------------
        public void Start()
        {
            _isRunning = true;
            BeginLoop(_ringRot, RotateTransform.AngleProperty, 0, 360, RingSpeedSeconds);
            BeginBreathe();
            Dispatcher.BeginInvoke(new Action(StartMarquee), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        public void Stop()
        {
            _isRunning = false;
            _ringRot.BeginAnimation(RotateTransform.AngleProperty, null);
            _glowScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _glowScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            if (_glow != null)
                _glow.BeginAnimation(UIElement.OpacityProperty, null);
            _marqueeTr.BeginAnimation(TranslateTransform.XProperty, null);
        }

        private const int AmbientFps = 30;

        private static void BeginLoop(Animatable target, DependencyProperty prop,
                                      double from, double to, double seconds)
        {
            var a = new DoubleAnimation(from, to, new Duration(TimeSpan.FromSeconds(Math.Max(0.2, seconds))))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            Timeline.SetDesiredFrameRate(a, AmbientFps);
            target.BeginAnimation(prop, a);
        }

        private void BeginBreathe()
        {
            double halfPeriod = Math.Max(0.2, GlowPeriodSeconds / 2.0);
            var easing = new SineEase { EasingMode = EasingMode.EaseInOut };
            easing.Freeze();

            var sc = new DoubleAnimation(0.96, 1.12, new Duration(TimeSpan.FromSeconds(halfPeriod)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = easing
            };
            Timeline.SetDesiredFrameRate(sc, AmbientFps);
            _glowScale.BeginAnimation(ScaleTransform.ScaleXProperty, sc);
            _glowScale.BeginAnimation(ScaleTransform.ScaleYProperty, sc);

            var op = new DoubleAnimation(0.68, 1.0, new Duration(TimeSpan.FromSeconds(halfPeriod)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = easing
            };
            Timeline.SetDesiredFrameRate(op, AmbientFps);
            _glow.BeginAnimation(UIElement.OpacityProperty, op);
        }

        private void StartMarquee()
        {
            if (string.IsNullOrWhiteSpace(_marquee.Text))
            {
                _marqueeTr.BeginAnimation(TranslateTransform.XProperty, null);
                _marqueeTr.X = 0;
                return;
            }

            _marquee.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double w = _marquee.DesiredSize.Width;
            if (w < 1.0) return;

            double duration = Math.Max(4.5, (w + _marqueeClip.Width) / 95.0);
            var a = new DoubleAnimation(_marqueeClip.Width, -w, new Duration(TimeSpan.FromSeconds(duration)))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            Timeline.SetDesiredFrameRate(a, AmbientFps);
            _marqueeTr.BeginAnimation(TranslateTransform.XProperty, a);
        }


        // ---- API publique -------------------------------------------------
        public void SetMarquee(string text)
        {
            string clean = text ?? "";
            if (clean == _lastMarqueeText)
                return;

            _lastMarqueeText = clean;
            _marquee.Text = string.IsNullOrWhiteSpace(clean) ? "" : clean + "        ";
            StartMarquee();
        }

        /// <summary>Recolore le halo et les liserés des rails sans modifier le Z-order.</summary>
        public void SetAccent(Color accent)
        {
            _accent = accent;

            if (_glow != null)
            {
                var brush = new RadialGradientBrush
                {
                    GradientOrigin = new Point(0.5, 0.5),
                    Center = new Point(0.5, 0.5),
                    RadiusX = 0.5,
                    RadiusY = 0.5
                };
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, accent.R, accent.G, accent.B), 0.35));
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(0xC8, accent.R, accent.G, accent.B), 0.68));
                brush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, accent.R, accent.G, accent.B), 1.0));
                brush.Freeze();
                _glow.Fill = brush;
            }

            var railBrush = FreezeBrush(Color.FromArgb(0xB8, accent.R, accent.G, accent.B));
            if (_highwayGlowLineTop != null) _highwayGlowLineTop.Background = railBrush;
            if (_highwayGlowLineBottom != null) _highwayGlowLineBottom.Background = railBrush;
        }
        /// <summary>
        /// Applies separate colors per mode:
        /// - accent: base color for the arch, backdrop, header cap, highway band, and footer tint
        ///           (dark & bright shades are derived automatically via HSV scaling).
        /// - footer: replaces the left half of the yellow footer bar.
        /// - glow:   wheel glow & highway rail accent.
        /// </summary>
        public void SetThemeColors(Color accent, Color footer, Color glow)
        {
            _themeAccent = accent;
            _themeFooter = footer;

            // 1) Interior radial backdrop & decorative lines
            if (_bgStop0 != null) _bgStop0.Color = ScaleSv(accent, 0.72, 0.38);
            if (_bgStop1 != null) _bgStop1.Color = ScaleSv(accent, 0.78, 0.18);
            if (_bgStop2 != null) _bgStop2.Color = ScaleSv(accent, 0.80, 0.08);
            if (_stripeBrush != null) _stripeBrush.Color = WithAlpha(Lerp(accent, Colors.White, 0.45), 0x12);
            if (_techRingBrush != null) _techRingBrush.Color = WithAlpha(Lerp(accent, Colors.White, 0.50), 0x20);
            if (_divBrush != null) _divBrush.Color = WithAlpha(Lerp(accent, Colors.White, 0.58), 0x28);

            // 2) Top curved ribbon arch & "WaccaCircle" header cap
            Color archEdge = ScaleSv(accent, 1.0, 0.48);
            Color archMid = accent;
            Color archCenter = ScaleSv(accent, 1.0, 1.35, 0.18);

            if (_archStop0 != null) _archStop0.Color = WithAlpha(archEdge, 0xD8);
            if (_archStop1 != null) _archStop1.Color = WithAlpha(archMid, 0xEC);
            if (_archStop2 != null) _archStop2.Color = WithAlpha(archCenter, 0xF0);
            if (_archStop3 != null) _archStop3.Color = WithAlpha(archMid, 0xEC);
            if (_archStop4 != null) _archStop4.Color = WithAlpha(archEdge, 0xD8);

            if (_archStrokeBrush != null) _archStrokeBrush.Color = WithAlpha(ScaleSv(accent, 0.30, 1.60, 0.65), 0xC0);
            if (_archFacetBrush != null) _archFacetBrush.Color = WithAlpha(ScaleSv(accent, 0.90, 0.20), 0x38);
            if (_capStop0 != null) _capStop0.Color = WithAlpha(ScaleSv(accent, 0.74, 0.19), 0xE0);
            if (_capStop1 != null) _capStop1.Color = WithAlpha(ScaleSv(accent, 0.74, 0.36), 0xA0);
            if (_capBorderBrush != null) _capBorderBrush.Color = WithAlpha(ScaleSv(accent, 0.40, 1.50, 0.55), 0x70);

            // 3) Horizontal highway band
            if (_hwStop0 != null) _hwStop0.Color = WithAlpha(ScaleSv(accent, 0.72, 0.14), 0xD8);
            if (_hwStop1 != null) _hwStop1.Color = WithAlpha(ScaleSv(accent, 0.72, 0.28), 0xB8);
            if (_hwStop2 != null) _hwStop2.Color = WithAlpha(ScaleSv(accent, 0.74, 0.12), 0xDC);
            if (_hwGridBrush != null) _hwGridBrush.Color = WithAlpha(Lerp(accent, Colors.White, 0.52), 0x1E);

            // 4) Bottom footer bar (replaces yellow) & lower deck tint
            if (_deckStop0 != null) _deckStop0.Color = footer;
            if (_deckStop1 != null) _deckStop1.Color = Lerp(footer, Colors.Black, 0.12);
            if (_deckStop2 != null) _deckStop2.Color = ScaleSv(accent, 0.78, 0.40);
            if (_deckStop3 != null) _deckStop3.Color = ScaleSv(accent, 0.78, 0.20);
            if (_deckBottomLineBrush != null) _deckBottomLineBrush.Color = WithAlpha(ScaleSv(accent, 0.85, 1.35, 0.15), 0x90);

            if (_footStop0 != null) _footStop0.Color = WithAlpha(ScaleSv(accent, 0.82, 0.27), 0x6E);
            if (_footStop1 != null) _footStop1.Color = WithAlpha(ScaleSv(accent, 0.85, 0.14), 0x8A);

            // Force BitmapCache surfaces to re-rasterize with the updated colors
            RefreshCache(_bgHost);
            RefreshCache(_archHost);
            RefreshCache(_deckHost);

            // 5) Center halo + highway glow lines
            SetAccent(glow);
        }

        private static void RefreshCache(UIElement host)
        {
            if (host == null) return;
            host.CacheMode = null;
            host.CacheMode = new BitmapCache();
            host.InvalidateVisual();
        }

        private static Color WithAlpha(Color c, byte alpha)
        {
            return Color.FromArgb(alpha, c.R, c.G, c.B);
        }

        private static Color ScaleSv(Color c, double satMult, double valMult, double whiteMix = 0.0)
        {
            double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double d = max - min;

            double h = 0.0;
            if (d > 1e-6)
            {
                if (max == r) h = 60.0 * (((g - b) / d) % 6.0);
                else if (max == g) h = 60.0 * (((b - r) / d) + 2.0);
                else h = 60.0 * (((r - g) / d) + 4.0);
                if (h < 0.0) h += 360.0;
            }

            double s = (max <= 1e-6) ? 0.0 : (d / max);
            double v = max;

            s = Math.Max(0.0, Math.Min(1.0, s * satMult));
            v = Math.Max(0.0, Math.Min(1.0, v * valMult));

            Color outCol = HsvToColor(h, s, v);
            if (whiteMix > 0.0)
                outCol = Lerp(outCol, Colors.White, whiteMix);
            return outCol;
        }


        /// <summary>Recolore les branches du sunburst.</summary>
        public void SetStampColor(Color stampColor)
        {
            _stamp = stampColor;
            if (_stampBrush != null)
                _stampBrush.Color = stampColor;
        }

        /// <summary>0 = anneau bleu neutre, 1 = arc-en-ciel complet.</summary>
        public void SetRingTint(double tint01)
        {
            _ringTint = Math.Max(0.0, Math.Min(1.0, tint01));
            RebuildRingColors();
        }

        public void SetRingSpeed(double seconds)
        {
            RingSpeedSeconds = Math.Max(0.5, seconds);
            if (_isRunning)
                BeginLoop(_ringRot, RotateTransform.AngleProperty, 0, 360, RingSpeedSeconds);
        }

        public void SetArrowsVisible(bool visible)
        {
            _arrowsHost.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }

        // ---- utilitaires --------------------------------------------------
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

        private static Color HsvToColor(double hDeg, double s, double v)
        {
            double h = ((hDeg % 360.0) + 360.0) % 360.0 / 60.0;
            int i = (int)Math.Floor(h);
            double f = h - i;
            double p = v * (1.0 - s);
            double q = v * (1.0 - s * f);
            double t = v * (1.0 - s * (1.0 - f));
            double r, g, b;
            switch (i % 6)
            {
                case 0: r = v; g = t; b = p; break;
                case 1: r = q; g = v; b = p; break;
                case 2: r = p; g = v; b = t; break;
                case 3: r = p; g = q; b = v; break;
                case 4: r = t; g = p; b = v; break;
                default: r = v; g = p; b = q; break;
            }
            return Color.FromRgb(ClampByte(r * 255.0), ClampByte(g * 255.0), ClampByte(b * 255.0));
        }

        private static Color Lerp(Color a, Color b, double t)
        {
            return Color.FromRgb(
                ClampByte(a.R + (b.R - a.R) * t),
                ClampByte(a.G + (b.G - a.G) * t),
                ClampByte(a.B + (b.B - a.B) * t));
        }

        private static byte ClampByte(double v)
        {
            if (v <= 0.0) return 0;
            if (v >= 255.0) return 255;
            return (byte)Math.Round(v);
        }
    }
}
