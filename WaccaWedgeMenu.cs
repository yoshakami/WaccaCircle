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
    /// WaccaWedgeMenu — fullscreen circular sub-menu (100% vector, zero mp4).
    ///
    /// Features:
    ///   * SOLID BLACK full-screen backdrop covering the whole window (even ultrawide);
    ///   * options drawn as "cake slices" (wedges) with animated rose<->blue sweeping
    ///     gradients (started only while visible);
    ///   * selected wedge is the solid yellow SET slot at 9 o'clock with a pink SET tab;
    ///   * animated pink/cyan tunnel core on top;
    ///   * top-right switch: "Wacca" (when browsing "Games") <-> "Other Games" (when
    ///     browsing "Wacca"), raising SourceSwitchRequested(isWaccaMode).
    ///
    /// Same public API as WaccaSpeedWheel / WaccaWheelMenu (Configure / ConfigureFromSpec /
    /// Step / HitTestAngle / Show / Hide / RaiseConfirmed / FireCancel / FireDefault /
    /// SetWaccaMode + Confirmed / Cancelled / DefaultRequested / SourceSwitchRequested).
    /// </summary>
    public class WaccaWedgeMenu : Viewbox
    {
        private const double D = 560;
        private readonly double _cx = 280, _cy = 280;

        private const double RIn = 150, ROut = 250;     // wedge band
        private const double CoreR = 120, Inner = CoreR - 9;
        private const int WindowSize = 11;              // visible wedges (odd; centre = selected)
        private const double Span = 200.0;              // total fan degrees

        // palette
        private static readonly Color Magenta   = Hex(0xFF1E8C);
        private static readonly Color MagentaHi = Hex(0xFF3DA0);
        private static readonly Color Cyan      = Hex(0x23C4E0);
        private static readonly Color Yellow    = Hex(0xFFEE00);
        private static readonly Color SetPink   = Hex(0xF63AF0);
        private static readonly Color TitlePink = Hex(0xFF5AB0);
        private static readonly Color DescBlue  = Hex(0xCFD6FF);
        private static readonly Color Ink       = Hex(0x1A1030);
        private static readonly Color White     = Hex(0xFFFEF8);
        private static readonly Color Rose      = Hex(0xFF2D8F);
        private static readonly Color Blue      = Hex(0x2B56E0);
        private static readonly Color Sky       = Hex(0x00A8E9);

        // frozen shared brushes
        private static readonly SolidColorBrush MagentaBrush   = FrozenBrush(Magenta);
        private static readonly SolidColorBrush CyanBrush      = FrozenBrush(Cyan);
        private static readonly SolidColorBrush YellowBrush    = FrozenBrush(Yellow);
        private static readonly SolidColorBrush SetPinkBrush   = FrozenBrush(SetPink);
        private static readonly SolidColorBrush TitlePinkBrush = FrozenBrush(TitlePink);
        private static readonly SolidColorBrush DescBlueBrush  = FrozenBrush(DescBlue);
        private static readonly SolidColorBrush InkBrush       = FrozenBrush(Ink);
        private static readonly SolidColorBrush WhiteBrush     = FrozenBrush(White);
        private static readonly SolidColorBrush PillTextBrush  = FrozenBrush(Hex(0xF6C6E0));
        private static readonly SolidColorBrush PillBgBrush    = FrozenBrush(Color.FromArgb(0xC8, 0x2A, 0x12, 0x40));
        private static readonly SolidColorBrush HeaderBgBrush  = FrozenBrush(Color.FromArgb(0xC8, 0x08, 0x05, 0x18));
        private static readonly SolidColorBrush ArrowBgBrush   = FrozenBrush(Hex(0x12102E));
        private static readonly SolidColorBrush ArrowEdgeBrush = FrozenBrush(Color.FromArgb(0x80, 0x9A, 0x6A, 0xFF));

        private string _title = "", _description = "";
        private List<string> _items = new List<string>();
        private int _selected = 0;
        private bool _isWaccaMode = false;
        private bool _isOpen = false;
        private bool _isAnimRunning = false;

        private readonly Canvas _root   = new Canvas { Width = D, Height = D };
        private readonly Canvas _wedges = new Canvas { Width = D, Height = D };
        private readonly Canvas _frame  = new Canvas { Width = D, Height = D };
        private TextBlock _titleTb, _descTb, _switchTb;
        private Border _switchBtn;

        // animated gradient brushes shared by non-selected wedges (animations driven in StartAnim/StopAnim)
        private LinearGradientBrush _gradA, _gradB;
        private PointAnimationUsingKeyFrames _gradAStartAnim, _gradAEndAnim;
        private PointAnimationUsingKeyFrames _gradBStartAnim, _gradBEndAnim;

        private readonly List<RingAnim> _spinners = new List<RingAnim>();
        private readonly ScaleTransform _centreScale = new ScaleTransform(1, 1);
        private UIElement _centre;

        public event Action<int> Confirmed;
        public event Action Cancelled;
        public event Action DefaultRequested;
        /// <summary>Fired when clicking the top-right switch. true = load "Wacca", false = load "Games".</summary>
        public event Action<bool> SourceSwitchRequested;

        private struct RingAnim
        {
            public readonly RotateTransform T;
            public readonly double Secs;
            public readonly bool Rev;
            public RingAnim(RotateTransform t, double s, bool r) { T = t; Secs = s; Rev = r; }
        }

        public WaccaWedgeMenu()
        {
            Stretch = Stretch.Uniform;
            Child = _root;
            Opacity = 0;
            Visibility = Visibility.Collapsed;

            BuildBlackBackdrop();
            BuildGradients();
            _root.Children.Add(_wedges);
            BuildCore();
            _root.Children.Add(_frame);
            BuildFrame();
        }

        // ================= public API =================
        public void Configure(string title, string description, IEnumerable<string> items, int selectedIndex)
        {
            _title = title ?? "";
            _description = description ?? "";
            _items = new List<string>(items ?? new string[0]);
            _selected = Clamp(selectedIndex, 0, Math.Max(0, _items.Count - 1));
            _titleTb.Text = _title;
            _descTb.Text = _description;
            _descTb.Visibility = string.IsNullOrEmpty(_description) ? Visibility.Collapsed : Visibility.Visible;
            RebuildWedges();
        }

        /// <summary>Convenience: configure straight from a WaccaMenuData.Spec.</summary>
        public void ConfigureFromSpec(WaccaMenuData.Spec spec)
        {
            Configure(spec.Title, spec.Description, spec.Items, spec.SelectedIndex);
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
            RebuildWedges();
        }

        public int HitTestAngle(double deg)
        {
            if (_items.Count == 0) return _selected;
            double internalDeg = Norm(deg + 270.0);              // 0=up -> 0=right (180=9 o'clock)
            double delta = SignedDeltaDeg(internalDeg, 180.0);
            if (Math.Abs(delta) > (Span / 2.0) + 20.0) return _selected; // ignore dead zone at 3 o'clock
            double step = Span / Math.Max(1, WindowSize - 1);
            Step((int)Math.Round(delta / step));
            return _selected;
        }

        public void RaiseConfirmed() { if (Confirmed != null) Confirmed(_selected); }
        public void FireCancel()     { if (Cancelled != null) Cancelled(); }
        public void FireDefault()    { if (DefaultRequested != null) DefaultRequested(); }

        public void Show()
        {
            _isOpen = true;
            Visibility = Visibility.Visible;
            StartAnim();
            BeginAnimation(OpacityProperty, new DoubleAnimation(1, Dur(180)));
        }

        public void Hide()
        {
            if (!_isOpen && Visibility == Visibility.Collapsed) return;
            _isOpen = false;
            var a = new DoubleAnimation(0, Dur(180));
            a.Completed += (s, e) =>
            {
                if (!_isOpen)
                {
                    Visibility = Visibility.Collapsed;
                    StopAnim();
                }
            };
            BeginAnimation(OpacityProperty, a);
        }

        public bool IsOpen { get { return _isOpen; } }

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

        // ================= backdrop (fullscreen dark) =================
        private void BuildBlackBackdrop()
        {
            // ÉTAPE 2 : fond opaque #050312 à ~0.97 alpha couvrant TOUT le viewport pour
            // qu'AUCUN bouton/vignette de l'écran principal ne transparaisse derrière le
            // sous-menu. Rectangle surdimensionné pour masquer aussi les fenêtres 21:9.
            var bg = new SolidColorBrush(Color.FromArgb(0xF7, 0x05, 0x03, 0x12));
            bg.Freeze();
            var black = new Rectangle { Width = D * 5, Height = D * 5, Fill = bg };
            Canvas.SetLeft(black, -D * 2);
            Canvas.SetTop(black, -D * 2);
            _root.Children.Add(black);
        }

        // ================= animated rose/blue gradients =================
        private void BuildGradients()
        {
            _gradA = CreateSweepBrush(Rose, Blue);
            _gradB = CreateSweepBrush(Sky, Rose);

            _gradAStartAnim = CreatePointSweep(new Point(0, 0), new Point(1, 0), 3.0);
            _gradAEndAnim   = CreatePointSweep(new Point(1, 1), new Point(0, 1), 3.0);
            _gradBStartAnim = CreatePointSweep(new Point(0, 0.2), new Point(1, 0.2), 4.0);
            _gradBEndAnim   = CreatePointSweep(new Point(1, 0.8), new Point(0, 0.8), 4.0);
        }

        private static LinearGradientBrush CreateSweepBrush(Color c0, Color c1)
        {
            var b = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                MappingMode = BrushMappingMode.RelativeToBoundingBox
            };
            b.GradientStops.Add(new GradientStop(c0, 0));
            b.GradientStops.Add(new GradientStop(c1, 1));
            return b;
        }

        private static PointAnimationUsingKeyFrames CreatePointSweep(Point p0, Point p1, double secs)
        {
            var anim = new PointAnimationUsingKeyFrames
            {
                RepeatBehavior = RepeatBehavior.Forever,
                Duration = Dur(secs * 1000)
            };
            anim.KeyFrames.Add(new LinearPointKeyFrame(p0, KeyTime.FromPercent(0)));
            anim.KeyFrames.Add(new LinearPointKeyFrame(p1, KeyTime.FromPercent(0.5)));
            anim.KeyFrames.Add(new LinearPointKeyFrame(p0, KeyTime.FromPercent(1)));
            anim.Freeze();
            return anim;
        }

        // ================= wedges (rebuilt on Step) =================
        private void RebuildWedges()
        {
            _wedges.Children.Clear();
            if (_items.Count == 0) return;

            int half = (WindowSize - 1) / 2;
            double step = Span / Math.Max(1, WindowSize - 1);
            for (int k = -half; k <= half; k++)
            {
                int idx = _selected + k;
                if (idx < 0 || idx >= _items.Count) continue;
                AddWedge(180 + k * step, step, _items[idx] ?? "", k == 0, k, Math.Abs(k), half, idx);
            }
        }

        private void AddWedge(double midDeg, double step, string label, bool selected,
                              int delta, int dist, int half, int idx)
        {
            double a0 = (midDeg - step * 0.46) * Math.PI / 180;
            double a1 = (midDeg + step * 0.46) * Math.PI / 180;
            Point p0 = Pol(RIn, a0), p1 = Pol(ROut, a0), p2 = Pol(ROut, a1), p3 = Pol(RIn, a1);

            var fig = new PathFigure { StartPoint = p0, IsClosed = true };
            fig.Segments.Add(new LineSegment(p1, true));
            fig.Segments.Add(new ArcSegment(p2, new Size(ROut, ROut), 0, false, SweepDirection.Clockwise, true));
            fig.Segments.Add(new LineSegment(p3, true));
            fig.Segments.Add(new ArcSegment(p0, new Size(RIn, RIn), 0, false, SweepDirection.Counterclockwise, true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();

            Brush fill = selected ? (Brush)YellowBrush : (idx % 2 == 0 ? _gradA : _gradB);
            double normDist = half > 0 ? dist / (double)half : 0;
            var wedge = new Path
            {
                Data = geo,
                Fill = fill,
                Opacity = selected ? 1.0 : (0.35 + 0.5 * (1.0 - normDist)),
                Stroke = Brushes.Black,
                StrokeThickness = 2.5,
                Cursor = Cursors.Hand
            };
            int capturedDelta = delta;
            bool capturedSelected = selected;
            wedge.MouseLeftButtonUp += (s, e) =>
            {
                if (capturedSelected) RaiseConfirmed();
                else Step(capturedDelta);
                e.Handled = true;
            };
            _wedges.Children.Add(wedge);

            // label between the two arcs (radial, kept upright, clipped cleanly inside wedge)
            double rmid = (RIn + ROut) / 2;
            double am = midDeg * Math.PI / 180;
            Point lp = Pol(rmid, am);
            double rot = midDeg;
            double nd = Norm(midDeg);
            if (nd > 90 && nd < 270) rot += 180;

            // ÉTAPE 2 : la bande ROut-RIn=100 ne laissait que 84 px -> « WaccaCircl… ».
            // On autorise un texte plus large (déborde légèrement au-delà des arcs, le wedge
            // étant lui-même centré) et on réduit la police pour que les noms longs
            // (WaccaCircleLauncher / WaccaCircleTaiko) tiennent sans troncature.
            double maxTextW = (ROut - RIn) + 44;
            var t = new TextBlock
            {
                Text = label,
                FontSize = selected ? 11.5 : 9.5,
                FontWeight = selected ? FontWeights.Bold : FontWeights.Medium,
                Foreground = selected ? InkBrush : WhiteBrush,
                Width = maxTextW,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.None,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform(rot),
                IsHitTestVisible = false
            };
            t.Measure(Inf);
            Canvas.SetLeft(t, lp.X - maxTextW / 2);
            Canvas.SetTop(t, lp.Y - t.DesiredSize.Height / 2);
            _wedges.Children.Add(t);

            // compact magenta "SET" badge on the inner edge of the selected yellow wedge
            if (selected)
            {
                var setBadge = new Border
                {
                    Width = 32,
                    Height = 16,
                    CornerRadius = new CornerRadius(4),
                    Background = SetPinkBrush,
                    Child = new TextBlock
                    {
                        Text = "SET",
                        FontSize = 9,
                        FontWeight = FontWeights.Bold,
                        Foreground = WhiteBrush,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    },
                    IsHitTestVisible = false
                };
                Place(setBadge, _cx - RIn - 6, _cy - 8);
                _wedges.Children.Add(setBadge);
            }
        }

        // ================= pink tunnel core =================
        private void BuildCore()
        {
            var core = new Canvas { Width = D, Height = D, IsHitTestVisible = false };

            var well = Radial(new[]
            {
                Stop(Hex(0x8A6CFF), 0.0),
                Stop(Hex(0x4A2F9A), 0.30),
                Stop(Hex(0x221751), 0.62),
                Stop(Hex(0x070416), 1.0)
            }, 0.48, 0.46);
            var disc = new Ellipse { Width = Inner * 2, Height = Inner * 2, Fill = well };
            Place(disc, _cx - Inner, _cy - Inner);
            core.Children.Add(disc);

            var tick = FrozenBrush(Hex(0x5A7DA0), 0.22);
            for (int i = 0; i < 48; i++)
            {
                double a = (i / 48.0) * 2 * Math.PI, r0 = Inner * 0.5, r1 = Inner * 0.9;
                core.Children.Add(new Line
                {
                    X1 = _cx + r0 * Math.Cos(a), Y1 = _cy + r0 * Math.Sin(a),
                    X2 = _cx + r1 * Math.Cos(a), Y2 = _cy + r1 * Math.Sin(a),
                    Stroke = tick, StrokeThickness = 0.6
                });
            }

            core.Children.Add(DashedRing(Inner * 0.90, new double[] { 5, 8 }, 0.5, 30, false));
            core.Children.Add(DashedRing(Inner * 0.72, new double[] { 3, 11 }, 0.4, 22, true));
            core.Children.Add(DashedRing(Inner * 0.54, new double[] { 2, 7 }, 0.45, 16, false));
            core.Children.Add(DashedRing(Inner * 0.38, new double[] { 2, 12 }, 0.35, 12, true));

            var arcRot = new RotateTransform { CenterX = _cx, CenterY = _cy };
            var arcs = new Canvas { RenderTransform = arcRot };
            arcs.Children.Add(ArcPath(Inner * 0.88, Math.PI * 0.95, Math.PI * 1.70, MagentaHi, 3, 0.92));
            arcs.Children.Add(ArcPath(Inner * 0.66, Math.PI * 0.05, Math.PI * 0.50, Hex(0xFF6AB8), 2, 0.8));
            arcs.Children.Add(ArcPath(Inner * 0.50, Math.PI * 1.20, Math.PI * 1.55, Cyan, 1.5, 0.6));
            core.Children.Add(arcs);
            _spinners.Add(new RingAnim(arcRot, 7, false));

            var ctr = Radial(new[]
            {
                Stop(Hex(0xDFE9FF), 0.0),
                StopA(Hex(0x9A7BFF), 0.45, 0xCC),
                StopA(Hex(0x5A32C0), 1.0, 0x00)
            }, 0.5, 0.5);
            double cr = 30;
            var centre = new Ellipse
            {
                Width = cr * 2, Height = cr * 2, Fill = ctr,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _centreScale
            };
            Place(centre, _cx - cr, _cy - cr);
            core.Children.Add(centre);
            _centre = centre;

            core.Children.Add(Ring(Inner + 1, Cyan, 1.5, 0.6));
            core.Children.Add(Ring(CoreR, Magenta, 10, 1));

            _root.Children.Add(core);
        }

        // ================= frame: title / desc / switch / buttons =================
        private void BuildFrame()
        {
            var headerPanel = new StackPanel
            {
                Width = 260,
                IsHitTestVisible = false
            };
            _titleTb = new TextBlock
            {
                Text = _title,
                FontSize = 17,
                FontWeight = FontWeights.SemiBold,
                Foreground = TitlePinkBrush,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            _descTb = new TextBlock
            {
                Text = _description,
                FontSize = 10.5,
                Foreground = DescBlueBrush,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0),
                Visibility = string.IsNullOrEmpty(_description) ? Visibility.Collapsed : Visibility.Visible
            };
            headerPanel.Children.Add(_titleTb);
            headerPanel.Children.Add(_descTb);

            var headerBg = new Border
            {
                Child = headerPanel,
                Background = HeaderBgBrush,
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(10, 4, 10, 5),
                IsHitTestVisible = false
            };
            Place(headerBg, _cx - 140, 8);
            _frame.Children.Add(headerBg);

            // top-right switch: "Wacca" (when browsing Games) <-> "Other Games" (when browsing Wacca)
            _switchTb = new TextBlock
            {
                Text = _isWaccaMode ? "Other Games" : "Wacca",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = WhiteBrush,
                TextAlignment = TextAlignment.Center
            };
            _switchBtn = new Border
            {
                Child = _switchTb,
                MinWidth = 78,
                Padding = new Thickness(11, 5, 11, 5),
                CornerRadius = new CornerRadius(999),
                Background = PillBgBrush,
                BorderThickness = new Thickness(1.5),
                BorderBrush = _isWaccaMode ? MagentaBrush : CyanBrush,
                Cursor = Cursors.Hand
            };
            _switchBtn.MouseLeftButtonUp += (s, e) => { ToggleSourceSwitch(); e.Handled = true; };
            Canvas.SetRight(_switchBtn, 10);
            Canvas.SetTop(_switchBtn, 10);
            _frame.Children.Add(_switchBtn);

            // ÉTAPE 2 : les pilules héritées « Retour » / « défaut » / « OK » sont repositionnées
            // dans la zone centrale libre (sous le moyeu, au-dessus du bord) pour ne JAMAIS
            // chevaucher les libellés des quartiers (ex. « envers », Cemu).
            Pill("Retour", TitlePinkBrush, 44, D - 40, FireCancel);
            Pill("défaut", DescBlueBrush, D - 106, _cy - 10, FireDefault);

            // OK + sunburst in one unified clickable container
            var okBtn = new Canvas
            {
                Width = 84,
                Height = 34,
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand
            };
            okBtn.Children.Add(Sunburst(20, 17, 13, MagentaBrush));
            var ok = new TextBlock
            {
                Text = "OK",
                FontSize = 16,
                FontWeight = FontWeights.Medium,
                Foreground = TitlePinkBrush
            };
            ok.Measure(Inf);
            Place(ok, 40, 17 - ok.DesiredSize.Height / 2);
            okBtn.Children.Add(ok);
            okBtn.MouseLeftButtonUp += (s, e) => { RaiseConfirmed(); e.Handled = true; };
            Place(okBtn, _cx - 32, D - 49);
            _frame.Children.Add(okBtn);

            ArrowBtn(_cx - 96, D - 32, false, () => Step(-1));
            ArrowBtn(_cx + 96, D - 32, true, () => Step(1));
        }

        private void Pill(string text, Brush border, double x, double y, Action onClick)
        {
            var tb = new TextBlock
            {
                Text = text,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = PillTextBrush
            };
            var b = new Border
            {
                Child = tb,
                Padding = new Thickness(12, 5, 12, 5),
                CornerRadius = new CornerRadius(999),
                Background = PillBgBrush,
                BorderThickness = new Thickness(1.5),
                BorderBrush = border,
                Cursor = Cursors.Hand
            };
            b.MouseLeftButtonUp += (s, e) => { if (onClick != null) onClick(); e.Handled = true; };
            Place(b, x, y);
            _frame.Children.Add(b);
        }

        private void ArrowBtn(double cx, double cy, bool right, Action onClick)
        {
            const double size = 38;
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
                StrokeThickness = 1.5
            });
            double d = right ? 1 : -1;
            double mid = size / 2;
            var pts = new PointCollection
            {
                new Point(mid + d * 7, mid),
                new Point(mid - d * 6, mid - 8),
                new Point(mid - d * 6, mid + 8)
            };
            pts.Freeze();
            host.Children.Add(new Polygon { Points = pts, Fill = WhiteBrush });
            host.MouseLeftButtonUp += (s, e) => { if (onClick != null) onClick(); e.Handled = true; };
            Place(host, cx - mid, cy - mid);
            _frame.Children.Add(host);
        }

        private static Canvas Sunburst(double x, double y, double r, Brush col)
        {
            var c = new Canvas { IsHitTestVisible = false };
            for (int i = 0; i < 12; i++)
            {
                double a = i * (Math.PI / 6), dx = Math.Cos(a), dy = Math.Sin(a), px = -dy, py = dx, w = 2.2;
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
            Place(dot, x - r / 2, y - r / 2);
            c.Children.Add(dot);
            return c;
        }

        // ================= animation =================
        private void StartAnim()
        {
            if (_isAnimRunning) return;
            _isAnimRunning = true;

            _gradA.BeginAnimation(LinearGradientBrush.StartPointProperty, _gradAStartAnim);
            _gradA.BeginAnimation(LinearGradientBrush.EndPointProperty, _gradAEndAnim);
            _gradB.BeginAnimation(LinearGradientBrush.StartPointProperty, _gradBStartAnim);
            _gradB.BeginAnimation(LinearGradientBrush.EndPointProperty, _gradBEndAnim);

            foreach (var s in _spinners)
            {
                double from = s.Rev ? 360 : 0, to = s.Rev ? 0 : 360;
                var a = new DoubleAnimation(from, to, Dur(s.Secs * 1000)) { RepeatBehavior = RepeatBehavior.Forever };
                a.Freeze();
                s.T.BeginAnimation(RotateTransform.AngleProperty, a);
            }

            var pulse = new DoubleAnimation(1.0, 1.14, Dur(1200))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            pulse.Freeze();
            _centreScale.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
            _centreScale.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);

            if (_centre != null)
            {
                var fade = new DoubleAnimation(0.9, 1.0, Dur(1200))
                {
                    AutoReverse = true,
                    RepeatBehavior = RepeatBehavior.Forever,
                    EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
                };
                fade.Freeze();
                _centre.BeginAnimation(UIElement.OpacityProperty, fade);
            }
        }

        private void StopAnim()
        {
            _isAnimRunning = false;

            _gradA.BeginAnimation(LinearGradientBrush.StartPointProperty, null);
            _gradA.BeginAnimation(LinearGradientBrush.EndPointProperty, null);
            _gradB.BeginAnimation(LinearGradientBrush.StartPointProperty, null);
            _gradB.BeginAnimation(LinearGradientBrush.EndPointProperty, null);

            foreach (var s in _spinners) s.T.BeginAnimation(RotateTransform.AngleProperty, null);
            _centreScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _centreScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            if (_centre != null) _centre.BeginAnimation(UIElement.OpacityProperty, null);
        }

        // ================= helpers =================
        private Path DashedRing(double r, double[] dash, double opacity, double secs, bool rev)
        {
            var geo = new EllipseGeometry(new Point(_cx, _cy), r, r);
            geo.Freeze();
            var dc = new DoubleCollection(dash);
            dc.Freeze();
            var rot = new RotateTransform { CenterX = _cx, CenterY = _cy };
            var p = new Path
            {
                Data = geo,
                Stroke = FrozenBrush(Cyan, opacity),
                StrokeThickness = 1,
                StrokeDashArray = dc,
                RenderTransform = rot
            };
            _spinners.Add(new RingAnim(rot, secs, rev));
            return p;
        }

        private Path ArcPath(double r, double a0, double a1, Color col, double w, double opacity)
        {
            var p0 = new Point(_cx + r * Math.Cos(a0), _cy + r * Math.Sin(a0));
            var p1 = new Point(_cx + r * Math.Cos(a1), _cy + r * Math.Sin(a1));
            var fig = new PathFigure { StartPoint = p0, IsClosed = false };
            fig.Segments.Add(new ArcSegment(
                p1, new Size(r, r), 0, Math.Abs(a1 - a0) > Math.PI,
                a1 >= a0 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true));
            var geo = new PathGeometry();
            geo.Figures.Add(fig);
            geo.Freeze();
            return new Path
            {
                Data = geo,
                Stroke = FrozenBrush(col, opacity),
                StrokeThickness = w,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            };
        }

        private Ellipse Ring(double r, Color c, double w, double opacity)
        {
            var e = new Ellipse
            {
                Width = r * 2, Height = r * 2, Fill = Brushes.Transparent,
                Stroke = FrozenBrush(c, opacity), StrokeThickness = w
            };
            Place(e, _cx - r, _cy - r);
            return e;
        }

        private static RadialGradientBrush Radial(GradientStop[] stops, double ox, double oy)
        {
            var b = new RadialGradientBrush
            {
                GradientOrigin = new Point(ox, oy),
                Center = new Point(ox, oy),
                RadiusX = 0.5, RadiusY = 0.5
            };
            foreach (var s in stops) b.GradientStops.Add(s);
            b.Freeze();
            return b;
        }

        private static SolidColorBrush FrozenBrush(Color c, double opacity = 1.0)
        {
            var b = new SolidColorBrush(c) { Opacity = opacity };
            b.Freeze();
            return b;
        }

        private Point Pol(double r, double a) { return new Point(_cx + r * Math.Cos(a), _cy + r * Math.Sin(a)); }
        private static GradientStop Stop(Color c, double off) { return new GradientStop(c, off); }
        private static GradientStop StopA(Color c, double off, byte a)
        { return new GradientStop(Color.FromArgb(a, c.R, c.G, c.B), off); }
        private static void Place(UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); }
        private static Color Hex(uint rgb)
        { return Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb); }
        private static Duration Dur(double ms) { return new Duration(TimeSpan.FromMilliseconds(ms)); }
        private static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
        private static double Norm(double d) { return ((d % 360.0) + 360.0) % 360.0; }
        private static double SignedDeltaDeg(double a, double b) { return Norm(a - b + 180.0) - 180.0; }
        private static readonly Size Inf = new Size(double.PositiveInfinity, double.PositiveInfinity);
    }
}
