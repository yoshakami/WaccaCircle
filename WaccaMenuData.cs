using System;
using System.Collections.Generic;

namespace SpinWheelApp
{
    /// <summary>
    /// WaccaMenuData — construit les listes d'options réelles pour chaque arrowMode
    /// à partir des valeurs définies dans WaccaCircle.cs et WaccaTable.cs.
    ///
    ///   arrowMode 0 = App          (liste des applications du dossier courant)
    ///   arrowMode 1 = Anim         (noms des animations LED de WaccaTable.cs, indices 0..16)
    ///   arrowMode 2 = Volume       (0..100, pas = intervalSet)
    ///   arrowMode 3 = Delay        (5, 10, 15 ... 200 ms)
    ///   arrowMode 4 = Brightness   (0..100, pas = intervalSet)
    ///   arrowMode 5 = Anim Speed   (vitesse de rotation de l'anneau, indices 0..10)
    ///   arrowMode 6 = Enter / Esc  (0 = Entrée, 1 = Échap)
    ///   arrowMode 7 = DInput 14/15 (0 = Bouton 14, 1 = Bouton 15)
    ///   arrowMode 8 = Interval Set (1..20)
    /// </summary>
    public static class WaccaMenuData
    {
        public const int MinVolume = 0;
        public const int MaxVolume = 100;
        public const int MinBrightness = 0;
        public const int MaxBrightness = 100;
        public const int MinInterval = 1;
        public const int MaxInterval = 20;
        public const int DefaultInterval = 5;
        public const int DefaultDelayMs = 10;

        public struct Spec
        {
            public string Title;
            public string Description;
            public List<string> Items;
            public int SelectedIndex;
            public bool IsReadOnly;
        }

        // Labels corrigés (annulation du rechercher/remplacer accidentel "Color" -> "WaccaColor")
        // Indices 0..16 (l'indice 17 "Custom" n'est pas accessible par défilement normal).
        public static readonly string[] AnimLabels =
        {
            "Static",
            "Breathe",
            "Mid-Breathe",
            "Sine Mid-Breathe",
            "Sine Breathe",
            "Jump",
            "Reverse Jump",
            "Color Cycle",
            "Reverse Color Cycle",
            "Freeze",
            "Full Circle Jump",
            "Full Circle Reverse Jump",
            "Full Circle Color Cycle",
            "Full Circle Reverse Color Cycle",
            "Wacca",
            "Reverse Wacca",
            "Off"
        };

        // Liste des applications (indices alignés sur WaccaCircle.waccaCircleApps)
        public static readonly string[] AppLabels =
        {
            "WaccaCircleLauncher",
            "WaccaCircle12",
            "WaccaCircle24",
            "WaccaCircle32",
            "WaccaCircle96",
            "WaccaCircleTaiko",
            "WaccaCircleSDVX",
            "WaccaCircleRPG",
            "WaccaCircleLoveLive",
            "WaccaCircleCemu",
            "WaccaCircleOsu",
            "WaccaCircleKeyboard"
        };

        // Plage fixe de délai : 5..200 ms par pas de 5 ms
        public static readonly int[] DelayMs = BuildSteppedValues(5, 200, 5);
        private static readonly string[] DelayLabels = FormatLabels(DelayMs, " ms");

        // Caches précalculés pour éviter les allocations répétées à chaque ouverture de menu
        private static readonly int[] DefaultPercentValues = BuildSteppedValues(0, 100, DefaultInterval);
        private static readonly string[] DefaultPercentLabels = FormatLabels(DefaultPercentValues, " %");
        private static readonly int[] IntervalValues = BuildSteppedValues(MinInterval, MaxInterval, 1);
        private static readonly string[] IntervalLabels = FormatLabels(IntervalValues, string.Empty);
        private static readonly string[] EnterEscLabels = { "Entrée", "Échap" };
        private static readonly string[] DInputLabels = { "Bouton 14", "Bouton 15" };
        private static readonly string[] EmptyPlaceholder = { "—" };

        /// <summary>11 crans de vitesse (0 = lent / 12 s par tour, 10 = rapide / 1,2 s par tour).</summary>
        public static readonly string[] SpeedLabels =
        {
            "0 - Très lent", "1 - Lent", "2", "3", "4 - Normal",
            "5", "6", "7 - Rapide", "8", "9", "10 - Très rapide"
        };

