using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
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

        private Color _accent = Color.FromRgb(0xB8, 0xFF, 0x26);   // jaune-vert sélection WACCA
        private Color _stamp = Color.FromRgb(0xFF, 0x2D, 0x8F);    // rose 決定
        private double _ringTint = 1.0;                            // 1 = arc-en-ciel complet
        private bool _isRunning = false;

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

            var bgBrush = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.5, 0.28),
                Center = new Point(0.5, 0.48),
                RadiusX = 0.65,
                RadiusY = 0.65
            };
            bgBrush.GradientStops.Add(new GradientStop(Color.FromRgb(0x1E, 0x16, 0x4E), 0.0));
            bgBrush.GradientStops.Add(new GradientStop(Color.FromRgb(0x0B, 0x08, 0x24), 0.55));
            bgBrush.GradientStops.Add(new GradientStop(Color.FromRgb(0x04, 0x03, 0x10), 1.0));
            bgBrush.Freeze();

            var baseDisc = new Ellipse
            {
                Width = InnerClipRadius * 2,
                Height = InnerClipRadius * 2,
                Fill = bgBrush
            };
            Place(baseDisc, CenterX - InnerClipRadius, CenterY - InnerClipRadius);
            bgHost.Children.Add(baseDisc);

            var stripeBrush = FreezeBrush(Color.FromArgb(0x12, 0x6E, 0xA8, 0xFF));
            for (int x = -300; x < 1200; x += 92)
            {
                var fig = new PathFigure { StartPoint = new Point(x, 0), IsClosed = true };
                fig.Segments.Add(new LineSegment(new Point(x + 34, 0), true));
                fig.Segments.Add(new LineSegment(new Point(x - 220, 1000), true));
                fig.Segments.Add(new LineSegment(new Point(x - 254, 1000), true));
                var geo = new PathGeometry();
                geo.Figures.Add(fig);
                geo.Freeze();
                bgHost.Children.Add(new Path { Data = geo, Fill = stripeBrush });
            }

            double[] techRadii = { 215, 295, 378 };
            var techBrush = FreezeBrush(Color.FromArgb(0x20, 0x7A, 0xB8, 0xFF));
            foreach (double r in techRadii)
            {
                var ring = new Ellipse
                {
                    Width = r * 2,
                    Height = r * 2,
                    Stroke = techBrush,
                    StrokeThickness = 1.0,
                    Fill = Brushes.Transparent
                };
                Place(ring, CenterX - r, CenterY - r);
                bgHost.Children.Add(ring);
            }

            // 12 séparateurs radiaux (alignés sur 12h, sens horaire)
            var divBrush = FreezeBrush(Color.FromArgb(0x28, 0x96, 0xAA, 0xE6));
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
                    Stroke = divBrush,
                    StrokeThickness = 1.0
                });
            }

            bgHost.CacheMode = new BitmapCache();
            _interior.Children.Add(bgHost);
        }

        private void BuildTopRibbonArch()
        {
            var archHost = new Canvas { Width = DesignW, Height = DesignH, IsHitTestVisible = false };

            var grad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            grad.GradientStops.Add(new GradientStop(Color.FromArgb(0xD8, 0x05, 0x26, 0x62), 0.0));
            grad.GradientStops.Add(new GradientStop(Color.FromArgb(0xEC, 0x00, 0x7A, 0xCC), 0.25));
            grad.GradientStops.Add(new GradientStop(Color.FromArgb(0xF0, 0x00, 0xB8, 0xF0), 0.50));
            grad.GradientStops.Add(new GradientStop(Color.FromArgb(0xEC, 0x00, 0x7A, 0xCC), 0.75));
            grad.GradientStops.Add(new GradientStop(Color.FromArgb(0xD8, 0x05, 0x26, 0x62), 1.0));
            grad.Freeze();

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
            archHost.Children.Add(new Path
            {
                Data = topLineGeo,
                Stroke = FreezeBrush(Color.FromArgb(0xC0, 0xCC, 0xF4, 0xFF)),
                StrokeThickness = 2.0
            });

            var facetBrush = FreezeBrush(Color.FromArgb(0x38, 0x03, 0x10, 0x30));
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
                archHost.Children.Add(new Path { Data = g, Fill = facetBrush });
            }

            var capGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            capGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0xE0, 0x0A, 0x0E, 0x26), 0.0));
            capGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0xA0, 0x14, 0x1E, 0x4A), 1.0));
            capGrad.Freeze();
            var cap = new Border
            {
                Width = 440,
                Height = 64,
                CornerRadius = new CornerRadius(14),
                Background = capGrad,
                BorderBrush = FreezeBrush(Color.FromArgb(0x70, 0xA0, 0xD4, 0xFF)),
                BorderThickness = new Thickness(1.5)
            };
            Place(cap, CenterX - 220, 132);
            archHost.Children.Add(cap);

            var badgeBar = new Border
            {
                Width = 10,
                Height = 38,
                CornerRadius = new CornerRadius(5),
                Background = FreezeBrush(Color.FromRgb(0x23, 0xC4, 0xE0))
            };
            Place(badgeBar, CenterX - 202, 145);
            archHost.Children.Add(badgeBar);

            var headerLabel = new TextBlock
            {
                Text = "WACCA LAUNCHER",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = FreezeBrush(Color.FromRgb(0xE8, 0xF2, 0xFF)),
                TextAlignment = TextAlignment.Center,
                Width = 360
            };
            Place(headerLabel, CenterX - 180, 150);
            archHost.Children.Add(headerLabel);

            archHost.CacheMode = new BitmapCache();
            _interior.Children.Add(archHost);
        }

        private void BuildHighwayBand()
        {
            var hwHost = new Canvas { Width = DesignW, Height = DesignH, IsHitTestVisible = false };

            var bandGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            bandGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0xD8, 0x05, 0x09, 0x1C), 0.0));
            bandGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0xB8, 0x10, 0x16, 0x38), 0.5));
            bandGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0xDC, 0x06, 0x08, 0x18), 1.0));
            bandGrad.Freeze();

            var band = new Rectangle { Width = DesignW, Height = 276, Fill = bandGrad };
            Place(band, 0, 358);
            hwHost.Children.Add(band);

            var gridLine = FreezeBrush(Color.FromArgb(0x1E, 0x8A, 0xB8, 0xFF));
            for (int y = 398; y <= 598; y += 50)
                hwHost.Children.Add(new Line { X1 = 0, Y1 = y, X2 = DesignW, Y2 = y, Stroke = gridLine, StrokeThickness = 1.0 });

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
            // Corrige le bug de pivot : une Ellipse dimensionnée (2*rg) centrée sur
            // (CenterX - rg, WheelCenterY - rg) garde son RenderTransformOrigin=(0.5,0.5)
            // exactement au centre lors du ScaleTransform.
            double rg = 196.0;
            _glowStopInner = new GradientStop(Color.FromArgb(0x00, _accent.R, _accent.G, _accent.B), 0.35);
            _glowStopMid = new GradientStop(Color.FromArgb(0xC8, _accent.R, _accent.G, _accent.B), 0.68);
            _glowStopOuter = new GradientStop(Color.FromArgb(0x00, _accent.R, _accent.G, _accent.B), 1.0);

            _glowBrush = new RadialGradientBrush
            {
                GradientOrigin = new Point(0.5, 0.5),
                Center = new Point(0.5, 0.5),
                RadiusX = 0.5,
                RadiusY = 0.5
            };
            _glowBrush.GradientStops.Add(_glowStopInner);
            _glowBrush.GradientStops.Add(_glowStopMid);
            _glowBrush.GradientStops.Add(_glowStopOuter);
            // NOTE: do NOT Freeze() - SetAccent() mutates the GradientStops above.

            _glow = new Ellipse
            {
                Width = rg * 2.0,
                Height = rg * 2.0,
                Fill = _glowBrush,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _glowScale,
                IsHitTestVisible = false
            };
            Place(_glow, CenterX - rg, WheelCenterY - rg);
            _interior.Children.Add(_glow);
        }

        private void BuildBottomDeck()
        {
            var deckHost = new Canvas { Width = DesignW, Height = DesignH, IsHitTestVisible = false };

            var barBg = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            barBg.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0xDF, 0x00), 0.0));
            barBg.GradientStops.Add(new GradientStop(Color.FromRgb(0xFF, 0xD2, 0x00), 0.44));
            barBg.GradientStops.Add(new GradientStop(Color.FromRgb(0x2B, 0x13, 0x52), 0.54));
            barBg.GradientStops.Add(new GradientStop(Color.FromRgb(0x11, 0x09, 0x28), 1.0));
            barBg.Freeze();

            var deckRect = new Rectangle { Width = DesignW, Height = 52, Fill = barBg };
            Place(deckRect, 0, 714);
            deckHost.Children.Add(deckRect);

            var yellowAccent = FreezeBrush(Color.FromArgb(0x28, 0xFF, 0xFF, 0xFF));
            for (int x = 80; x < 480; x += 48)
            {
                var f = new PathFigure { StartPoint = new Point(x, 714), IsClosed = true };
                f.Segments.Add(new LineSegment(new Point(x + 22, 714), true));
                f.Segments.Add(new LineSegment(new Point(x + 4, 766), true));
                f.Segments.Add(new LineSegment(new Point(x - 18, 766), true));
                var g = new PathGeometry();
                g.Figures.Add(f);
                g.Freeze();
                deckHost.Children.Add(new Path { Data = g, Fill = yellowAccent });
            }

            deckHost.Children.Add(new Line
            {
                X1 = 0, Y1 = 714, X2 = DesignW, Y2 = 714,
                Stroke = FreezeBrush(Color.FromArgb(0xB0, 0xFF, 0xFF, 0xFF)),
                StrokeThickness = 1.5
            });
            deckHost.Children.Add(new Line
            {
                X1 = 0, Y1 = 766, X2 = DesignW, Y2 = 766,
                Stroke = FreezeBrush(Color.FromArgb(0x90, 0x00, 0xD4, 0xFF)),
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

            // STEP 2 : le footer était quasi opaque (0xF0 / 0xFA) et masquait le décor.
            // On abaisse fortement l'alpha pour que la géométrie sous-jacente transparaisse.
            var footGrad = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            footGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0x6E, 0x16, 0x0A, 0x36), 0.0));
            footGrad.GradientStops.Add(new GradientStop(Color.FromArgb(0x8A, 0x0B, 0x04, 0x1C), 1.0));
            footGrad.Freeze();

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
                Width = 604,
                Height = 28,
                CornerRadius = new CornerRadius(14),
                Background = FreezeBrush(Color.FromArgb(0xB0, 0x08, 0x04, 0x18)),
                BorderBrush = FreezeBrush(Color.FromArgb(0x55, 0x9F, 0xB8, 0xFF)),
                BorderThickness = new Thickness(1.0)
            };
            Place(tickerBg, CenterX - 302, 774);
            _interior.Children.Add(tickerBg);

            _marqueeClip = new Canvas
            {
                Width = 580,
                Height = 28,
                ClipToBounds = true,
                IsHitTestVisible = false
            };
            Place(_marqueeClip, CenterX - 290, 774);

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
        // jaune centrale ne fait plus partie du décor vectoriel. Le pad « 決定 » est
        // désormais redessiné par le launcher (pad magenta translucide, STEP 4).
        private void BuildSunburst()
        {
            // no-op : conservé pour compatibilité d'appel.
        }

        private void BuildRing()
        {
            RebuildRingColors();
            _ringHost.RenderTransform = _ringRot;
            // NOTE: no BitmapCache here - _ringHost is rotated every frame by
            // _ringRot, so caching it would re-render the bitmap each tick.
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
            _ringHost.Children.Clear();
            double step = 360.0 / RingSegments;
            var neutral = Color.FromRgb(0x9F, 0xB0, 0xE8);

            for (int i = 0; i < RingSegments; i++)
            {
                double a0 = i * step;
                double a1 = a0 + step + 0.6;
                Color c = HsvToColor(a0, 0.88 * _ringTint, 1.0);
                if (_ringTint < 1.0)
                    c = Lerp(neutral, c, _ringTint);

                _ringHost.Children.Add(WedgePath(CenterX, CenterY, RingInnerRadius, RingOuterRadius, a0, a1, c));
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

        private static void BeginLoop(Animatable target, DependencyProperty prop,
                                      double from, double to, double seconds)
        {
            var a = new DoubleAnimation(from, to, new Duration(TimeSpan.FromSeconds(Math.Max(0.2, seconds))))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            target.BeginAnimation(prop, a);
        }

        private void BeginBreathe()
        {
            double halfPeriod = Math.Max(0.2, GlowPeriodSeconds / 2.0);
            var easing = new SineEase { EasingMode = EasingMode.EaseInOut };

            var sc = new DoubleAnimation(0.96, 1.12, new Duration(TimeSpan.FromSeconds(halfPeriod)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = easing
            };
            _glowScale.BeginAnimation(ScaleTransform.ScaleXProperty, sc);
            _glowScale.BeginAnimation(ScaleTransform.ScaleYProperty, sc);

            var op = new DoubleAnimation(0.68, 1.0, new Duration(TimeSpan.FromSeconds(halfPeriod)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = easing
            };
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
            _glowStopInner.Color = Color.FromArgb(0x00, accent.R, accent.G, accent.B);
            _glowStopMid.Color = Color.FromArgb(0xC8, accent.R, accent.G, accent.B);
            _glowStopOuter.Color = Color.FromArgb(0x00, accent.R, accent.G, accent.B);

            var railBrush = FreezeBrush(Color.FromArgb(0xB8, accent.R, accent.G, accent.B));
            if (_highwayGlowLineTop != null) _highwayGlowLineTop.Background = railBrush;
            if (_highwayGlowLineBottom != null) _highwayGlowLineBottom.Background = railBrush;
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
