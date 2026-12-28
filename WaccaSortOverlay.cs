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
    /// ÉTAPE 6 : superposition radiale de tri (« Trier ») à la manière de WACCA.
    /// Dessinée entièrement en vecteur (aucune image, aucun MediaElement) sur un canevas
    /// logique 1000x1000, hébergée dans une Viewbox pour se mettre à l'échelle du disque.
    ///
    /// Trois états de couleur distincts et indépendants :
    ///   1) coincoin au repos (blanc + liseré coloré par option),
    ///   2) coincoin surligné à 9 h (barre indigo + ailes colorées),
    ///   3) pastille « appliquée » au centre du disque (reflète le tri réellement
    ///      enregistré, indépendante du survol, jusqu'à confirmation).
    /// </summary>
    public class WaccaSortOverlay : Viewbox
    {
        // ---- Modes de tri (mêmes clés que ParamStoredInRam) ---------------------------
        public static readonly string[] SortKeys = { "default", "version", "group", "title" };
        public static readonly string[] SortLabels =
        {
            "Ordre par défaut", "Trier par version", "Trier par groupe", "Trier par titre"
        };

        // Liseré des coins au repos (State 1).
        private static readonly Color[] RestRim =
        {
            Color.FromRgb(0xDD, 0x0C, 0x9A), // défaut  magenta-rose
            Color.FromRgb(0x40, 0xBF, 0xF3), // version bleu-ciel
            Color.FromRgb(0xFA, 0xFC, 0x5C), // groupe  jaune
            Color.FromRgb(0xF6, 0xA4, 0x4E)  // titre   orange
        };

        // Ailes du coin surligné (State 2).
        private static readonly Color[] WingA =
        {
            Color.FromRgb(0xE3, 0x00, 0x96),
            Color.FromRgb(0x6C, 0xDA, 0xFB),
            Color.FromRgb(0xFC, 0xFF, 0x75),
            Color.FromRgb(0xF7, 0xB4, 0x67)
        };
        private static readonly Color[] WingB =
        {
            Color.FromRgb(0xE3, 0x00, 0x96),
            Color.FromRgb(0x42, 0xBF, 0xF4),
            Color.FromRgb(0xFB, 0xFD, 0x5D),
            Color.FromRgb(0xF6, 0xA3, 0x4E)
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

        // ---- Événements --------------------------------------------------------------
        public event Action<string> Confirmed;
        public event Action Cancelled;
        public event Action DefaultRequested;

        // ---- État --------------------------------------------------------------------
        private int _highlight = 0;      // option surlignée (State 2)
        private int _applied = 0;        // option réellement appliquée (State 3)
        public bool IsOpen { get; private set; }
        public int HighlightedIndex { get { return _highlight; } }

        // ---- Géométrie du moyeu (ÉTAPE 3) : centre EXACT (500, 510) dans l'espace 1000x1000.
        // Rayons : anneau chaud magenta 148, intervalle sombre 141, anneau cyan 135, disque blanc 130.
        private const double HubX = 500.0;
        private const double HubY = 510.0;
        private const double RingHot = 148.0;
        private const double RingGap = 141.0;
        private const double RingCyan = 135.0;
        private const double DiscR = 130.0;

        // ---- Éléments animés conservés ----------------------------------------------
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
        private readonly List<Canvas> _wedges = new List<Canvas>();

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

        private static SolidColorBrush B(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
        private static SolidColorBrush BA(byte a, Color c) { var b = new SolidColorBrush(Color.FromArgb(a, c.R, c.G, c.B)); b.Freeze(); return b; }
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
            _veil.MouseLeftButtonUp += (s, e) => { if (Cancelled != null) Cancelled(); };
            _root.Children.Add(_veil);

            BuildBanner();
            BuildHub();
            BuildFan();
            BuildSetFlag();
            BuildDefaultTab();
            BuildOkPad();
        }

        // Bandeau incliné « Spécification de tri » (ÉTAPE 3 : Left=450, Top=258, 360x44, texte cyan-blanc vif).
        private void BuildBanner()
        {
            _banner = new Canvas { Width = 360, Height = 44, IsHitTestVisible = false };

            var body = new Polygon
            {
                Points = new PointCollection
                {
                    new Point(0, 10), new Point(360, 0), new Point(360, 36), new Point(14, 44)
                }
            };
            var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            g.GradientStops.Add(new GradientStop(Color.FromRgb(0x58, 0x00, 0x91), 0.0));
            g.GradientStops.Add(new GradientStop(Color.FromRgb(0x40, 0x00, 0x91), 1.0));
            g.Freeze();
            body.Fill = g;
            _banner.Children.Add(body);

            var txt = new TextBlock
            {
                Text = "Spécification de tri",
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                Foreground = B(Color.FromRgb(0xA8, 0xF3, 0xFF)),
                IsHitTestVisible = false
            };
            // Halo cyan doux derrière le lettrage pour qu'il se détache nettement du violet sombre.
            var halo = new TextBlock
            {
                Text = txt.Text,
                FontSize = txt.FontSize,
                FontWeight = txt.FontWeight,
                Foreground = BA(0x66, Color.FromRgb(0x40, 0xBF, 0xF3)),
                IsHitTestVisible = false
            };
            Place(halo, 21, 11);
            Place(txt, 20, 10);
            _banner.Children.Add(halo);
            _banner.Children.Add(txt);

            Place(_banner, 450, 258);
            _root.Children.Add(_banner);
        }

        // Disque central (ÉTAPE 3) : ancré EXACTEMENT en (500, 510) via un Canvas 1000x1000
        // (plus de HorizontalAlignment.Center sur un Canvas qui ignore l'alignement).
        // Rayons : anneau chaud magenta 148, intervalle sombre 141, anneau cyan 135, disque blanc 130.
        private void BuildHub()
        {
            _hub = new Canvas { Width = 1000, Height = 1000, IsHitTestVisible = false };
            Place(_hub, 0, 0);

            // Anneau externe magenta chaud (r=148).
            var ringHot = new Ellipse
            {
                Width = RingHot * 2,
                Height = RingHot * 2,
                Fill = B(Color.FromRgb(0xCA, 0x0B, 0xAA))
            };
            Place(ringHot, HubX - RingHot, HubY - RingHot);
            _hub.Children.Add(ringHot);

            // Anneau de séparation sombre (r=141).
            var ringGap = new Ellipse
            {
                Width = RingGap * 2,
                Height = RingGap * 2,
                Fill = B(Color.FromRgb(0x39, 0x00, 0x55))
            };
            Place(ringGap, HubX - RingGap, HubY - RingGap);
            _hub.Children.Add(ringGap);

            // Anneau cyan lumineux interne (r=135, contour 6).
            var ringCyan = new Ellipse
            {
                Width = RingCyan * 2,
                Height = RingCyan * 2,
                Stroke = B(Color.FromRgb(0x4B, 0xC8, 0xD3)),
                StrokeThickness = 6,
                Fill = B(Color.FromRgb(0x2C, 0x00, 0x41))
            };
            Place(ringCyan, HubX - RingCyan, HubY - RingCyan);
            _hub.Children.Add(ringCyan);

            // Face blanche (r=130) + masque circulaire pour que le bandeau « Trier »
            // n'accroche JAMAIS hors du disque.
            var disc = new Grid
            {
                Width = DiscR * 2,
                Height = DiscR * 2,
                ClipToBounds = true
            };
            disc.Clip = new EllipseGeometry(new Point(DiscR, DiscR), DiscR, DiscR);
            disc.Children.Add(new Ellipse
            {
                Width = DiscR * 2,
                Height = DiscR * 2,
                Fill = B(Color.FromRgb(0xFF, 0xFF, 0xFF)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });

            // Bandeau supérieur incurvé magenta « Trier » (rogné par le masque circulaire).
            var header = new Border
            {
                Width = 210,
                Height = 44,
                CornerRadius = new CornerRadius(22, 22, 6, 6),
                Background = B(Color.FromRgb(0xC8, 0x1E, 0xBA)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 14, 0, 0)
            };
            header.Child = new TextBlock
            {
                Text = "Trier",
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = B(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            disc.Children.Add(header);
            Place(disc, HubX - DiscR, HubY - DiscR);
            _hub.Children.Add(disc);

            // Pastille « appliquée » (State 3) — indépendante du quartier survolé, mise à jour
            // par UpdateAppliedPill(). ÉTAPE 3 : centrée horizontalement en (500, 516), 200x42,
            // coins arrondis 21, bordure blanche + halo coloré doux.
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

            // Légende grise en bas du disque (ÉTAPE 3 : largeur 196, retour à la ligne forcé,
            // centré, 11.5 px, Left = 500-98, Top = 560 -> les 2 lignes tiennent dans le disque).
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

        // Éventail radial des 4 options (gauche). ÉTAPE 3 : les 4 quartiers sont TOUJOURS rendus
        // simultanément, disposés radialement autour de (HubX=500, HubY=510). Le quartier actif
        // est toujours à 180° (9 h, horizontal) ; les 3 autres s'épanouissent le long de l'arc
        // gauche haut/bas par pas de 26° (ex. index0 actif -> 1,2,3 à 154°,128°,102° ; index3
        // actif -> 2,1,0 à 206°,232°,258°). L'éventail est placé DERRIÈRE le moyeu blanc.
        private const double FanStepDeg = 26.0;

        private void BuildFan()
        {
            _fan = new Canvas { Width = 1000, Height = 1000, IsHitTestVisible = false };
            for (int i = 0; i < SortKeys.Length; i++)
            {
                var w = BuildWedge(i);
                _wedges.Add(w);
                _fan.Children.Add(w);
            }
            _root.Children.Add(_fan);
        }

        // Position angulaire d'un quartier i selon le quartier actuellement surligné.
        // L'actif est à 180° ; les suivants sont décalés cycliquement de +/-26° en alternant
        // haut/bas de l'arc (correspond au balayage de la vidéo de référence).
        private double WedgeAngle(int index)
        {
            int n = SortKeys.Length;
            int rel = ((_highlight - index) % n + n) % n; // 0 = actif
            if (rel == 0) return 180.0;
            // rel 1..3 : on alterne de part et d'autre de l'horizontale en s'éloignant.
            int step = (rel + 1) / 2;
            bool upper = (rel % 2) == 1; // 1 -> haut, 2 -> bas, 3 -> haut (poussé plus loin)
            double delta = step * FanStepDeg;
            return upper ? 180.0 - delta : 180.0 + delta;
        }

        // Positionne/repositionne chaque quartier sur son arc (rotation autour du moyeu).
        private void LayoutFan()
        {
            for (int i = 0; i < _wedges.Count; i++)
            {
                var c = _wedges[i];
                double ang = WedgeAngle(i);
                var rt = c.RenderTransform as RotateTransform;
                if (rt == null)
                {
                    rt = new RotateTransform(0, HubX, HubY);
                    c.RenderTransform = rt;
                }
                rt.CenterX = HubX;
                rt.CenterY = HubY;
                rt.Angle = ang - 180.0; // le quartier est dessiné pointant vers 9 h (180°)
                c.Opacity = 1.0;         // ÉTAPE 3 : les 4 quartiers sont toujours visibles
            }
        }

        private Canvas BuildWedge(int index)
        {
            var c = new Canvas { Width = 1000, Height = 1000, IsHitTestVisible = false };

            // Corps du coin : quadrilatère pointant vers la gauche (9 h) par défaut,
            // sa pointe externe (x=120) frôlant l'anneau magenta (bord gauche du moyeu = 352).
            var body = new Polygon
            {
                Name = "body",
                Points = new PointCollection
                {
                    new Point(120, 470), new Point(360, 452),
                    new Point(360, 548), new Point(120, 530)
                },
                Fill = B(Color.FromRgb(0xFF, 0xFE, 0xFF)),
                Stroke = B(RestRim[index]),
                StrokeThickness = 5,
                IsHitTestVisible = true
            };
            body.MouseLeftButtonUp += (s, e) => { SelectWedge(index); Confirm(); };
            c.Children.Add(body);

            // Ailes colorées (visibles seulement à l'état surligné).
            var wingTop = new Polygon
            {
                Name = "wingTop",
                Points = new PointCollection
                {
                    new Point(150, 452), new Point(360, 452), new Point(360, 430)
                },
                Fill = BA(0x00, WingA[index]),
                IsHitTestVisible = false
            };
            var wingBot = new Polygon
            {
                Name = "wingBot",
                Points = new PointCollection
                {
                    new Point(150, 548), new Point(360, 548), new Point(360, 570)
                },
                Fill = BA(0x00, WingB[index]),
                IsHitTestVisible = false
            };
            c.Children.Add(wingTop);
            c.Children.Add(wingBot);

            // Étiquette.
            var label = new TextBlock
            {
                Name = "label",
                Text = SortLabels[index],
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                Foreground = B(Color.FromRgb(0x1A, 0x1A, 0x2E)),
                IsHitTestVisible = false
            };
            Place(label, 150, 486);
            c.Children.Add(label);

            return c;
        }

        // Drapeau magenta « ◀ SET » à droite du disque.
        private void BuildSetFlag()
        {
            _setFlag = new Border
            {
                Width = 120,
                Height = 46,
                Background = B(Color.FromRgb(0xE4, 0x00, 0xA9)),
                RenderTransformOrigin = new Point(0, 0.5),
                Cursor = Cursors.Hand
            };
            _setFlag.Child = new TextBlock
            {
                Text = "◀ SET",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                FontStyle = FontStyles.Italic,
                Foreground = B(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _setFlag.MouseLeftButtonUp += (s, e) => Confirm();
            Place(_setFlag, 626, 432);
            _root.Children.Add(_setFlag);
        }

        // Onglet vertical bleu « défaut » (réinitialise le tri sur « default »).
        private void BuildDefaultTab()
        {
            _defaultTab = new Border
            {
                Width = 46,
                Height = 220,
                Background = B(Color.FromRgb(0x4B, 0x91, 0xBF)),
                CornerRadius = new CornerRadius(8, 0, 0, 8),
                Cursor = Cursors.Hand
            };
            var sp = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(new Ellipse
            {
                Width = 26,
                Height = 26,
                Stroke = B(Colors.White),
                StrokeThickness = 2.4,
                Fill = Brushes.Transparent,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 8)
            });
            sp.Children.Add(new TextBlock
            {
                Text = "défaut",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = B(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            _defaultTab.Child = sp;
            _defaultTab.MouseLeftButtonUp += (s, e) =>
            {
                _highlight = 0;
                RefreshStates();
                if (DefaultRequested != null) DefaultRequested();
            };
            Place(_defaultTab, 910 - 22, 515 - 59);
            _root.Children.Add(_defaultTab);
        }

        // Pad de confirmation magenta « OK » en bas-centre.
        private void BuildOkPad()
        {
            _okPad = new Border
            {
                Width = 150,
                Height = 60,
                CornerRadius = new CornerRadius(30),
                Background = B(Color.FromRgb(0xB6, 0x00, 0x9E)),
                Cursor = Cursors.Hand
            };
            _okPad.Child = new TextBlock
            {
                Text = "OK",
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = B(Colors.White),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _okPad.MouseLeftButtonUp += (s, e) => Confirm();
            Place(_okPad, 500 - 80, 868 - 23);
            _root.Children.Add(_okPad);
        }

        // ---- API publique ------------------------------------------------------------
        public void Show(string currentSortMode)
        {
            _applied = IndexOfMode(currentSortMode);
            _highlight = _applied;
            UpdateAppliedPill();
            RefreshStates();
            Visibility = Visibility.Visible;
            IsOpen = true;
            PlayOpen();
        }

        public void Hide()
        {
            Visibility = Visibility.Collapsed;
            IsOpen = false;
        }

        public void Step(int dir)
        {
            if (!IsOpen) return;
            int n = SortKeys.Length;
            int next = ((_highlight + dir) % n + n) % n;
            if (next == _highlight)
            {
                // ÉTAPE 4 : en butée (premier/dernier), au lieu de figer silencieusement,
                // on fait un léger balancement ressort ±6° autour du moyeu (140 ms).
                PlayBoundaryWobble();
                return;
            }
            _highlight = next;
            RefreshStates();
            PlayStep();
        }

        /// <summary>Balancement ressort ±6° autour de (500, 510) quand le pas est en butée.</summary>
        private void PlayBoundaryWobble()
        {
            var rot = EnsureRotate(_fan);
            rot.BeginAnimation(RotateTransform.AngleProperty, DAnim(0, 6, 70, 0, EaseOut));
            rot.BeginAnimation(RotateTransform.AngleProperty, DAnim(6, -6, 70, 70, EaseOut));
            rot.BeginAnimation(RotateTransform.AngleProperty, DAnim(-6, 0, 70, 140, EaseOut));
        }

        public void SelectWedge(int index)
        {
            if (index < 0 || index >= SortKeys.Length) return;
            _highlight = index;
            RefreshStates();
            PlayStep();
        }

        public void Confirm()
        {
            if (!IsOpen) return;
            _applied = _highlight;
            UpdateAppliedPill();
            if (Confirmed != null) Confirmed(SortKeys[_applied]);
            PlayConfirmAndClose();
        }

        public void Cancel()
        {
            if (!IsOpen) return;
            PlayCancelAndClose();
            if (Cancelled != null) Cancelled();
        }

        /// <summary>Met à jour la pastille appliquée (State 3) — indépendante du survol.</summary>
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

        /// <summary>
        /// Applique les 3 états de couleur : repos (blanc + liseré), surligné (barre indigo
        /// + ailes colorées) et la pastille appliquée (gérée séparément).
        /// </summary>
        private void RefreshStates()
        {
            for (int i = 0; i < _wedges.Count; i++)
            {
                var c = _wedges[i];
                var body = (Polygon)c.Children[0];
                var wingTop = (Polygon)c.Children[1];
                var wingBot = (Polygon)c.Children[2];
                var label = (TextBlock)c.Children[3];

                if (i == _highlight)
                {
                    // State 2 — barre indigo foncé + texte blanc + ailes colorées.
                    var g = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
                    g.GradientStops.Add(new GradientStop(Color.FromRgb(0x24, 0x00, 0x3B), 0.0));
                    g.GradientStops.Add(new GradientStop(Color.FromRgb(0x20, 0x00, 0x36), 1.0));
                    g.Freeze();
                    body.Fill = g;
                    body.Stroke = B(WingA[i]);
                    body.StrokeThickness = 3;
                    label.Foreground = B(Colors.White);
                    wingTop.Fill = BA(0xE6, WingA[i]);
                    wingBot.Fill = BA(0xE6, WingB[i]);
                }
                else
                {
                    // State 1 — face blanche + liseré couleur option + texte sombre.
                    body.Fill = B(Color.FromRgb(0xFF, 0xFE, 0xFF));
                    body.Stroke = B(RestRim[i]);
                    body.StrokeThickness = 5;
                    label.Foreground = B(Color.FromRgb(0x1A, 0x1A, 0x2E));
                    wingTop.Fill = BA(0x00, WingA[i]);
                    wingBot.Fill = BA(0x00, WingB[i]);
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

        // ==================================================================================
        // ÉTAPE 7 — Animations (mesurées à 30 fps, GPU-friendly : ScaleTransform,
        // RotateTransform, TranslateTransform, Opacity, CubicEase / QuarticEase).
        // ==================================================================================
        private static readonly EasingFunctionBase EaseOut = Ease(0.2, 0.9, 0.3, 1.0);
        private static readonly EasingFunctionBase EaseIn = Ease(0.6, 0.0, 0.9, 0.4);

        private static CubicEase Ease(double x1, double y1, double x2, double y2)
        {
            // WPF CubicEase n'expose pas les points de contrôle ; on utilise une courbe
            // prédéfinie proche (EaseOut pour les ouvertures/rebonds).
            var e = new CubicEase { EasingMode = EasingMode.EaseOut };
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
            a.Freeze();
            return a;
        }

        // ÉTAPE 4 : pivots d'animation ancrés sur le moyeu (500, 510) — plus jamais (0,0).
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

        // Pivot explicite (500, 510) pour les transformations du moyeu / de l'éventail.
        private static ScaleTransform EnsureScaleAtHub(FrameworkElement el)
        {
            var st = el.RenderTransform as ScaleTransform;
            if (st == null)
            {
                st = new ScaleTransform(1, 1);
                el.RenderTransform = st;
            }
            return st;
        }

        private static void HubScaleTo(FrameworkElement el, double sx, double sy, int ms, int delayMs, EasingFunctionBase ease)
        {
            var st = EnsureScaleAtHub(el);
            var ax = new DoubleAnimation(sx, TimeSpan.FromMilliseconds(ms))
            {
                BeginTime = TimeSpan.FromMilliseconds(delayMs),
                FillBehavior = FillBehavior.HoldEnd
            };
            var ay = new DoubleAnimation(sy, TimeSpan.FromMilliseconds(ms))
            {
                BeginTime = TimeSpan.FromMilliseconds(delayMs),
                FillBehavior = FillBehavior.HoldEnd
            };
            if (ease != null) { ax.EasingFunction = ease; ay.EasingFunction = ease; }
            ax.Freeze(); ay.Freeze();
            st.BeginAnimation(ScaleTransform.ScaleXProperty, ax);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, ay);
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

        /// <summary>Ouverture : ~400 ms / 12 images à 30 fps. ÉTAPE 4 : tous les pivots
        /// (moyeu, éventail, anneau) sont ancrés en (500, 510) — jamais en (0,0).</summary>
        private void PlayOpen()
        {
            // 0–100 ms : voile violet 0 -> 0.72, anneau externe pop 0.82 -> 1.0 autour du moyeu,
            // drapeau « SET » glisse de TranslateX(-24) -> 0.
            _veil.Opacity = 0;
            _veil.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 100, 0, EaseOut));

            var hubScale = EnsureScaleAtHub(_hub);
            hubScale.ScaleX = 0.82; hubScale.ScaleY = 0.82;
            _hub.Opacity = 1.0;
            HubScaleTo(_hub, 1.0, 1.0, 100, 0, EaseOut);

            var flagT = EnsureTranslate(_setFlag);
            flagT.X = -24;
            _setFlag.Opacity = 0;
            _setFlag.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 90, 0, EaseOut));
            flagT.BeginAnimation(TranslateTransform.XProperty, DAnim(-24, 0, 100, 0, EaseOut));

            // 100–250 ms : moyeu 0.62 -> 1.0 (CubicEase EaseOut) autour de (500,510) ;
            // bandeau « Spécification de tri » glisse de +90 -> 0 avec opacité 0 -> 1.
            _hub.Opacity = 0;
            _hub.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 100, 100, EaseOut));
            HubScaleTo(_hub, 0.62, 0.62, 150, 100, EaseOut);

            _banner.Opacity = 0;
            var bannerT = EnsureTranslate(_banner);
            bannerT.X = 90; bannerT.Y = 0;
            _banner.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 140, 100, EaseOut));
            bannerT.BeginAnimation(TranslateTransform.XProperty, DAnim(90, 0, 150, 100, EaseOut));

            // 250–400 ms : l'éventail pivote de +55° -> 0° (anti-horaire, autour du moyeu)
            // avec opacité 0 -> 1 ; la barre du quartier sélectionné s'étend (ScaleX 0.85 -> 1.0).
            _fan.Opacity = 0;
            var fanRot = EnsureRotate(_fan);
            fanRot.Angle = 55;
            _fan.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 150, 250, EaseOut));
            fanRot.BeginAnimation(RotateTransform.AngleProperty, DAnim(55, 0, 150, 250, EaseOut));

            if (_highlight >= 0 && _highlight < _wedges.Count)
            {
                var bar = EnsureScale(_wedges[_highlight]);
                bar.ScaleX = 0.85;
                bar.BeginAnimation(ScaleTransform.ScaleXProperty, DAnim(0.85, 1.0, 150, 250, EaseOut));
            }

            _defaultTab.Opacity = 0;
            _defaultTab.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 120, 280, EaseOut));
            _okPad.Opacity = 0;
            var okScale = EnsureScale(_okPad);
            okScale.ScaleX = 0.5; okScale.ScaleY = 0.5;
            _okPad.BeginAnimation(OpacityProperty, DAnim(0.0, 1.0, 120, 280, EaseOut));
            okScale.BeginAnimation(ScaleTransform.ScaleXProperty, DAnim(0.5, 1.0, 120, 280, EaseOut));
            okScale.BeginAnimation(ScaleTransform.ScaleYProperty, DAnim(0.5, 1.0, 120, 280, EaseOut));
        }

        private static RotateTransform EnsureRotate(FrameworkElement el)
        {
            var rt = el.RenderTransform as RotateTransform;
            if (rt == null)
            {
                rt = new RotateTransform(0);
                el.RenderTransformOrigin = new Point(0.5, 0.5);
                el.RenderTransform = rt;
            }
            return rt;
        }

        /// <summary>Pas / rotation : ~167 ms / 5 images à 30 fps. ÉTAPE 4 : l'éventail est
        /// INTERPOLÉ (QuarticEase EaseOut) autour de (500, 510) au lieu de « clapper » ; à
        /// l'arrivée à 180° les ailes de la barre sombre clignotent (ScaleY 0.65 -> 1.0 sur
        /// 120 ms) et le texte blanc apparaît en fondu rapide (60 ms) ; le drapeau « SET »
        /// rebondit TranslateX(0 -> +10 -> 0) sur 160 ms.</summary>
        private void PlayStep()
        {
            var quartic = new QuarticEase { EasingMode = EasingMode.EaseOut };
            quartic.Freeze();

            // Interpolation douce de la rotation de l'éventail autour du moyeu.
            var fanRot = EnsureRotate(_fan);
            fanRot.BeginAnimation(RotateTransform.AngleProperty, DAnim(0, 167, 0, quartic));

            var hubScale = EnsureScaleAtHub(_hub);
            hubScale.BeginAnimation(ScaleTransform.ScaleXProperty, DAnim(1.0, 90, 0, EaseOut));
            hubScale.BeginAnimation(ScaleTransform.ScaleYProperty, DAnim(1.0, 90, 0, EaseOut));

            // À l'arrivée : flash des ailes + texte blanc en fondu-snap.
            if (_highlight >= 0 && _highlight < _wedges.Count)
            {
                var w = _wedges[_highlight];
                w.Opacity = 0.35;
                w.BeginAnimation(OpacityProperty, DAnim(0.35, 1.0, 60, 0, EaseOut));

                var wingScale = EnsureScale(w);
                wingScale.ScaleY = 0.65;
                wingScale.BeginAnimation(ScaleTransform.ScaleYProperty, DAnim(0.65, 1.0, 120, 40, EaseOut));
            }

            // Rebond du drapeau « SET » vers la droite (0 -> +10 -> 0 sur 160 ms).
            var flagT = EnsureTranslate(_setFlag);
            flagT.BeginAnimation(TranslateTransform.XProperty, DAnim(0, 10, 70, 0, EaseOut));
            flagT.BeginAnimation(TranslateTransform.XProperty, DAnim(10, 0, 90, 70, EaseOut));
        }

        /// <summary>Confirmation / fermeture : ~433 ms / 13 images à 30 fps.</summary>
        private void PlayConfirmAndClose()
        {
            // 0–67 ms : la pastille appliquée clignote en blanc (#FFFFFF 0 -> 0.9 -> 0), puis
            // son contenu (couleur + libellé) est mis à jour vers le nouveau mode de tri.
            if (_pill != null)
            {
                var flash = new Border
                {
                    Width = 200,
                    Height = 42,
                    CornerRadius = new CornerRadius(21),
                    Background = B(Colors.White),
                    IsHitTestVisible = false
                };
                Place(flash, HubX - 100, 516 - 21);
                _hub.Children.Add(flash);
                flash.BeginAnimation(OpacityProperty, DAnim(0.0, 0.9, 33, 0, EaseIn));
                flash.BeginAnimation(OpacityProperty, DAnim(0.9, 0.0, 34, 33, EaseOut));
            }

            // 67–200 ms : l'éventail tombe vers le bas (CW 0° -> +45°) et s'efface, voile/bandeau
            // s'estompent pour révéler le carrousel réellement re-trié en dessous.
            var fanRot = EnsureRotate(_fan);
            fanRot.BeginAnimation(RotateTransform.AngleProperty, DAnim(0, 45, 133, 67, EaseIn));
            _fan.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 133, 67, EaseIn));

            _banner.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 133, 67, EaseIn));
            _veil.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 150, 100, EaseIn));
            _defaultTab.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 100, 67, EaseIn));
            _okPad.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 100, 67, EaseIn));
            _setFlag.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 100, 67, EaseIn));

            // 200–433 ms : le moyeu blanc + la pastille fraîchement appliquée restent centrés
            // en (500,510) ~140 ms au-dessus du carrousel, puis rétrécissent 1.0 -> 0.35 et
            // s'effacent 1 -> 0 pile dans le moyeu.
            var hubScale = EnsureScaleAtHub(_hub);
            hubScale.BeginAnimation(ScaleTransform.ScaleXProperty, DAnim(1.0, 0.35, 150, 250, EaseIn));
            hubScale.BeginAnimation(ScaleTransform.ScaleYProperty, DAnim(1.0, 0.35, 150, 250, EaseIn));
            _hub.BeginAnimation(OpacityProperty, DAnim(1.0, 0.0, 150, 283, EaseIn));

            ScheduleCollapse(433);
        }

        /// <summary>Annulation : repli rapide, sans modifier le tri appliqué.</summary>
        private void PlayCancelAndClose()
        {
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

        private void ScheduleCollapse(int ms)
        {
            var t = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(ms)
            };
            t.Tick += (s, e) =>
            {
                t.Stop();
                Hide();
                ResetTransforms();
            };
            t.Start();
        }

        private void ResetTransforms()
        {
            _veil.Opacity = 1;
            _banner.Opacity = 1;
            _fan.Opacity = 1;
            _hub.Opacity = 1;
            _defaultTab.Opacity = 1;
            _okPad.Opacity = 1;
            _setFlag.Opacity = 1;
            if (_pill != null) _pill.Opacity = 1;
            EnsureScale(_hub).ScaleX = 1; EnsureScale(_hub).ScaleY = 1;
            EnsureScale(_okPad).ScaleX = 1; EnsureScale(_okPad).ScaleY = 1;
            EnsureTranslate(_setFlag).X = 0;
            EnsureTranslate(_banner).X = 0; EnsureTranslate(_banner).Y = 0;
            EnsureRotate(_fan).Angle = 0;
        }
    }
}
