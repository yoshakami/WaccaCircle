using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace SpinWheelApp
{
    /// <summary>
    /// Faithful vector recreation of the Wacca "réglage de la vitesse" wheel sub-menu
    /// (no mp4 assets). One reusable control; Configure() it per arrowMode (title,
    /// description, list of options, selected index, button labels) and Show() it.
    ///
    /// Layout (1000x1000 design space, Viewbox-scaled Uniform, same centre as
    /// WaccaBackground): navy backdrop disc masks the song wheel underneath; value
    /// "lanes" radiate around the ring; selected value snaps to the 9-o'clock SET
    /// slot as a yellow banner; pink animated core sits in the middle; title /
    /// description / top-right Wacca<->Other Games switch / Retour / défaut / OK +
    /// two arrows frame it.
    ///
    /// Events: Confirmed(index) on OK, Cancelled on Retour, DefaultRequested on défaut,
    /// SourceSwitchRequested(isWaccaMode) on top-right switch.
    /// </summary>
    public class WaccaWheelMenu : Viewbox
    {
        // ---- design space (mirror WaccaBackground so they overlay exactly) ----
        private const double DesignW = 1000, DesignH = 1000;
        private readonly double _cx = 500, _cy = 490;
        private const double BackdropR = 405;    // masks the song wheel beneath
        private const double CoreR = 155;        // magenta rim radius
        private const double LaneIn = 192;       // inner end of a lane
        private const double LaneOut = 394;      // outer end of a lane
        private const double LaneH = 27;         // lane thickness
        private const double LaneStep = 20;      // minimum degrees between lanes
        private const double MaxFanHalfDeg = 135.0; // prevents wrap over title/right buttons
        private const int LanesEachSide = 7;     // maximum lanes per side

        // ---- palette ----
        private static readonly Color Magenta   = Color.FromRgb(0xFF, 0x1E, 0x8C);
        private static readonly Color Cyan      = Color.FromRgb(0x16, 0xC0, 0xE8);
        private static readonly Color Blue      = Color.FromRgb(0x2B, 0x56, 0xE0);
        private static readonly Color White     = Colors.White;
        private static readonly Color Yellow    = Color.FromRgb(0xFF, 0xE0, 0x00);
        private static readonly Color TitlePink = Color.FromRgb(0xFF, 0x5A, 0xB0);
        private static readonly Color DescBlue  = Color.FromRgb(0xCF, 0xD6, 0xFF);
        private static readonly Color Ink       = Color.FromRgb(0x1A, 0x10, 0x30);

        // ---- frozen shared brushes ----
        private static readonly SolidColorBrush[] LaneBrushes =
        {
            FrozenBrush(White, 0.95), FrozenBrush(Cyan, 0.95), FrozenBrush(Blue, 0.95),
            FrozenBrush(White, 0.95), FrozenBrush(Cyan, 0.95), FrozenBrush(Magenta, 0.95)
        };
        private static readonly SolidColorBrush MagentaBrush   = FrozenBrush(Magenta);
        private static readonly SolidColorBrush CyanBrush      = FrozenBrush(Cyan);
        private static readonly SolidColorBrush WhiteBrush     = FrozenBrush(White);
        private static readonly SolidColorBrush YellowBrush    = FrozenBrush(Yellow);
        private static readonly SolidColorBrush TitlePinkBrush = FrozenBrush(TitlePink);
        private static readonly SolidColorBrush DescBlueBrush  = FrozenBrush(DescBlue);
        private static readonly SolidColorBrush InkBrush       = FrozenBrush(Ink);
        private static readonly SolidColorBrush PillTextBrush  = FrozenBrush(Color.FromRgb(0xF6, 0xC6, 0xE0));
        private static readonly SolidColorBrush PillBgBrush    = FrozenBrush(Color.FromArgb(0xC8, 0x2A, 0x12, 0x40));
        private static readonly SolidColorBrush HeaderBgBrush  = FrozenBrush(Color.FromArgb(0xC8, 0x0E, 0x0A, 0x26));
        private static readonly SolidColorBrush ArrowBgBrush   = FrozenBrush(Color.FromRgb(0x12, 0x10, 0x2E));
        private static readonly SolidColorBrush ArrowEdgeBrush = FrozenBrush(Color.FromArgb(0x80, 0x9A, 0x6A, 0xFF));

        // ---- config ----
        private string _title = "";
        private string _description = "";
        private List<string> _items = new List<string>();
        private int _selected = 0;
        private string _setLabel = "SET";
        private string _backLabel = "Retour";
        private string _defaultLabel = "défaut";
        private string _okLabel = "OK";
        private bool _isWaccaMode = false;
        private bool _isOpen = false;
        private bool _isAnimRunning = false;

        // ---- visual roots ----
        private readonly Canvas _root = new Canvas { Width = DesignW, Height = DesignH };
        private readonly Canvas _laneHost = new Canvas { Width = DesignW, Height = DesignH };
        private FrameworkElement _frameLayer;
        private TextBlock _titleTb, _descTb, _switchTb;
        private Border _switchBtn;

        private readonly RotateTransform _ring1 = new RotateTransform();
        private readonly RotateTransform _ring2 = new RotateTransform();
        private readonly RotateTransform _ring3 = new RotateTransform();
        private readonly RotateTransform _arc = new RotateTransform();
        private readonly ScaleTransform _haloScale = new ScaleTransform(1, 1);

        public event Action<int> Confirmed;
        public event Action Cancelled;
        public event Action DefaultRequested;
        /// <summary>Fired when clicking the top-right switch. true = load "Wacca", false = load "Games".</summary>
        public event Action<bool> SourceSwitchRequested;

        public WaccaWheelMenu()
        {
            Stretch = Stretch.Uniform;
            Child = _root;
            Opacity = 0;
            Visibility = Visibility.Collapsed;

            BuildBackdrop();
            _root.Children.Add(_laneHost);   // lanes sit between backdrop and core
            BuildCore();
            BuildFrame();
        }

        // =======================================================================
        //  public API
        // =======================================================================
        public void Configure(string title, string description, IEnumerable<string> items,
                              int selectedIndex)
        {
            _title = title ?? "";
            _description = description ?? "";
            _items = new List<string>(items ?? new string[0]);
            _selected = Clamp(selectedIndex, 0, Math.Max(0, _items.Count - 1));
            _titleTb.Text = _title;
            _descTb.Text = _description;
            _descTb.Visibility = string.IsNullOrEmpty(_description) ? Visibility.Collapsed : Visibility.Visible;
            RebuildLanes();
        }

        /// <summary>Set the button captions (defaults SET / Retour / défaut / OK).</summary>
        public void SetButtons(string set, string back, string deflt, string ok)
        {
            _setLabel = set ?? "SET";
            _backLabel = back ?? "Retour";
            _defaultLabel = deflt ?? "défaut";
            _okLabel = ok ?? "OK";
            BuildFrame();
            RebuildLanes();
        }

        public bool IsWaccaMode { get { return _isWaccaMode; } }

        /// <summary>Synchronise the top-right switch label without raising SourceSwitchRequested.</summary>
        public void SetWaccaMode(bool isWaccaMode)
        {
            _isWaccaMode = isWaccaMode;
            UpdateSwitchVisual();
        }

        public int SelectedIndex { get { return _selected; } }
        public string SelectedItem
        {
            get { return (_selected >= 0 && _selected < _items.Count) ? _items[_selected] : null; }
        }

        public void Step(int delta)
        {
            if (_items.Count == 0) return;
            int next = Clamp(_selected + delta, 0, _items.Count - 1);
            if (next == _selected) return;
            _selected = next;
            RebuildLanes();
        }

        /// <summary>Map a touch angle (deg, 0 = up, clockwise) to the lane under the
        /// finger and move the selection there. SET slot (9 o'clock) = no move.</summary>
        public int HitTestAngle(double deg)
        {
            if (_items.Count == 0) return _selected;
            double internalDeg = NormDeg(deg + 270.0);              // 0=up -> 0=right (180=9 o'clock)
            double delta = SignedDeltaDeg(180.0, internalDeg);      // positive = CCW (down) = +k
            if (Math.Abs(delta) > MaxFanHalfDeg + 10.0) return _selected;
            double effStep = GetEffectiveStep();
            Step((int)Math.Round(delta / effStep));
            return _selected;
        }

        public void RaiseConfirmed() { if (Confirmed != null) Confirmed(_selected); }
        public void FireCancel()     { if (Cancelled != null) Cancelled(); }
        public void FireDefault()    { if (DefaultRequested != null) DefaultRequested(); }

        public void Show()
        {
            _isOpen = true;
            Visibility = Visibility.Visible;
            StartCoreAnim();
            BeginAnimation(OpacityProperty, new DoubleAnimation(1, new Duration(TimeSpan.FromMilliseconds(160))));
        }

        public void Hide()
        {
            if (!_isOpen && Visibility == Visibility.Collapsed) return;
            _isOpen = false;
            var a = new DoubleAnimation(0, new Duration(TimeSpan.FromMilliseconds(160)));
            a.Completed += (s, e) =>
            {
                if (!_isOpen)
                {
                    Visibility = Visibility.Collapsed;
                    StopCoreAnim();
                }
            };
            BeginAnimation(OpacityProperty, a);
        }

        public bool IsOpen { get { return _isOpen; } }

        private double GetEffectiveStep()
        {
            if (_items.Count <= 1) return LaneStep;
            return Math.Max(LaneStep, Math.Min(40.0, 300.0 / (_items.Count - 1)));
        }

        private void ToggleSourceSwitch()
        {
            _isWaccaMode = !_isWaccaMode;
            UpdateSwitchVisual();
            if (SourceSwitchRequested != null) SourceSwitchRequested(_isWaccaMode);
        }

        private void UpdateSwitchVisual()
        {
            if (_switchTb != null)
                _switchTb.Text = _isWaccaMode ? "Other Games" : "Wacca";
            if (_switchBtn != null)
                _switchBtn.BorderBrush = _isWaccaMode ? MagentaBrush : CyanBrush;
        }

        // =======================================================================
        //  build: backdrop + core
        // =======================================================================
        private void BuildBackdrop()
        {
            var rg = new RadialGradientBrush { Center = new Point(0.5, 0.5), GradientOrigin = new Point(0.5, 0.45) };
            rg.GradientStops.Add(new GradientStop(Color.FromRgb(0x24, 0x1A, 0x52), 0));
            rg.GradientStops.Add(new GradientStop(Color.FromRgb(0x0E, 0x0A, 0x26), 1));
            rg.Freeze();
            var disc = new Ellipse { Width = BackdropR * 2, Height = BackdropR * 2, Fill = rg };
            Canvas.SetLeft(disc, _cx - BackdropR);
            Canvas.SetTop(disc, _cy - BackdropR);
            _root.Children.Add(disc);
        }

        private void BuildCore()
        {
            var core = new Canvas { Width = DesignW, Height = DesignH, IsHitTestVisible = false };

            // outer magenta halo (soft glow, pulses cleanly around its own centre)
            var halo = new RadialGradientBrush { Center = new Point(0.5, 0.5), GradientOrigin = new Point(0.5, 0.5) };
            halo.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, Magenta.R, Magenta.G, Magenta.B), 0.62));
            halo.GradientStops.Add(new GradientStop(Color.FromArgb(0x88, Magenta.R, Magenta.G, Magenta.B), 0.84));
            halo.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, Magenta.R, Magenta.G, Magenta.B), 1.0));
            halo.Freeze();
            double haloR = CoreR + 34;
            var haloEllipse = new Ellipse
            {
                Width = haloR * 2,
                Height = haloR * 2,
                Fill = halo,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _haloScale
            };
            Canvas.SetLeft(haloEllipse, _cx - haloR);
            Canvas.SetTop(haloEllipse, _cy - haloR);
            core.Children.Add(haloEllipse);

            double inner = CoreR - 12;

            // deep navy disc (slightly off-centre gradient = "looking down a well")
            var coreFill = new RadialGradientBrush { Center = new Point(0.5, 0.52), GradientOrigin = new Point(0.5, 0.52) };
            coreFill.GradientStops.Add(new GradientStop(Color.FromRgb(0x3A, 0x22, 0x70), 0));
            coreFill.GradientStops.Add(new GradientStop(Color.FromRgb(0x16, 0x10, 0x3A), 0.55));
            coreFill.GradientStops.Add(new GradientStop(Color.FromRgb(0x08, 0x06, 0x1C), 1));
            coreFill.Freeze();
            var disc = new Ellipse { Width = inner * 2, Height = inner * 2, Fill = coreFill };
            Canvas.SetLeft(disc, _cx - inner);
            Canvas.SetTop(disc, _cy - inner);
            core.Children.Add(disc);

            // radar tick marks
            var tickBrush = FrozenBrush(Color.FromArgb(0x40, 0x3A, 0x6A, 0x8A));
            for (int i = 0; i < 36; i++)
            {
                double a = i * (Math.PI / 18);
                double r0 = inner * 0.55, r1 = inner * 0.92;
                core.Children.Add(new Line
                {
                    X1 = _cx + r0 * Math.Cos(a), Y1 = _cy + r0 * Math.Sin(a),
                    X2 = _cx + r1 * Math.Cos(a), Y2 = _cy + r1 * Math.Sin(a),
                    Stroke = tickBrush, StrokeThickness = 1
                });
            }

            // three concentric dashed rings (local pivot (r, r) keeps them spinning in place)
            core.Children.Add(DashedRing(inner * 0.88, new double[] { 4, 7 }, 0.55, _ring1));
            core.Children.Add(DashedRing(inner * 0.66, new double[] { 3, 10 }, 0.40, _ring2));
            core.Children.Add(DashedRing(inner * 0.46, new double[] { 2, 8 }, 0.50, _ring3));

            // pink spiral arcs (rotate together on their own host)
            _arc.CenterX = _cx;
            _arc.CenterY = _cy;
            var arcHost = new Canvas { RenderTransform = _arc };
            arcHost.Children.Add(Arc(inner * 0.90, 180, 95));
            arcHost.Children.Add(Arc(inner * 0.72, 0, 90));
            core.Children.Add(arcHost);

            // bright violet centre point
            var cg = new RadialGradientBrush { Center = new Point(0.5, 0.5), GradientOrigin = new Point(0.5, 0.5) };
            cg.GradientStops.Add(new GradientStop(Color.FromRgb(0xCF, 0xE6, 0xFF), 0.0));
            cg.GradientStops.Add(new GradientStop(Color.FromArgb(0xB0, 0x7A, 0x4A, 0xD0), 0.55));
            cg.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, 0x2A, 0x15, 0x60), 1.0));
            cg.Freeze();
            double cr = inner * 0.34;
            var centre = new Ellipse { Width = cr * 2, Height = cr * 2, Fill = cg };
            Canvas.SetLeft(centre, _cx - cr);
            Canvas.SetTop(centre, _cy - cr);
            core.Children.Add(centre);

            // thin cyan inner edge
            var cyanEdge = new Ellipse
            {
                Width = inner * 2, Height = inner * 2,
                Stroke = FrozenBrush(Cyan, 0.7), StrokeThickness = 2,
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(cyanEdge, _cx - inner);
            Canvas.SetTop(cyanEdge, _cy - inner);
            core.Children.Add(cyanEdge);

            // soft magenta rim glow (RadialGradientBrush instead of costly BlurEffect)
            double rimGlowR = CoreR + 24;
            double midStop = CoreR / rimGlowR;
            var rimGlowBrush = new RadialGradientBrush { Center = new Point(0.5, 0.5), GradientOrigin = new Point(0.5, 0.5) };
            rimGlowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, Magenta.R, Magenta.G, Magenta.B), Math.Max(0, midStop - 0.14)));
            rimGlowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x66, Magenta.R, Magenta.G, Magenta.B), midStop));
            rimGlowBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x00, Magenta.R, Magenta.G, Magenta.B), 1.0));
            rimGlowBrush.Freeze();
            var rimGlow = new Ellipse { Width = rimGlowR * 2, Height = rimGlowR * 2, Fill = rimGlowBrush };
            Canvas.SetLeft(rimGlow, _cx - rimGlowR);
            Canvas.SetTop(rimGlow, _cy - rimGlowR);
            core.Children.Add(rimGlow);

            // thick bright magenta rim
            var rim = new Ellipse
            {
                Width = CoreR * 2, Height = CoreR * 2,
                Stroke = MagentaBrush, StrokeThickness = 13,
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(rim, _cx - CoreR);
            Canvas.SetTop(rim, _cy - CoreR);
            core.Children.Add(rim);

            _root.Children.Add(core);
        }

        private static Ellipse DashedRing(double r, double[] dash, double opacity, RotateTransform rot)
        {
            // Local centre of an Ellipse placed with Canvas.SetLeft/Top is (r, r)
            rot.CenterX = r;
            rot.CenterY = r;
            var dc = new DoubleCollection(dash);
            dc.Freeze();
            var e = new Ellipse
            {
                Width = r * 2,
                Height = r * 2,
                Stroke = FrozenBrush(Cyan, opacity),
                StrokeThickness = 1.5,
                Fill = Brushes.Transparent,
                StrokeDashArray = dc,
                RenderTransform = rot
            };
            return e;
        }

        private Ellipse DashedRing(double r, double[] dash, double opacity, RotateTransform rot, bool place)
        {
            var e = DashedRing(r, dash, opacity, rot);
            if (place)
            {
                Canvas.SetLeft(e, _cx - r);
                Canvas.SetTop(e, _cy - r);
            }
            return e;
        }

        private Path Arc(double r, double startDeg, double sweepDeg)
        {
            double a0 = startDeg * Math.PI / 180;
            double a1 = (startDeg + sweepDeg) * Math.PI / 180;
            var p0 = new Point(_cx + r * Math.Cos(a0), _cy + r * Math.Sin(a0));
            var p1 = new Point(_cx + r * Math.Cos(a1), _cy + r * Math.Sin(a1));
            var fig = new PathFigure { StartPoint = p0, IsClosed = false };
            fig.Segments.Add(new ArcSegment(
                p1, new Size(r, r), 0, Math.Abs(sweepDeg) > 180.0,
                sweepDeg >= 0 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();
            return new Path
            {
                Data = geo,
                Stroke = FrozenBrush(Color.FromRgb(0xFF, 0x3D, 0xA0)),
                StrokeThickness = 4,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
        }

        // =======================================================================
        //  build: the value lanes + selected banner + SET (rebuilt on Step)
        // =======================================================================
        private void RebuildLanes()
        {
            _laneHost.Children.Clear();
            if (_items.Count == 0) return;

            double effStep = GetEffectiveStep();
            int maxK = Math.Min(LanesEachSide, Math.Max(1, (int)Math.Floor(MaxFanHalfDeg / effStep)));

            for (int k = -maxK; k <= maxK; k++)
            {
                int idx = _selected + k;
                if (idx < 0 || idx >= _items.Count || k == 0) continue;
                // 180 = 9 o'clock; subtracting moves counter-clockwise (downward toward 6 o'clock)
                double deg = 180 - k * effStep;
                var brush = LaneBrushes[((idx % LaneBrushes.Length) + LaneBrushes.Length) % LaneBrushes.Length];
                AddLane(deg, _items[idx] ?? "", brush, k);
            }

            AddBanner(_items[_selected] ?? "");
        }

        private void AddLane(double deg, string label, Brush fillBrush, int delta)
        {
            var g = new Canvas
            {
                RenderTransform = new RotateTransform(deg, _cx, _cy),
                Cursor = Cursors.Hand
            };
            var lane = new Rectangle
            {
                Width = LaneOut - LaneIn,
                Height = LaneH,
                RadiusX = LaneH / 2,
                RadiusY = LaneH / 2,
                Fill = fillBrush
            };
            Canvas.SetLeft(lane, _cx + LaneIn);
            Canvas.SetTop(lane, _cy - LaneH / 2);
            g.Children.Add(lane);

            double textW = LaneOut - LaneIn - 24;
            double mid = _cx + (LaneIn + LaneOut) / 2;
            var t = new TextBlock
            {
                Text = label,
                FontSize = 20,
                FontWeight = FontWeights.Medium,
                Foreground = InkBrush,
                Width = textW,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            t.Measure(Inf);
            double th = t.DesiredSize.Height;
            Canvas.SetLeft(t, mid - textW / 2);
            Canvas.SetTop(t, _cy - th / 2);

            double nd = NormDeg(deg);
            if (nd > 90 && nd < 270)
                t.RenderTransform = new RotateTransform(180, textW / 2, th / 2);

            g.Children.Add(t);
            int capturedDelta = delta;
            g.MouseLeftButtonUp += (s, e) => { Step(capturedDelta); e.Handled = true; };
            _laneHost.Children.Add(g);
        }

        private void AddBanner(string label)
        {
            double bx = 20, bw = _cx - LaneIn - 6, bh = 64;
            var banner = new Rectangle
            {
                Width = bw,
                Height = bh,
                RadiusX = 6,
                RadiusY = 6,
                Fill = YellowBrush,
                Cursor = Cursors.Hand
            };
            banner.MouseLeftButtonUp += (s, e) => { RaiseConfirmed(); e.Handled = true; };
            Canvas.SetLeft(banner, bx);
            Canvas.SetTop(banner, _cy - bh / 2);
            _laneHost.Children.Add(banner);

            double sx = _cx - LaneIn - 4, sy = _cy;
            double maxTextW = Math.Max(40, (sx - 86) - (bx + 12));

            var big = new TextBlock
            {
                Text = label,
                FontSize = 46,
                FontWeight = FontWeights.Bold,
                Foreground = InkBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var vb = new Viewbox
            {
                Child = big,
                Stretch = Stretch.Uniform,
                StretchDirection = StretchDirection.DownOnly,
                Width = maxTextW,
                Height = bh - 10,
                IsHitTestVisible = false
            };
            Canvas.SetLeft(vb, bx + 12);
            Canvas.SetTop(vb, _cy - (bh - 10) / 2);
            _laneHost.Children.Add(vb);

            // SET wedge pointing left
            var wedgePts = new PointCollection
            {
                new Point(sx - 66, sy - 28), new Point(sx, sy - 28),
                new Point(sx, sy + 28), new Point(sx - 66, sy + 28),
                new Point(sx - 82, sy)
            };
            wedgePts.Freeze();
            _laneHost.Children.Add(new Polygon
            {
                Points = wedgePts,
                Fill = MagentaBrush,
                IsHitTestVisible = false
            });

            var st = new TextBlock
            {
                Text = _setLabel,
                FontSize = 22,
                FontWeight = FontWeights.Medium,
                Foreground = WhiteBrush,
                IsHitTestVisible = false
            };
            st.Measure(Inf);
            Canvas.SetLeft(st, sx - 33 - st.DesiredSize.Width / 2);
            Canvas.SetTop(st, sy - st.DesiredSize.Height / 2);
            _laneHost.Children.Add(st);
        }

        // =======================================================================
        //  build: title / description / switch / Retour / défaut / OK / arrows
        // =======================================================================
        private void BuildFrame()
        {
            if (_frameLayer != null) _root.Children.Remove(_frameLayer);
            var layer = new Canvas { Width = DesignW, Height = DesignH };
            _frameLayer = layer;

            var headerPanel = new StackPanel
            {
                Width = 520,
                IsHitTestVisible = false
            };
            _titleTb = Label(_title, TitlePinkBrush, 30, FontWeights.Medium);
            _titleTb.TextAlignment = TextAlignment.Center;
            _titleTb.TextTrimming = TextTrimming.CharacterEllipsis;

            _descTb = Label(_description, DescBlueBrush, 15, FontWeights.Normal);
            _descTb.TextWrapping = TextWrapping.Wrap;
            _descTb.TextAlignment = TextAlignment.Center;
            _descTb.Margin = new Thickness(0, 6, 0, 0);
            _descTb.Visibility = string.IsNullOrEmpty(_description) ? Visibility.Collapsed : Visibility.Visible;

            headerPanel.Children.Add(_titleTb);
            headerPanel.Children.Add(_descTb);

            var headerBg = new Border
            {
                Child = headerPanel,
                Background = HeaderBgBrush,
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(20, 10, 20, 12),
                IsHitTestVisible = false
            };
            Canvas.SetLeft(headerBg, _cx - 280);
            Canvas.SetTop(headerBg, 118);
            layer.Children.Add(headerBg);

            // top-right switch: "Wacca" (when browsing Games) <-> "Other Games" (when browsing Wacca)
            _switchTb = new TextBlock
            {
                Text = _isWaccaMode ? "Other Games" : "Wacca",
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                Foreground = WhiteBrush,
                TextAlignment = TextAlignment.Center
            };
            _switchBtn = new Border
            {
                Child = _switchTb,
                MinWidth = 132,
                Padding = new Thickness(18, 9, 18, 9),
                CornerRadius = new CornerRadius(999),
                Background = PillBgBrush,
                BorderThickness = new Thickness(2.5),
                BorderBrush = _isWaccaMode ? MagentaBrush : CyanBrush,
                Cursor = Cursors.Hand
            };
            _switchBtn.MouseLeftButtonUp += (s, e) => { ToggleSourceSwitch(); e.Handled = true; };
            Canvas.SetRight(_switchBtn, 24);
            Canvas.SetTop(_switchBtn, 24);
            layer.Children.Add(_switchBtn);

            AddButton(layer, _backLabel, TitlePinkBrush, _cx - 320, _cy + 300, FireCancel);
            AddButton(layer, _defaultLabel, DescBlueBrush, _cx + 300, _cy + 8, FireDefault);

            // OK + sunburst in one unified clickable container
            var okBtn = new Canvas
            {
                Width = 148,
                Height = 56,
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            okBtn.Children.Add(Sunburst(30, 28, 22, MagentaBrush));
            var ok = Label(_okLabel, TitlePinkBrush, 24, FontWeights.Medium);
            ok.Measure(Inf);
            Canvas.SetLeft(ok, 62);
            Canvas.SetTop(ok, 28 - ok.DesiredSize.Height / 2);
            okBtn.Children.Add(ok);
            okBtn.MouseLeftButtonUp += (s, e) => { RaiseConfirmed(); e.Handled = true; };
            Canvas.SetLeft(okBtn, _cx - 38);
            Canvas.SetTop(okBtn, _cy + 376);
            layer.Children.Add(okBtn);

            ArrowButton(layer, _cx - 165, _cy + 404, false, () => Step(-1));
            ArrowButton(layer, _cx + 165, _cy + 404, true, () => Step(1));

            _root.Children.Add(_frameLayer);
        }

        private static void AddButton(Canvas layer, string text, Brush border, double x, double y, Action onClick)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 18,
                FontWeight = FontWeights.Medium,
                Foreground = PillTextBrush
            };
            var b = new Border
            {
                Child = tb,
                Padding = new Thickness(16, 7, 16, 7),
                CornerRadius = new CornerRadius(999),
                Background = PillBgBrush,
                BorderThickness = new Thickness(2),
                BorderBrush = border,
                Cursor = Cursors.Hand
            };
            b.MouseLeftButtonUp += (s, e) => { if (onClick != null) onClick(); e.Handled = true; };
            Canvas.SetLeft(b, x);
            Canvas.SetTop(b, y);
            layer.Children.Add(b);
        }

        private static void ArrowButton(Canvas layer, double cx, double cy, bool right, Action onClick)
        {
            const double size = 56;
            var host = new Canvas
            {
                Width = size,
                Height = size,
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            host.Children.Add(new Ellipse
            {
                Width = size, Height = size,
                Fill = ArrowBgBrush,
                Stroke = ArrowEdgeBrush,
                StrokeThickness = 2
            });

            double dir = right ? 1 : -1;
            double mid = size / 2;
            var pts = new PointCollection
            {
                new Point(mid + dir * 10, mid),
                new Point(mid - dir * 8, mid - 11),
                new Point(mid - dir * 8, mid + 11)
            };
            pts.Freeze();
            host.Children.Add(new Polygon { Points = pts, Fill = WhiteBrush });
            host.MouseLeftButtonUp += (s, e) => { if (onClick != null) onClick(); e.Handled = true; };
            Canvas.SetLeft(host, cx - mid);
            Canvas.SetTop(host, cy - mid);
            layer.Children.Add(host);
        }

        private static Canvas Sunburst(double x, double y, double r, Brush col)
        {
            var c = new Canvas { IsHitTestVisible = false };
            const int spikes = 12;
            for (int i = 0; i < spikes; i++)
            {
                double a = i * (360.0 / spikes) * Math.PI / 180;
                double dx = Math.Cos(a), dy = Math.Sin(a), px = -dy, py = dx, w = 3.5;
                var pts = new PointCollection
                {
                    new Point(x + r * 0.45 * dx + px * w, y + r * 0.45 * dy + py * w),
                    new Point(x + r * dx, y + r * dy),
                    new Point(x + r * 0.45 * dx - px * w, y + r * 0.45 * dy - py * w)
                };
                pts.Freeze();
                c.Children.Add(new Polygon { Points = pts, Fill = col });
            }
            var dot = new Ellipse { Width = r, Height = r, Fill = YellowBrush };
            Canvas.SetLeft(dot, x - r / 2);
            Canvas.SetTop(dot, y - r / 2);
            c.Children.Add(dot);
            return c;
        }

        private static TextBlock Label(string text, Brush color, double size, FontWeight weight)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = size,
                FontWeight = weight,
                Foreground = color
            };
        }

        // =======================================================================
        //  core animation
        // =======================================================================
        private void StartCoreAnim()
        {
            if (_isAnimRunning) return;
            _isAnimRunning = true;

            Loop(_ring1, RotateTransform.AngleProperty, 0, 360, 14);
            Loop(_ring2, RotateTransform.AngleProperty, 360, 0, 9);
            Loop(_ring3, RotateTransform.AngleProperty, 0, 360, 6);
            Loop(_arc, RotateTransform.AngleProperty, 0, 360, 5);
            var pulse = new DoubleAnimation(1.0, 1.10, new Duration(TimeSpan.FromSeconds(0.95)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            pulse.Freeze();
            _haloScale.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
            _haloScale.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
        }

        private void StopCoreAnim()
        {
            _isAnimRunning = false;

            _ring1.BeginAnimation(RotateTransform.AngleProperty, null);
            _ring2.BeginAnimation(RotateTransform.AngleProperty, null);
            _ring3.BeginAnimation(RotateTransform.AngleProperty, null);
            _arc.BeginAnimation(RotateTransform.AngleProperty, null);
            _haloScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _haloScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        }

        private static void Loop(Animatable t, DependencyProperty p, double from, double to, double secs)
        {
            var a = new DoubleAnimation(from, to, new Duration(TimeSpan.FromSeconds(secs)))
            {
                RepeatBehavior = RepeatBehavior.Forever
            };
            a.Freeze();
            t.BeginAnimation(p, a);
        }

        private static SolidColorBrush FrozenBrush(Color c, double opacity = 1.0)
        {
            var b = new SolidColorBrush(c) { Opacity = opacity };
            b.Freeze();
            return b;
        }

        private static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
        private static double NormDeg(double d) { return ((d % 360.0) + 360.0) % 360.0; }
        private static double SignedDeltaDeg(double a, double b) { return NormDeg(a - b + 180.0) - 180.0; }
        private static readonly Size Inf = new Size(double.PositiveInfinity, double.PositiveInfinity);
    }
}