        /// <summary>Indique si le mode propose une valeur réellement modifiable.</summary>
        public static bool IsModeImplemented(int arrowMode)
        {
            return arrowMode >= 0 && arrowMode <= 8;
        }

        /// <summary>
        /// Construit la Spec pour un arrowMode donné avec le pas par défaut (5).
        /// Signature conservée pour rétrocompatibilité.
        /// </summary>
        public static Spec Build(int arrowMode, int currentValue)
        {
            return Build(arrowMode, currentValue, DefaultInterval);
        }

        /// <summary>
        /// Construit la Spec pour un arrowMode donné en tenant compte d'intervalSet
        /// pour les modes Volume (2) et Luminosité (4).
        /// </summary>
        public static Spec Build(int arrowMode, int currentValue, int intervalSet)
        {
            int step = Clamp(intervalSet, MinInterval, MaxInterval);

            switch (arrowMode)
            {
                case 0: // App
                    return Make("Application", "Choisissez l'application active",
                        AppLabels, Clamp(currentValue, 0, AppLabels.Length - 1), false);

                case 1: // Anim LED
                    return Make("Animation des lumières", "Effet lumineux de l'anneau LED",
                        AnimLabels, Clamp(currentValue, 0, AnimLabels.Length - 1), false);

                case 2: // Volume (0..100, pas = intervalSet)
                {
                    int[] vals = (step == DefaultInterval) ? DefaultPercentValues : BuildSteppedValues(MinVolume, MaxVolume, step);
                    string[] labels = (step == DefaultInterval) ? DefaultPercentLabels : FormatLabels(vals, " %");
                    return Make("Volume", "Volume système (pas de " + step + ")",
                        labels, IndexOfNearestInt(vals, Clamp(currentValue, MinVolume, MaxVolume)), false);
                }

                case 3: // Delay (5..200 ms)
                    return Make("Réglage du délai", "Délai de la boucle matérielle (ms)",
                        DelayLabels, IndexOfNearestInt(DelayMs, currentValue < 0 ? DefaultDelayMs : currentValue), false);

                case 4: // Brightness (0..100, pas = intervalSet)
                {
                    int[] vals = (step == DefaultInterval) ? DefaultPercentValues : BuildSteppedValues(MinBrightness, MaxBrightness, step);
                    string[] labels = (step == DefaultInterval) ? DefaultPercentLabels : FormatLabels(vals, " %");
                    return Make("Luminosité", "Luminosité des LED (pas de " + step + ")",
                        labels, IndexOfNearestInt(vals, Clamp(currentValue, MinBrightness, MaxBrightness)), false);
                }

                case 5: // Anim Speed — pilote la vitesse de rotation de l'anneau vectoriel
                    return Make("Vitesse d'animation", "Vitesse de rotation de l'anneau lumineux",
                        SpeedLabels, Clamp(currentValue, 0, SpeedLabels.Length - 1), false);

                case 6: // Enter / Escape (aligné sur WaccaCircle.cs : 0 = Enter.ahk, 1 = Escape.ahk)
                    return Make("Entrée / Échap", "Touche envoyée par l'action rapide",
                        EnterEscLabels, Clamp(currentValue, 0, 1), false);

                case 7: // DInput 14 / 15
                    return Make("DInput 14 / 15", "Boutons de la manette virtuelle vJoy",
                        DInputLabels, Clamp(currentValue, 0, 1), false);

                case 8: // Interval Set (1..20)
                    return Make("Pas d'incrément", "Multiplie le pas volume / délai / luminosité",
                        IntervalLabels, IndexOfNearestInt(IntervalValues, Clamp(currentValue, MinInterval, MaxInterval)), false);

                default:
                    return Make("Réglage", "Mode inconnu", EmptyPlaceholder, 0, true);
            }
        }

        /// <summary>
        /// Convertit l'indice choisi dans la roue en valeur métier réelle avec le pas par défaut (5).
        /// Signature conservée pour rétrocompatibilité.
        /// </summary>
        public static int Apply(int arrowMode, int chosenIndex)
        {
            return Apply(arrowMode, chosenIndex, DefaultInterval);
        }

        /// <summary>
        /// Convertit l'indice choisi en valeur métier réelle bornée (aucun dépassement possible),
        /// en respectant intervalSet pour les modes Volume (2) et Luminosité (4).
        /// </summary>
        public static int Apply(int arrowMode, int chosenIndex, int intervalSet)
        {
            int step = Clamp(intervalSet, MinInterval, MaxInterval);

            switch (arrowMode)
            {
                case 0: // app index
                    return Clamp(chosenIndex, 0, AppLabels.Length - 1);

                case 1: // animIndex
                    return Clamp(chosenIndex, 0, AnimLabels.Length - 1);

                case 2: // volume 0..100
                {
                    int[] vals = (step == DefaultInterval) ? DefaultPercentValues : BuildSteppedValues(MinVolume, MaxVolume, step);
                    return vals[Clamp(chosenIndex, 0, vals.Length - 1)];
                }

                case 3: // LAG_DELAY ms
                    return DelayMs[Clamp(chosenIndex, 0, DelayMs.Length - 1)];

                case 4: // brightness 0..100
                {
                    int[] vals = (step == DefaultInterval) ? DefaultPercentValues : BuildSteppedValues(MinBrightness, MaxBrightness, step);
                    return vals[Clamp(chosenIndex, 0, vals.Length - 1)];
                }

                case 5: // vitesse d'animation : indice 0..10
                    return Clamp(chosenIndex, 0, SpeedLabels.Length - 1);

                case 6: // 0 = Enter, 1 = Escape
                    return Clamp(chosenIndex, 0, 1);

                case 7: // 0 = btn14, 1 = btn15
                    return Clamp(chosenIndex, 0, 1);

                case 8: // intervalSet 1..20
                    return IntervalValues[Clamp(chosenIndex, 0, IntervalValues.Length - 1)];

                default:
                    return 0;
            }
        }

        /// <summary>Retourne une valeur par défaut cohérente pour un arrowMode.</summary>
        public static int GetDefaultValue(int arrowMode)
        {
            switch (arrowMode)
            {
                case 0: return 0;               // WaccaCircleLauncher
                case 1: return 0;               // Static
                case 2: return 100;             // Volume 100 %
                case 3: return DefaultDelayMs;  // 10 ms
                case 4: return 100;             // Luminosité 100 %
                case 6: return 0;               // Entrée
                case 7: return 0;               // Bouton 14
                case 8: return DefaultInterval; // Pas de 5
                default: return 0;
            }
        }

        // ---- helpers internes ----

        private static Spec Make(string title, string desc, IList<string> items, int sel, bool isReadOnly)
        {
            return new Spec
            {
                Title = title,
                Description = desc,
                Items = new List<string>(items),
                SelectedIndex = sel,
                IsReadOnly = isReadOnly
            };
        }

        private static int[] BuildSteppedValues(int lo, int hi, int step)
        {
            if (step < 1) step = 1;
            if (hi < lo) return new[] { lo };

            var list = new List<int>(((hi - lo) / step) + 2);
            for (int v = lo; v <= hi; v += step)
                list.Add(v);

            // Garantit que la borne haute (ex: 100) est toujours présente même si step ne divise pas (hi - lo)
            if (list.Count == 0 || list[list.Count - 1] != hi)
                list.Add(hi);

            return list.ToArray();
        }

        private static string[] FormatLabels(int[] values, string suffix)
        {
            var labels = new string[values.Length];
            for (int i = 0; i < values.Length; i++)
                labels[i] = string.IsNullOrEmpty(suffix) ? values[i].ToString() : (values[i] + suffix);
            return labels;
        }

        private static int IndexOfNearestInt(int[] vals, int value)
        {
            if (vals == null || vals.Length == 0) return 0;
            int best = 0;
            int bestDiff = int.MaxValue;
            for (int i = 0; i < vals.Length; i++)
            {
                int diff = Math.Abs(vals[i] - value);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    best = i;
                    if (diff == 0) break;
                }
            }
            return best;
        }

        private static int Clamp(int v, int lo, int hi)
        {
            return v < lo ? lo : (v > hi ? hi : v);
        }
    }
}
