using LilyConsole;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;

namespace WaccaCircle
{
    public class WaccaColor
    {
        public double H { get; set; } // Hue: 0-360 degrees
        public double S { get; set; } // Saturation: 0-1
        public double V { get; set; } // Value: 0-1

        public WaccaColor()
        {
        }

        public WaccaColor(double h, double s, double v)
        {
            H = h;
            S = s;
            V = v;
        }

        /// <summary>
        /// Converts the HSV WaccaColor to an RGB byte array [R, G, B] (0-255).
        /// </summary>
        public byte[] ToRGB()
        {
            return HsvToRgb(H, S, V);
        }

        /// <summary>
        /// Converts an HSV color directly to [R, G, B] bytes (0-255) without allocating a WaccaColor instance.
        /// </summary>
        public static byte[] HsvToRgb(double h, double s, double v)
        {
            double hNorm = double.IsNaN(h) || double.IsInfinity(h) ? 0.0 : ((h % 360.0) + 360.0) % 360.0;
            double sNorm = Clamp01(s);
            double vNorm = Clamp01(v);

            double r = 0, g = 0, b = 0;

            if (sNorm == 0.0) // Achromatic (gray)
            {
                r = g = b = vNorm;
            }
            else
            {
                double sector = hNorm / 60.0;
                double floored = Math.Floor(sector);
                int sectorIndex = ((int)floored) % 6;
                double fractionalPart = sector - floored;

                double p = vNorm * (1.0 - sNorm);
                double q = vNorm * (1.0 - sNorm * fractionalPart);
                double t = vNorm * (1.0 - sNorm * (1.0 - fractionalPart));

                switch (sectorIndex)
                {
                    case 0:
                        r = vNorm; g = t; b = p;
                        break;
                    case 1:
                        r = q; g = vNorm; b = p;
                        break;
                    case 2:
                        r = p; g = vNorm; b = t;
                        break;
                    case 3:
                        r = p; g = q; b = vNorm;
                        break;
                    case 4:
                        r = t; g = p; b = vNorm;
                        break;
                    case 5:
                        r = vNorm; g = p; b = q;
                        break;
                }
            }

            return new byte[] { ToByte(r * 255.0), ToByte(g * 255.0), ToByte(b * 255.0) };
        }

        private static double Clamp01(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0.0) return 0.0;
            if (value > 1.0) return 1.0;
            return value;
        }

        private static byte ToByte(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0.0) return 0;
            if (value >= 255.0) return 255;
            return (byte)Math.Round(value);
        }

        public override string ToString()
        {
            var rgbBytes = ToRGB();
            return $"HSV({H}, {S}, {V}) -> R: {rgbBytes[0]}, G: {rgbBytes[1]}, B: {rgbBytes[2]}";
        }
    }

    public class WaccaColorData
    {
        public sbyte animIndex { get; set; }
        public double animBreatheSpeedStepBetween0And1 { get; set; }
        public double animWaccaColorSpeedStepBetween0And360 { get; set; }
        public double animWaccaColorJumpStepBetween0And360 { get; set; }
        public uint animWaccaColorJumpDelayCount { get; set; }
        public byte animWaccaColorWaccaSpeedBetween0And60 { get; set; }
        public WaccaColor WaccaColor1 { get; set; }
        public WaccaColor WaccaColor2 { get; set; }
        public WaccaColor WaccaColor3 { get; set; }
        public WaccaColor WaccaColor4 { get; set; }
        public WaccaColor WaccaColor5 { get; set; }
        public WaccaColor WaccaColor6 { get; set; }
        public WaccaColor WaccaColor7 { get; set; }
        public WaccaColor WaccaColor8 { get; set; }
        public WaccaColor WaccaColor9 { get; set; }
        public WaccaColor WaccaColor10 { get; set; }
        public WaccaColor WaccaColor11 { get; set; }
        public WaccaColor WaccaColor12 { get; set; }
        public WaccaColor WaccaColor13 { get; set; }
        public WaccaColor WaccaColor14 { get; set; }
        public WaccaColor WaccaColor15 { get; set; }
        public WaccaColor WaccaColor16 { get; set; }
        public WaccaColor WaccaColor17 { get; set; }
        public WaccaColor WaccaColor18 { get; set; }
        public WaccaColor WaccaColor19 { get; set; }
        public WaccaColor WaccaColor20 { get; set; }
        public WaccaColor WaccaColor21 { get; set; }
        public WaccaColor WaccaColor22 { get; set; }
        public WaccaColor WaccaColor23 { get; set; }
        public WaccaColor WaccaColor24 { get; set; }
        public WaccaColor ArrowUp { get; set; }
        public WaccaColor ArrowRight { get; set; }
        public WaccaColor ArrowDown { get; set; }
        public WaccaColor ArrowLeft { get; set; }
        public WaccaColor LoveLiveBack12 { get; set; }
        public WaccaColor LoveLiveCoin0 { get; set; }
        public WaccaColor LoveLive1Left { get; set; }
        public WaccaColor LoveLive2 { get; set; }
        public WaccaColor LoveLive3 { get; set; }
        public WaccaColor LoveLive4 { get; set; }
        public WaccaColor LoveLive5Bottom { get; set; }
        public WaccaColor LoveLive6 { get; set; }
        public WaccaColor LoveLive7 { get; set; }
        public WaccaColor LoveLive8 { get; set; }
        public WaccaColor LoveLive9Right { get; set; }
        public WaccaColor LoveLiveStart10 { get; set; }
        public WaccaColor LoveLiveP11 { get; set; }
        public WaccaColor OuterCircleWaccaColor { get; set; }
        public WaccaColor SDVXouterL { get; set; }
        public WaccaColor SDVXouterR { get; set; }
        public WaccaColor SDVX1 { get; set; }
        public WaccaColor SDVX2 { get; set; }
        public WaccaColor SDVX3 { get; set; }
        public WaccaColor SDVX4rightFX { get; set; }
        public WaccaColor SDVX5rightLane { get; set; }
        public WaccaColor SDVX6middleRightLane { get; set; }
        public WaccaColor SDVX7middleLeftLane { get; set; }
        public WaccaColor SDVX8leftLane { get; set; }
        public WaccaColor SDVX9leftFX { get; set; }
        public WaccaColor SDVX10 { get; set; }
        public WaccaColor SDVX11 { get; set; }
        public WaccaColor SDVX12 { get; set; }
        public WaccaColor SDVX13top { get; set; }
        public WaccaColor Osu1topRight { get; set; }
        public WaccaColor Osu2 { get; set; }
        public WaccaColor Osu3 { get; set; }
        public WaccaColor Osu4BottomRight { get; set; }
        public WaccaColor Osu5BottomLeft { get; set; }
        public WaccaColor Osu6 { get; set; }
        public WaccaColor Osu7 { get; set; }
        public WaccaColor Osu8topLeft { get; set; }
        public WaccaColor MouseUp { get; set; }
        public WaccaColor MouseDown { get; set; }
        public WaccaColor MouseLeft { get; set; }
        public WaccaColor MouseRight { get; set; }
        public WaccaColor MouseOuter { get; set; }
        public WaccaColor TaikoOuterL { get; set; }
        public WaccaColor TaikoInnerL { get; set; }
        public WaccaColor TaikoInnerR { get; set; }
        public WaccaColor TaikoOuterR { get; set; }
        public WaccaColor rpgBack { get; set; }
        public WaccaColor rpgEnter { get; set; }
        public WaccaColor rpgMenu { get; set; }
        public WaccaColor rpgAttacc { get; set; }
        public WaccaColor rpgOuterUp { get; set; }
        public WaccaColor rpgOuterDown { get; set; }
        public WaccaColor rpgOuterLeft { get; set; }
        public WaccaColor rpgOuterRight { get; set; }
    }

    public static class WaccaColorStorage
    {
        private const string ConfigFileName = "WaccaCircleConfig.json";
        private static bool _isLoadingConfig = false;

        public static sbyte animIndex = 0;
        public static double animBreatheSpeedStepBetween0And1 = 0.05;
        public static double animWaccaColorSpeedStepBetween0And360 = 2.0;
        public static double animWaccaColorJumpStepBetween0And360 = 15.0;
        public static uint animWaccaColorJumpDelayCount = 50;
        public static byte animWaccaColorWaccaSpeedBetween0And60 = 1;

        public static readonly WaccaColor[] WaccaColorsHSV12 =
        {
            new WaccaColor(0, 1, 1),          // Red
            new WaccaColor(30, 0.8, 1),       // Orange
            new WaccaColor(60, 1, 1),         // Yellow
            new WaccaColor(90, 0.8, 1),       // Light Green
            new WaccaColor(82, 0.92, 0.74),   // Green
            new WaccaColor(319, 0.98, 0.95),  // Cyan-Green
            new WaccaColor(82, 0.92, 0.74),   // Cyan
            new WaccaColor(210, 0.8, 1),      // Blue-Cyan
            new WaccaColor(240, 1, 1),        // Blue
            new WaccaColor(270, 0.8, 1),      // Purple
            new WaccaColor(300, 1, 1),        // Magenta
            new WaccaColor(330, 0.8, 1),      // Pink
        };

        public static readonly WaccaColor[] ArrayHSV12 =
        {
            new WaccaColor(90, 0.8, 1),       // Light Green
            new WaccaColor(120, 1, 1),        // Green
            new WaccaColor(150, 0.5, 1),      // Cyan-Green
            new WaccaColor(180, 1, 1),        // Cyan
            new WaccaColor(210, 0.5, 1),      // Blue-Cyan
            new WaccaColor(240, 1, 1),        // Blue
            new WaccaColor(270, 1, 1),        // Purple
            new WaccaColor(300, 0.6, 1),      // Magenta
            new WaccaColor(330, 1, 1),        // Pink
            new WaccaColor(0, 1, 1),          // Red
            new WaccaColor(30, 0.8, 1),       // Orange
            new WaccaColor(60, 1, 1),         // Yellow
        };

        public static readonly WaccaColor[] ArrowsHSV =
        {
            new WaccaColor(0, 1, 1),          // Red
            new WaccaColor(240, 1, 1),        // Blue
            new WaccaColor(120, 1, 1),        // Green
            new WaccaColor(60, 1, 1),         // Yellow
        };

        public static readonly WaccaColor[] LoveLiveWaccaColorsHSV =
        {
            new WaccaColor(60, 1, 1),         // Yellow coin
            new WaccaColor(30, 1, 1),         // Orange
            new WaccaColor(330, 1, 1),        // Pink
            new WaccaColor(30, 1, 1),         // Orange
            new WaccaColor(330, 1, 1),        // Pink
            new WaccaColor(30, 1, 1),         // Orange
            new WaccaColor(330, 1, 1),        // Pink
            new WaccaColor(30, 1, 1),         // Orange
            new WaccaColor(330, 1, 1),        // Pink
            new WaccaColor(30, 1, 1),         // Orange
            new WaccaColor(190, 1, 1),        // Cyan start
            new WaccaColor(270, 0.8, 1),      // Purple P
            new WaccaColor(350, 0.8, 1),      // Red Back
        };

        public static WaccaColor outer = new WaccaColor(0, 0, 1);

        public static WaccaColor SDVXouterL = new WaccaColor(200, 0.8, 1); // Blue
        public static WaccaColor SDVXouterR = new WaccaColor(330, 1, 1);   // Pink

        public static readonly WaccaColor[] SDVXWaccaColorsHSV =
        {
            new WaccaColor(0, 1, 1),          // Red
            new WaccaColor(60, 1, 1),         // Yellow
            new WaccaColor(120, 1, 1),        // Green
            new WaccaColor(30, 1, 1),         // Orange
            new WaccaColor(0, 0, 0.8),        // White
            new WaccaColor(0, 0, 0.6),        // Light Grey
            new WaccaColor(0, 0, 0.4),        // Dark Grey
            new WaccaColor(0, 0, 0.8),        // White
            new WaccaColor(30, 1, 1),         // Orange
            new WaccaColor(120, 1, 1),        // Green
            new WaccaColor(60, 1, 1),         // Yellow
            new WaccaColor(0, 1, 1),          // Red
            new WaccaColor(320, 1, 1),        // Pink
        };

        public static readonly WaccaColor[] OsuWaccaColorsHSV =
        {
            new WaccaColor(0, 1, 1),          // Red
            new WaccaColor(50, 1, 1),         // Orange
            new WaccaColor(80, 1, 1),         // Yellow
            new WaccaColor(120, 1, 1),        // Green
            new WaccaColor(180, 1, 1),        // Cyan
            new WaccaColor(265, 1, 1),        // Purple
            new WaccaColor(300, 1, 1),        // Magenta
            new WaccaColor(330, 1, 1),        // Pink
        };

        public static WaccaColor[] mouseHSV =
        {
            new WaccaColor(0, 1, 1),          // Up
            new WaccaColor(60, 1, 1),         // Right
            new WaccaColor(120, 1, 1),        // Down
            new WaccaColor(240, 1, 1),        // Left
            new WaccaColor(0, 0, 1),          // Outer
        };

        public static readonly WaccaColor[] TaikoWaccaColorsHSV =
        {
            new WaccaColor(0, 1, 1),          // Red Outer
            new WaccaColor(230, 1, 1),        // Blue
            new WaccaColor(60, 1, 1),         // Yellow
            new WaccaColor(195, 1, 1),        // Cyan
        };

        public static readonly WaccaColor[] RPGWaccaColorsHSV =
        {
            new WaccaColor(),                 // Unused
            new WaccaColor(0, 1, 1),          // back
            new WaccaColor(50, 1, 1),         // enter
            new WaccaColor(),                 // Unused
            new WaccaColor(270, 1, 1),        // Menu
            new WaccaColor(),                 // Unused
            new WaccaColor(),                 // Unused
            new WaccaColor(175, 1, 1),        // Attacc
            new WaccaColor(0, 0, 1),          // Up
            new WaccaColor(0, 0, 1),          // Down
            new WaccaColor(0, 0, 0.7),        // Left
            new WaccaColor(0, 0, 0.7),        // Right
        };

        public static void SaveAllWaccaColors()
        {
            WaccaColorData data = new WaccaColorData
            {
                animBreatheSpeedStepBetween0And1 = animBreatheSpeedStepBetween0And1,
                animWaccaColorJumpDelayCount = animWaccaColorJumpDelayCount,
                animWaccaColorJumpStepBetween0And360 = animWaccaColorJumpStepBetween0And360,
                animWaccaColorSpeedStepBetween0And360 = animWaccaColorSpeedStepBetween0And360,
                animWaccaColorWaccaSpeedBetween0And60 = animWaccaColorWaccaSpeedBetween0And60,
                animIndex = animIndex,
                WaccaColor1 = WaccaColorsHSV12[0] ?? new WaccaColor(0, 1, 1),
                WaccaColor2 = WaccaColorsHSV12[1] ?? new WaccaColor(30, 0.8, 1),
                WaccaColor3 = WaccaColorsHSV12[2] ?? new WaccaColor(60, 1, 1),
                WaccaColor4 = WaccaColorsHSV12[3] ?? new WaccaColor(90, 0.8, 1),
                WaccaColor5 = WaccaColorsHSV12[4] ?? new WaccaColor(82, 0.92, 0.74),
                WaccaColor6 = WaccaColorsHSV12[5] ?? new WaccaColor(319, 0.98, 0.95),
                WaccaColor7 = WaccaColorsHSV12[6] ?? new WaccaColor(82, 0.92, 0.74),
                WaccaColor8 = WaccaColorsHSV12[7] ?? new WaccaColor(210, 0.8, 1),
                WaccaColor9 = WaccaColorsHSV12[8] ?? new WaccaColor(240, 1, 1),
                WaccaColor10 = WaccaColorsHSV12[9] ?? new WaccaColor(270, 0.8, 1),
                WaccaColor11 = WaccaColorsHSV12[10] ?? new WaccaColor(300, 1, 1),
                WaccaColor12 = WaccaColorsHSV12[11] ?? new WaccaColor(330, 0.8, 1),
                WaccaColor13 = ArrayHSV12[0] ?? new WaccaColor(90, 0.8, 1),
                WaccaColor14 = ArrayHSV12[1] ?? new WaccaColor(120, 1, 1),
                WaccaColor15 = ArrayHSV12[2] ?? new WaccaColor(150, 0.5, 1),
                WaccaColor16 = ArrayHSV12[3] ?? new WaccaColor(180, 1, 1),
                WaccaColor17 = ArrayHSV12[4] ?? new WaccaColor(210, 0.5, 1),
                WaccaColor18 = ArrayHSV12[5] ?? new WaccaColor(240, 1, 1),
                WaccaColor19 = ArrayHSV12[6] ?? new WaccaColor(270, 1, 1),
                WaccaColor20 = ArrayHSV12[7] ?? new WaccaColor(300, 0.6, 1),
                WaccaColor21 = ArrayHSV12[8] ?? new WaccaColor(330, 1, 1),
                WaccaColor22 = ArrayHSV12[9] ?? new WaccaColor(0, 1, 1),
                WaccaColor23 = ArrayHSV12[10] ?? new WaccaColor(30, 0.8, 1),
                WaccaColor24 = ArrayHSV12[11] ?? new WaccaColor(60, 1, 1),
                ArrowUp = ArrowsHSV[0] ?? new WaccaColor(0, 1, 1),
                ArrowRight = ArrowsHSV[1] ?? new WaccaColor(240, 1, 1),
                ArrowDown = ArrowsHSV[2] ?? new WaccaColor(120, 1, 1),
                ArrowLeft = ArrowsHSV[3] ?? new WaccaColor(60, 1, 1),
                LoveLiveBack12 = LoveLiveWaccaColorsHSV[12] ?? new WaccaColor(350, 0.8, 1),
                LoveLiveCoin0 = LoveLiveWaccaColorsHSV[0] ?? new WaccaColor(60, 1, 1),
                LoveLive1Left = LoveLiveWaccaColorsHSV[1] ?? new WaccaColor(30, 1, 1),
                LoveLive2 = LoveLiveWaccaColorsHSV[2] ?? new WaccaColor(330, 1, 1),
                LoveLive3 = LoveLiveWaccaColorsHSV[3] ?? new WaccaColor(30, 1, 1),
                LoveLive4 = LoveLiveWaccaColorsHSV[4] ?? new WaccaColor(330, 1, 1),
                LoveLive5Bottom = LoveLiveWaccaColorsHSV[5] ?? new WaccaColor(30, 1, 1),
                LoveLive6 = LoveLiveWaccaColorsHSV[6] ?? new WaccaColor(330, 1, 1),
                LoveLive7 = LoveLiveWaccaColorsHSV[7] ?? new WaccaColor(30, 1, 1),
                LoveLive8 = LoveLiveWaccaColorsHSV[8] ?? new WaccaColor(330, 1, 1),
                LoveLive9Right = LoveLiveWaccaColorsHSV[9] ?? new WaccaColor(30, 1, 1),
                LoveLiveStart10 = LoveLiveWaccaColorsHSV[10] ?? new WaccaColor(190, 1, 1),
                LoveLiveP11 = LoveLiveWaccaColorsHSV[11] ?? new WaccaColor(270, 0.8, 1),
                OuterCircleWaccaColor = outer ?? new WaccaColor(0, 0, 1),
                SDVXouterL = SDVXouterL ?? new WaccaColor(200, 0.8, 1),
                SDVXouterR = SDVXouterR ?? new WaccaColor(330, 1, 1),
                SDVX1 = SDVXWaccaColorsHSV[0] ?? new WaccaColor(0, 1, 1),
                SDVX2 = SDVXWaccaColorsHSV[1] ?? new WaccaColor(60, 1, 1),
                SDVX3 = SDVXWaccaColorsHSV[2] ?? new WaccaColor(120, 1, 1),
                SDVX4rightFX = SDVXWaccaColorsHSV[3] ?? new WaccaColor(30, 1, 1),
                SDVX5rightLane = SDVXWaccaColorsHSV[4] ?? new WaccaColor(0, 0, 0.8),
                SDVX6middleRightLane = SDVXWaccaColorsHSV[5] ?? new WaccaColor(0, 0, 0.6),
                SDVX7middleLeftLane = SDVXWaccaColorsHSV[6] ?? new WaccaColor(0, 0, 0.4),
                SDVX8leftLane = SDVXWaccaColorsHSV[7] ?? new WaccaColor(0, 0, 0.8),
                SDVX9leftFX = SDVXWaccaColorsHSV[8] ?? new WaccaColor(30, 1, 1),
                SDVX10 = SDVXWaccaColorsHSV[9] ?? new WaccaColor(120, 1, 1),
                SDVX11 = SDVXWaccaColorsHSV[10] ?? new WaccaColor(60, 1, 1),
                SDVX12 = SDVXWaccaColorsHSV[11] ?? new WaccaColor(0, 1, 1),
                SDVX13top = SDVXWaccaColorsHSV[12] ?? new WaccaColor(320, 1, 1),
                Osu1topRight = OsuWaccaColorsHSV[0] ?? new WaccaColor(0, 1, 1),
                Osu2 = OsuWaccaColorsHSV[1] ?? new WaccaColor(50, 1, 1),
                Osu3 = OsuWaccaColorsHSV[2] ?? new WaccaColor(80, 1, 1),
                Osu4BottomRight = OsuWaccaColorsHSV[3] ?? new WaccaColor(120, 1, 1),
                Osu5BottomLeft = OsuWaccaColorsHSV[4] ?? new WaccaColor(180, 1, 1),
                Osu6 = OsuWaccaColorsHSV[5] ?? new WaccaColor(265, 1, 1),
                Osu7 = OsuWaccaColorsHSV[6] ?? new WaccaColor(300, 1, 1),
                Osu8topLeft = OsuWaccaColorsHSV[7] ?? new WaccaColor(330, 1, 1),
                MouseUp = mouseHSV[0] ?? new WaccaColor(0, 1, 1),
                MouseRight = mouseHSV[1] ?? new WaccaColor(60, 1, 1),
                MouseDown = mouseHSV[2] ?? new WaccaColor(120, 1, 1),
                MouseLeft = mouseHSV[3] ?? new WaccaColor(240, 1, 1),
                MouseOuter = mouseHSV[4] ?? new WaccaColor(0, 0, 1),
                TaikoOuterL = TaikoWaccaColorsHSV[0] ?? new WaccaColor(0, 1, 1),
                TaikoOuterR = TaikoWaccaColorsHSV[1] ?? new WaccaColor(230, 1, 1),
                TaikoInnerL = TaikoWaccaColorsHSV[2] ?? new WaccaColor(60, 1, 1),
                TaikoInnerR = TaikoWaccaColorsHSV[3] ?? new WaccaColor(195, 1, 1),
                rpgBack = RPGWaccaColorsHSV[1] ?? new WaccaColor(0, 1, 1),
                rpgEnter = RPGWaccaColorsHSV[2] ?? new WaccaColor(50, 1, 1),
                rpgMenu = RPGWaccaColorsHSV[4] ?? new WaccaColor(270, 1, 1),
                rpgAttacc = RPGWaccaColorsHSV[7] ?? new WaccaColor(175, 1, 1),
                rpgOuterUp = RPGWaccaColorsHSV[8] ?? new WaccaColor(0, 0, 1),
                rpgOuterDown = RPGWaccaColorsHSV[9] ?? new WaccaColor(0, 0, 1),
                rpgOuterLeft = RPGWaccaColorsHSV[10] ?? new WaccaColor(0, 0, 0.7),
                rpgOuterRight = RPGWaccaColorsHSV[11] ?? new WaccaColor(0, 0, 0.7),
            };

            try
            {
                string json = JsonConvert.SerializeObject(data, Formatting.Indented);
                string tmpPath = ConfigFileName + ".tmp";
                File.WriteAllText(tmpPath, json);
                File.Copy(tmpPath, ConfigFileName, true);
                File.Delete(tmpPath);
            }
            catch (Exception e)
            {
                Console.WriteLine("Erreur sauvegarde " + ConfigFileName + " : " + e.Message);
            }
        }

        public static void LoadAllColors()
        {
            if (_isLoadingConfig) return;
            _isLoadingConfig = true;

            try
            {
                if (!File.Exists(ConfigFileName))
                {
                    Console.WriteLine(ConfigFileName + " not found!\nCreating config file...");
                    SaveAllWaccaColors();
                    return;
                }

                string json = File.ReadAllText(ConfigFileName);
                var data = JsonConvert.DeserializeObject<WaccaColorData>(json);
                if (data == null)
                {
                    Console.WriteLine(ConfigFileName + " vide ou invalide — régénération.");
                    SaveAllWaccaColors();
                    return;
                }

                animIndex = data.animIndex;
                animBreatheSpeedStepBetween0And1 = SafePositive(data.animBreatheSpeedStepBetween0And1, 0.05);
                animWaccaColorSpeedStepBetween0And360 = SafePositive(data.animWaccaColorSpeedStepBetween0And360, 2.0);
                animWaccaColorJumpStepBetween0And360 = SafePositive(data.animWaccaColorJumpStepBetween0And360, 15.0);
                animWaccaColorWaccaSpeedBetween0And60 = data.animWaccaColorWaccaSpeedBetween0And60;
                animWaccaColorJumpDelayCount = data.animWaccaColorJumpDelayCount;

                WaccaLightAnimation.SyncFromStorage();

                WaccaColorsHSV12[0] = data.WaccaColor1 ?? WaccaColorsHSV12[0];
                WaccaColorsHSV12[1] = data.WaccaColor2 ?? WaccaColorsHSV12[1];
                WaccaColorsHSV12[2] = data.WaccaColor3 ?? WaccaColorsHSV12[2];
                WaccaColorsHSV12[3] = data.WaccaColor4 ?? WaccaColorsHSV12[3];
                WaccaColorsHSV12[4] = data.WaccaColor5 ?? WaccaColorsHSV12[4];
                WaccaColorsHSV12[5] = data.WaccaColor6 ?? WaccaColorsHSV12[5];
                WaccaColorsHSV12[6] = data.WaccaColor7 ?? WaccaColorsHSV12[6];
                WaccaColorsHSV12[7] = data.WaccaColor8 ?? WaccaColorsHSV12[7];
                WaccaColorsHSV12[8] = data.WaccaColor9 ?? WaccaColorsHSV12[8];
                WaccaColorsHSV12[9] = data.WaccaColor10 ?? WaccaColorsHSV12[9];
                WaccaColorsHSV12[10] = data.WaccaColor11 ?? WaccaColorsHSV12[10];
                WaccaColorsHSV12[11] = data.WaccaColor12 ?? WaccaColorsHSV12[11];
                ArrayHSV12[0] = data.WaccaColor13 ?? ArrayHSV12[0];
                ArrayHSV12[1] = data.WaccaColor14 ?? ArrayHSV12[1];
                ArrayHSV12[2] = data.WaccaColor15 ?? ArrayHSV12[2];
                ArrayHSV12[3] = data.WaccaColor16 ?? ArrayHSV12[3];
                ArrayHSV12[4] = data.WaccaColor17 ?? ArrayHSV12[4];
                ArrayHSV12[5] = data.WaccaColor18 ?? ArrayHSV12[5];
                ArrayHSV12[6] = data.WaccaColor19 ?? ArrayHSV12[6];
                ArrayHSV12[7] = data.WaccaColor20 ?? ArrayHSV12[7];
                ArrayHSV12[8] = data.WaccaColor21 ?? ArrayHSV12[8];
                ArrayHSV12[9] = data.WaccaColor22 ?? ArrayHSV12[9];
                ArrayHSV12[10] = data.WaccaColor23 ?? ArrayHSV12[10];
                ArrayHSV12[11] = data.WaccaColor24 ?? ArrayHSV12[11];
                ArrowsHSV[0] = data.ArrowUp ?? ArrowsHSV[0];
                ArrowsHSV[1] = data.ArrowRight ?? ArrowsHSV[1];
                ArrowsHSV[2] = data.ArrowDown ?? ArrowsHSV[2];
                ArrowsHSV[3] = data.ArrowLeft ?? ArrowsHSV[3];
                LoveLiveWaccaColorsHSV[12] = data.LoveLiveBack12 ?? LoveLiveWaccaColorsHSV[12];
                LoveLiveWaccaColorsHSV[0] = data.LoveLiveCoin0 ?? LoveLiveWaccaColorsHSV[0];
                LoveLiveWaccaColorsHSV[1] = data.LoveLive1Left ?? LoveLiveWaccaColorsHSV[1];
                LoveLiveWaccaColorsHSV[2] = data.LoveLive2 ?? LoveLiveWaccaColorsHSV[2];
                LoveLiveWaccaColorsHSV[3] = data.LoveLive3 ?? LoveLiveWaccaColorsHSV[3];
                LoveLiveWaccaColorsHSV[4] = data.LoveLive4 ?? LoveLiveWaccaColorsHSV[4];
                LoveLiveWaccaColorsHSV[5] = data.LoveLive5Bottom ?? LoveLiveWaccaColorsHSV[5];
                LoveLiveWaccaColorsHSV[6] = data.LoveLive6 ?? LoveLiveWaccaColorsHSV[6];
                LoveLiveWaccaColorsHSV[7] = data.LoveLive7 ?? LoveLiveWaccaColorsHSV[7];
                LoveLiveWaccaColorsHSV[8] = data.LoveLive8 ?? LoveLiveWaccaColorsHSV[8];
                LoveLiveWaccaColorsHSV[9] = data.LoveLive9Right ?? LoveLiveWaccaColorsHSV[9];
                LoveLiveWaccaColorsHSV[10] = data.LoveLiveStart10 ?? LoveLiveWaccaColorsHSV[10];
                LoveLiveWaccaColorsHSV[11] = data.LoveLiveP11 ?? LoveLiveWaccaColorsHSV[11];
                outer = data.OuterCircleWaccaColor ?? outer;
                SDVXouterL = data.SDVXouterL ?? SDVXouterL;
                SDVXouterR = data.SDVXouterR ?? SDVXouterR;
                SDVXWaccaColorsHSV[0] = data.SDVX1 ?? SDVXWaccaColorsHSV[0];
                SDVXWaccaColorsHSV[1] = data.SDVX2 ?? SDVXWaccaColorsHSV[1];
                SDVXWaccaColorsHSV[2] = data.SDVX3 ?? SDVXWaccaColorsHSV[2];
                SDVXWaccaColorsHSV[3] = data.SDVX4rightFX ?? SDVXWaccaColorsHSV[3];
                SDVXWaccaColorsHSV[4] = data.SDVX5rightLane ?? SDVXWaccaColorsHSV[4];
                SDVXWaccaColorsHSV[5] = data.SDVX6middleRightLane ?? SDVXWaccaColorsHSV[5];
                SDVXWaccaColorsHSV[6] = data.SDVX7middleLeftLane ?? SDVXWaccaColorsHSV[6];
                SDVXWaccaColorsHSV[7] = data.SDVX8leftLane ?? SDVXWaccaColorsHSV[7];
                SDVXWaccaColorsHSV[8] = data.SDVX9leftFX ?? SDVXWaccaColorsHSV[8];
                SDVXWaccaColorsHSV[9] = data.SDVX10 ?? SDVXWaccaColorsHSV[9];
                SDVXWaccaColorsHSV[10] = data.SDVX11 ?? SDVXWaccaColorsHSV[10];
                SDVXWaccaColorsHSV[11] = data.SDVX12 ?? SDVXWaccaColorsHSV[11];
                SDVXWaccaColorsHSV[12] = data.SDVX13top ?? SDVXWaccaColorsHSV[12];
                OsuWaccaColorsHSV[0] = data.Osu1topRight ?? OsuWaccaColorsHSV[0];
                OsuWaccaColorsHSV[1] = data.Osu2 ?? OsuWaccaColorsHSV[1];
                OsuWaccaColorsHSV[2] = data.Osu3 ?? OsuWaccaColorsHSV[2];
                OsuWaccaColorsHSV[3] = data.Osu4BottomRight ?? OsuWaccaColorsHSV[3];
                OsuWaccaColorsHSV[4] = data.Osu5BottomLeft ?? OsuWaccaColorsHSV[4];
                OsuWaccaColorsHSV[5] = data.Osu6 ?? OsuWaccaColorsHSV[5];
                OsuWaccaColorsHSV[6] = data.Osu7 ?? OsuWaccaColorsHSV[6];
                OsuWaccaColorsHSV[7] = data.Osu8topLeft ?? OsuWaccaColorsHSV[7];
                mouseHSV[0] = data.MouseUp ?? mouseHSV[0];
                mouseHSV[1] = data.MouseRight ?? mouseHSV[1];
                mouseHSV[2] = data.MouseDown ?? mouseHSV[2];
                mouseHSV[3] = data.MouseLeft ?? mouseHSV[3];
                mouseHSV[4] = data.MouseOuter ?? mouseHSV[4];
                TaikoWaccaColorsHSV[0] = data.TaikoOuterL ?? TaikoWaccaColorsHSV[0];
                TaikoWaccaColorsHSV[1] = data.TaikoOuterR ?? TaikoWaccaColorsHSV[1];
                TaikoWaccaColorsHSV[2] = data.TaikoInnerL ?? TaikoWaccaColorsHSV[2];
                TaikoWaccaColorsHSV[3] = data.TaikoInnerR ?? TaikoWaccaColorsHSV[3];
                RPGWaccaColorsHSV[1] = data.rpgBack ?? RPGWaccaColorsHSV[1];
                RPGWaccaColorsHSV[2] = data.rpgEnter ?? RPGWaccaColorsHSV[2];
                RPGWaccaColorsHSV[4] = data.rpgMenu ?? RPGWaccaColorsHSV[4];
                RPGWaccaColorsHSV[7] = data.rpgAttacc ?? RPGWaccaColorsHSV[7];
                RPGWaccaColorsHSV[8] = data.rpgOuterUp ?? RPGWaccaColorsHSV[8];
                RPGWaccaColorsHSV[9] = data.rpgOuterDown ?? RPGWaccaColorsHSV[9];
                RPGWaccaColorsHSV[10] = data.rpgOuterLeft ?? RPGWaccaColorsHSV[10];
                RPGWaccaColorsHSV[11] = data.rpgOuterRight ?? RPGWaccaColorsHSV[11];

                WaccaTable.UpdateMyAnimBasedOnList(false);
                Console.WriteLine("Loaded " + ConfigFileName + "!");
                Console.WriteLine(animBreatheSpeedStepBetween0And1);
            }
            catch (Exception e)
            {
                Console.WriteLine("Échec lecture " + ConfigFileName + " : " + e.Message);
                SaveAllWaccaColors();
            }
            finally
            {
                _isLoadingConfig = false;
            }
        }

        private static double SafePositive(double value, double fallback)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) return fallback;
            return Math.Abs(value);
        }
    }

    public static class WaccaLightAnimation
    {
        private static double v = 1.0;
        private static double sine = 0.0;
        private static double h = 0.0;
        private static uint f2 = 0;
        private static bool dimmer = true;

        public static double step = WaccaColorStorage.animBreatheSpeedStepBetween0And1;
        public static double WaccaColorStep = WaccaColorStorage.animWaccaColorSpeedStepBetween0And360;
        private static double jumpStep = WaccaColorStorage.animWaccaColorJumpStepBetween0And360;
        public static uint jumpDelay = WaccaColorStorage.animWaccaColorJumpDelayCount;

        public static double V() { return v; }
        public static double H() { return h; }

        public static void SyncFromStorage()
        {
            step = WaccaColorStorage.animBreatheSpeedStepBetween0And1;
            WaccaColorStep = WaccaColorStorage.animWaccaColorSpeedStepBetween0And360;
            jumpStep = WaccaColorStorage.animWaccaColorJumpStepBetween0And360;
            jumpDelay = WaccaColorStorage.animWaccaColorJumpDelayCount;
        }

        public static void ResetBrightness()
        {
            v = 1.0;
            dimmer = true;
            f2 = 0;
        }

        private static double WrapHue(double hue)
        {
            return ((hue % 360.0) + 360.0) % 360.0;
        }

        public static double HSVbreathe()
        {
            if (v <= 0.0)
            {
                if (f2 > 10)
                {
                    f2 = 0;
                    v += step;
                    dimmer = false;
                }
                f2++;
            }
            else if (v >= 1.0)
            {
                if (f2 > 10)
                {
                    f2 = 0;
                    v -= step;
                    dimmer = true;
                }
                f2++;
            }
            else
            {
                v += dimmer ? -step : step;
            }

            if (v < 0.0) v = 0.0;
            else if (v > 1.0) v = 1.0;
            return v;
        }

        public static double HSVmid()
        {
            if (v < 0.25) v = 0.25;
            else if (v > 0.75) v = 0.75;

            if (v <= 0.25)
            {
                if (f2 > 10)
                {
                    f2 = 0;
                    v += step;
                    dimmer = false;
                }
                f2++;
            }
            else if (v >= 0.75)
            {
                if (f2 > 10)
                {
                    f2 = 0;
                    v -= step;
                    dimmer = true;
                }
                f2++;
            }
            else
            {
                v += dimmer ? -step : step;
            }

            if (v < 0.25) v = 0.25;
            else if (v > 0.75) v = 0.75;
            return v;
        }

        public static double HSVsine()
        {
            sine += step;
            if (sine >= Math.PI * 2.0) sine %= (Math.PI * 2.0);
            v = (Math.Sin(sine) + 1.0) / 2.0; // shift between 0 and 1
            return v;
        }

        public static double HSVsineMid()
        {
            sine += step;
            if (sine >= Math.PI * 2.0) sine %= (Math.PI * 2.0);
            v = (Math.Sin(sine) + 2.0) / 4.0; // shift between 0.25 and 0.75
            return v;
        }

        public static double HSVWaccaColorJump()
        {
            if (f2 > jumpDelay)
            {
                f2 = 0;
                h = WrapHue(h + jumpStep);
            }
            f2++;
            return h;
        }

        public static double HSVWaccaColorJumpReverse()
        {
            if (f2 > jumpDelay)
            {
                f2 = 0;
                h = WrapHue(h - jumpStep);
            }
            f2++;
            return h;
        }

        public static double HSVWaccaColorCycle()
        {
            h = WrapHue(h + WaccaColorStep);
            return h;
        }

        public static double HSVWaccaColorCycleReverse()
        {
            h = WrapHue(h - WaccaColorStep);
            return h;
        }

        public static double HSVWaccaColorAdd6()
        {
            h = WrapHue(h + 6.0);
            return h;
        }

        public static double HSVWaccaColorSub6()
        {
            h = WrapHue(h - 6.0);
            return h;
        }

        public static double Static()
        {
            return v;
        }

        public static double Freeze()
        {
            return h;
        }

        public static double Off()
        {
            v = 0.0;
            return 0.0;
        }
    }

    public static class WaccaTable
    {
        public static LightLayer layer0 = new LightLayer();
        private static readonly List<Func<double>> MyAnimList = new List<Func<double>>();
        private static Func<double> anim = WaccaLightAnimation.Static;
        private static readonly long axis_max = 32767;
        private static byte _lastActiveMode = 0;
        private static byte _previousColorAnim = 0;

        /* Tutorial: how to add a new animation:
         * add your func to MyAnimList below
         * add a text entry to waccaCircleText (and WaccaMenuData.AnimLabels)
         * change animMap -- depending on what HSV component you're changing
         * feel free to add a new axes ref inside WaccaTable, or a custom animation */
        public static byte color_anim = 0;

        public static void Initialize()
        {
            MyAnimList.Clear();
            MyAnimList.Add(WaccaLightAnimation.Static);                   // 0
            MyAnimList.Add(WaccaLightAnimation.HSVbreathe);               // 1
            MyAnimList.Add(WaccaLightAnimation.HSVmid);                   // 2
            MyAnimList.Add(WaccaLightAnimation.HSVsineMid);               // 3
            MyAnimList.Add(WaccaLightAnimation.HSVsine);                  // 4
            MyAnimList.Add(WaccaLightAnimation.HSVWaccaColorJump);        // 5
            MyAnimList.Add(WaccaLightAnimation.HSVWaccaColorJumpReverse); // 6
            MyAnimList.Add(WaccaLightAnimation.HSVWaccaColorCycle);       // 7
            MyAnimList.Add(WaccaLightAnimation.HSVWaccaColorCycleReverse);// 8
            MyAnimList.Add(WaccaLightAnimation.Freeze);                   // 9
            // ========== FULL CIRCLE COLOR START ===========
            MyAnimList.Add(WaccaLightAnimation.HSVWaccaColorJump);        // 10
            MyAnimList.Add(WaccaLightAnimation.HSVWaccaColorJumpReverse); // 11
            MyAnimList.Add(WaccaLightAnimation.HSVWaccaColorCycle);       // 12
            MyAnimList.Add(WaccaLightAnimation.HSVWaccaColorCycleReverse);// 13
            MyAnimList.Add(WaccaLightAnimation.HSVWaccaColorAdd6);        // 14
            MyAnimList.Add(WaccaLightAnimation.HSVWaccaColorSub6);        // 15
            // ========== FULL CIRCLE COLOR END ===========
            MyAnimList.Add(WaccaLightAnimation.Off);                      // 16
        }

        // Aligné sur WaccaMenuData.AnimLabels (indices 0..16 ; l'indice 17 "Custom" n'est pas accessible par défilement normal)
        static readonly string[] waccaCircleText =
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
            "Off",
            "Custom"
        };

        static readonly byte[] animMap = new byte[]
        {
            0, 0, 0, 0, 0,   // 0–4   → brightness
            1, 1, 1, 1,      // 5–8   → hue (localized)
            2,               // 9     → freeze
            3, 3, 3, 3,      // 10–13 → hue (full circle)
            4, 4,            // 14–15 → Wacca / Reverse Wacca
            5,               // 16    → off
            6                // 17    → reset
        };

        public static void UpdateMyAnimBasedOnList(bool display_name = true)
        {
            if (MyAnimList.Count == 0)
            {
                Initialize();
            }

            if (WaccaColorStorage.animIndex < 0)
            {
                WaccaColorStorage.animIndex = (sbyte)(MyAnimList.Count - 1);
            }
            if (WaccaColorStorage.animIndex >= MyAnimList.Count)
            {
                WaccaColorStorage.animIndex = 0;
            }

            anim = MyAnimList[WaccaColorStorage.animIndex];

            if (File.Exists(WaccaCircle.exe_title) && display_name)
            {
                WaccaCircle.RunExternalCommand(WaccaCircle.exe_title, waccaCircleText[WaccaColorStorage.animIndex]);
            }
            Console.WriteLine("Changing animation");

            _previousColorAnim = color_anim;
            color_anim = animMap[WaccaColorStorage.animIndex];

            if (color_anim == 0 && _previousColorAnim == 5)
            {
                WaccaLightAnimation.ResetBrightness();
            }
            if (color_anim == 0 || color_anim == 1 || color_anim == 3)
            {
                _lastActiveMode = color_anim;
            }

            if (color_anim == 5) // off
            {
                TurnOffTheLights();
                WaccaCircle.lights_have_been_sent_once = false;
            }
            if (color_anim == 6) // reset
            {
                WaccaColorStorage.LoadAllColors();
            }
        }

        private static int A(double v)
        {
            return (int)((-Math.Sin(v * Math.PI / 30)) * 10);
        }

        private static int B(double v)
        {
            return (int)((Math.Cos(v * Math.PI / 30)) * 10);
        }

        private static int X(double v)
        {
            return (int)((-Math.Sin(v * Math.PI / 30) + 1) / 2 * axis_max);
        }

        private static int Y(double v)
        {
            return (int)((Math.Cos(v * Math.PI / 30) + 1) / 2 * axis_max);
        }

        public static readonly int[][] axes =
        {          //       x axis    y-axis   1-12  13-16  17-20  21-22  23-24  25-32
            new int[] { X(0.5),   Y(0.5),   12,   16,    17,    21,    23,    32},    // 0  top circle
            new int[] { X(1.5),   Y(1.5),   12,   16,    17,    21,    23,    32},    // 1
            new int[] { X(2.5),   Y(2.5),   12,   16,    17,    21,    23,    32},    // 2
            new int[] { X(3.5),   Y(3.5),   11,   16,    17,    21,    23,    32},    // 3
            new int[] { X(4.5),   Y(4.5),   11,   16,    17,    21,    23,    32},    // 4
            new int[] { X(5.5),   Y(5.5),   11,   16,    17,    21,    23,    32},    // 5
            new int[] { X(6.5),   Y(6.5),   11,   16,    17,    21,    23,    32},    // 6
            new int[] { X(7.5),   Y(7.5),   11,   16,    17,    21,    23,    32},    // 7
            new int[] { X(8.5),   Y(8.5),   10,   16,    20,    21,    23,    31},    // 8
            new int[] { X(9.5),   Y(9.5),   10,   16,    20,    21,    23,    31},    // 9
            new int[] { X(10.5),  Y(10.5),  10,   16,    20,    21,    23,    31},    // 10
            new int[] { X(11.5),  Y(11.5),  10,   16,    20,    21,    23,    31},    // 11
            new int[] { X(12.5),  Y(12.5),  10,   16,    20,    21,    23,    31},    // 12
            new int[] { X(13.5),  Y(13.5),   9,   16,    20,    21,    23,    31},    // 13
            new int[] { X(14.5),  Y(14.5),   9,   16,    20,    21,    23,    31},    // 14 left
            new int[] { X(15.5),  Y(15.5),   9,   15,    20,    22,    23,    31},    // 15 left
            new int[] { X(16.5),  Y(16.5),   9,   15,    20,    22,    23,    30},    // 16
            new int[] { X(17.5),  Y(17.5),   9,   15,    20,    22,    23,    30},    // 17
            new int[] { X(18.5),  Y(18.5),   8,   15,    20,    22,    23,    30},    // 18
            new int[] { X(19.5),  Y(19.5),   8,   15,    20,    22,    23,    30},    // 19
            new int[] { X(20.5),  Y(20.5),   8,   15,    20,    22,    23,    30},    // 20
            new int[] { X(21.5),  Y(21.5),   8,   15,    20,    22,    23,    30},    // 21
            new int[] { X(22.5),  Y(22.5),   8,   15,    20,    22,    23,    30},    // 22
            new int[] { X(23.5),  Y(23.5),   7,   15,    19,    22,    23,    29},    // 23
            new int[] { X(24.5),  Y(24.5),   7,   15,    19,    22,    23,    29},    // 24
            new int[] { X(25.5),  Y(25.5),   7,   15,    19,    22,    23,    29},    // 25
            new int[] { X(26.5),  Y(26.5),   7,   15,    19,    22,    23,    29},    // 26
            new int[] { X(27.5),  Y(27.5),   7,   15,    19,    22,    23,    29},    // 27
            new int[] { X(28.5),  Y(28.5),   6,   15,    19,    22,    23,    29},    // 28
            new int[] { X(29.5),  Y(29.5),   6,   15,    19,    22,    23,    29},    // 29 bottom
            new int[] { X(30.5),  Y(30.5),   6,   14,    19,    22,    24,    28},    // 30 bottom
            new int[] { X(31.5),  Y(31.5),   6,   14,    19,    22,    24,    28},    // 31
            new int[] { X(32.5),  Y(32.5),   6,   14,    19,    22,    24,    28},    // 32
            new int[] { X(33.5),  Y(33.5),   5,   14,    19,    22,    24,    28},    // 33
            new int[] { X(34.5),  Y(34.5),   5,   14,    19,    22,    24,    28},    // 34
            new int[] { X(35.5),  Y(35.5),   5,   14,    19,    22,    24,    28},    // 35
            new int[] { X(36.5),  Y(36.5),   5,   14,    19,    22,    24,    28},    // 36
            new int[] { X(37.5),  Y(37.5),   5,   14,    19,    22,    24,    27},    // 37
            new int[] { X(38.5),  Y(38.5),   4,   14,    18,    22,    24,    27},    // 38
            new int[] { X(39.5),  Y(39.5),   4,   14,    18,    22,    24,    27},    // 39
            new int[] { X(40.5),  Y(40.5),   4,   14,    18,    22,    24,    27},    // 40
            new int[] { X(41.5),  Y(41.5),   4,   14,    18,    22,    24,    27},    // 41
            new int[] { X(42.5),  Y(42.5),   4,   14,    18,    22,    24,    27},    // 42
            new int[] { X(43.5),  Y(43.5),   3,   14,    18,    22,    24,    27},    // 43
            new int[] { X(44.5),  Y(44.5),   3,   14,    18,    22,    24,    26},    // 44 right
            new int[] { X(45.5),  Y(45.5),   3,   13,    18,    21,    24,    26},    // 45 right
            new int[] { X(46.5),  Y(46.5),   3,   13,    18,    21,    24,    26},    // 46
            new int[] { X(47.5),  Y(47.5),   3,   13,    18,    21,    24,    26},    // 47
            new int[] { X(48.5),  Y(48.5),   2,   13,    18,    21,    24,    26},    // 48
            new int[] { X(49.5),  Y(49.5),   2,   13,    18,    21,    24,    26},    // 49
            new int[] { X(50.5),  Y(50.5),   2,   13,    18,    21,    24,    26},    // 50
            new int[] { X(51.5),  Y(51.5),   2,   13,    18,    21,    24,    26},    // 51
            new int[] { X(52.5),  Y(52.5),   2,   13,    18,    21,    24,    25},    // 52
            new int[] { X(53.5),  Y(53.5),   1,   13,    17,    21,    24,    25},    // 53
            new int[] { X(54.5),  Y(54.5),   1,   13,    17,    21,    24,    25},    // 54
            new int[] { X(55.5),  Y(55.5),   1,   13,    17,    21,    24,    25},    // 55
            new int[] { X(56.5),  Y(56.5),   1,   13,    17,    21,    24,    25},    // 56
            new int[] { X(57.5),  Y(57.5),   1,   13,    17,    21,    24,    25},    // 57
            new int[] { X(58.5),  Y(58.5),  12,   13,    17,    21,    24,    25},    // 58
            new int[] { X(59.5),  Y(59.5),  12,   13,    17,    21,    24,    25},    // 59 top circle
        };

        public static readonly int[][] mouseAxes =
        {          //       x axis    y-axis   1-12  13-16  17-20  21-22  23-24  25-32
            new int[] { A(0.5),   B(0.5),   12,   16,    17,    21,    23,    25},    // 0  top circle
            new int[] { A(1.5),   B(1.5),   12,   16,    17,    21,    23,    25},    // 1
            new int[] { A(2.5),   B(2.5),   12,   16,    17,    21,    23,    25},    // 2
            new int[] { A(3.5),   B(3.5),   11,   16,    17,    21,    23,    25},    // 3
            new int[] { A(4.5),   B(4.5),   11,   16,    17,    21,    23,    25},    // 4
            new int[] { A(5.5),   B(5.5),   11,   16,    17,    21,    23,    25},    // 5
            new int[] { A(6.5),   B(6.5),   11,   16,    17,    21,    23,    25},    // 6
            new int[] { A(7.5),   B(7.5),   11,   16,    17,    21,    23,    25},    // 7
            new int[] { A(8.5),   B(8.5),   10,   16,    20,    21,    23,    26},    // 8
            new int[] { A(9.5),   B(9.5),   10,   16,    20,    21,    23,    26},    // 9
            new int[] { A(10.5),  B(10.5),  10,   16,    20,    21,    23,    26},    // 10
            new int[] { A(11.5),  B(11.5),  10,   16,    20,    21,    23,    26},    // 11
            new int[] { A(12.5),  B(12.5),  10,   16,    20,    21,    23,    26},    // 12
            new int[] { A(13.5),  B(13.5),   9,   16,    20,    21,    23,    26},    // 13
            new int[] { A(14.5),  B(14.5),   9,   16,    20,    21,    23,    26},    // 14 left
            new int[] { A(15.5),  B(15.5),   9,   15,    20,    22,    23,    26},    // 15 left
            new int[] { A(16.5),  B(16.5),   9,   15,    20,    22,    23,    27},    // 16
            new int[] { A(17.5),  B(17.5),   9,   15,    20,    22,    23,    27},    // 17
            new int[] { A(18.5),  B(18.5),   8,   15,    20,    22,    23,    27},    // 18
            new int[] { A(19.5),  B(19.5),   8,   15,    20,    22,    23,    27},    // 19
            new int[] { A(20.5),  B(20.5),   8,   15,    20,    22,    23,    27},    // 20
            new int[] { A(21.5),  B(21.5),   8,   15,    20,    22,    23,    27},    // 21
            new int[] { A(22.5),  B(22.5),   8,   15,    20,    22,    23,    27},    // 22
            new int[] { A(23.5),  B(23.5),   7,   15,    19,    22,    23,    28},    // 23
            new int[] { A(24.5),  B(24.5),   7,   15,    19,    22,    23,    28},    // 24
            new int[] { A(25.5),  B(25.5),   7,   15,    19,    22,    23,    28},    // 25
            new int[] { A(26.5),  B(26.5),   7,   15,    19,    22,    23,    28},    // 26
            new int[] { A(27.5),  B(27.5),   7,   15,    19,    22,    23,    28},    // 27
            new int[] { A(28.5),  B(28.5),   6,   15,    19,    22,    23,    28},    // 28
            new int[] { A(29.5),  B(29.5),   6,   15,    19,    22,    23,    28},    // 29 bottom
            new int[] { A(30.5),  B(30.5),   6,   14,    19,    22,    24,    29},    // 30 bottom
            new int[] { A(31.5),  B(31.5),   6,   14,    19,    22,    24,    29},    // 31
            new int[] { A(32.5),  B(32.5),   6,   14,    19,    22,    24,    29},    // 32
            new int[] { A(33.5),  B(33.5),   5,   14,    19,    22,    24,    29},    // 33
            new int[] { A(34.5),  B(34.5),   5,   14,    19,    22,    24,    29},    // 34
            new int[] { A(35.5),  B(35.5),   5,   14,    19,    22,    24,    29},    // 35
            new int[] { A(36.5),  B(36.5),   5,   14,    19,    22,    24,    29},    // 36
            new int[] { A(37.5),  B(37.5),   5,   14,    19,    22,    24,    30},    // 37
            new int[] { A(38.5),  B(38.5),   4,   14,    18,    22,    24,    30},    // 38
            new int[] { A(39.5),  B(39.5),   4,   14,    18,    22,    24,    30},    // 39
            new int[] { A(40.5),  B(40.5),   4,   14,    18,    22,    24,    30},    // 40
            new int[] { A(41.5),  B(41.5),   4,   14,    18,    22,    24,    30},    // 41
            new int[] { A(42.5),  B(42.5),   4,   14,    18,    22,    24,    30},    // 42
            new int[] { A(43.5),  B(43.5),   3,   14,    18,    22,    24,    30},    // 43
            new int[] { A(44.5),  B(44.5),   3,   14,    18,    22,    24,    31},    // 44 right
            new int[] { A(45.5),  B(45.5),   3,   13,    18,    21,    24,    31},    // 45 right
            new int[] { A(46.5),  B(46.5),   3,   13,    18,    21,    24,    31},    // 46
            new int[] { A(47.5),  B(47.5),   3,   13,    18,    21,    24,    31},    // 47
            new int[] { A(48.5),  B(48.5),   2,   13,    18,    21,    24,    31},    // 48
            new int[] { A(49.5),  B(49.5),   2,   13,    18,    21,    24,    31},    // 49
            new int[] { A(50.5),  B(50.5),   2,   13,    18,    21,    24,    31},    // 50
            new int[] { A(51.5),  B(51.5),   2,   13,    18,    21,    24,    31},    // 51
            new int[] { A(52.5),  B(52.5),   2,   13,    18,    21,    24,    32},    // 52
            new int[] { A(53.5),  B(53.5),   1,   13,    17,    21,    24,    32},    // 53
            new int[] { A(54.5),  B(54.5),   1,   13,    17,    21,    24,    32},    // 54
            new int[] { A(55.5),  B(55.5),   1,   13,    17,    21,    24,    32},    // 55
            new int[] { A(56.5),  B(56.5),   1,   13,    17,    21,    24,    32},    // 56
            new int[] { A(57.5),  B(57.5),   1,   13,    17,    21,    24,    32},    // 57
            new int[] { A(58.5),  B(58.5),  12,   13,    17,    21,    24,    32},    // 58
            new int[] { A(59.5),  B(59.5),  12,   13,    17,    21,    24,    32},    // 59 top circle
        };

        // column 0 (x axis), 1 (y-axis), 2 (1-13), and 5 (21-22) are used by sdvx
        // column 7 is used by Love Live
        public static readonly int[][] SDVXaxesxy0125LoveLive017 =
        {          // SDVX  x axis    y-axis   1-13  13-16  17-20  21-22  23-24  1-13
            new int[] { X(0.5),   Y(30.5),  13,   16,    17,    21,    23,    1},    // 0  top circle
            new int[] { X(1.5),   Y(31.5),  13,   16,    17,    21,    23,    1},    // 1
            new int[] { X(2.5),   Y(32.5),  13,   16,    17,    21,    23,    1},    // 2
            new int[] { X(3.5),   Y(33.5),  12,   16,    17,    21,    23,    1},    // 3
            new int[] { X(4.5),   Y(34.5),  12,   16,    17,    21,    23,    1},    // 4
            new int[] { X(5.5),   Y(35.5),  12,   16,    17,    21,    23,    13},   // 5
            new int[] { X(6.5),   Y(36.5),  12,   16,    17,    21,    23,    13},   // 6
            new int[] { X(7.5),   Y(37.5),  12,   16,    17,    21,    23,    13},   // 7
            new int[] { X(8.5),   Y(38.5),  11,   16,    20,    21,    23,    13},   // 8
            new int[] { X(9.5),   Y(39.5),  11,   16,    20,    21,    23,    13},   // 9
            new int[] { X(10.5),  Y(40.5),  11,   16,    20,    21,    23,    2},    // 10
            new int[] { X(11.5),  Y(41.5),  11,   16,    20,    21,    23,    2},    // 11
            new int[] { X(12.5),  Y(42.5),  11,   16,    20,    21,    23,    2},    // 12
            new int[] { X(13.5),  Y(43.5),  10,   16,    20,    21,    23,    2},    // 13
            new int[] { X(14.5),  Y(44.5),  10,   16,    20,    21,    23,    2},    // 14 left
            new int[] { X(45.5),  Y(45.5),  10,   15,    20,    22,    23,    2},    // 15 left
            new int[] { X(46.5),  Y(46.5),  10,   15,    20,    22,    23,    2},    // 16
            new int[] { X(47.5),  Y(47.5),  10,   15,    20,    22,    23,    3},    // 17
            new int[] { X(48.5),  Y(48.5),   9,   15,    20,    22,    23,    3},    // 18
            new int[] { X(49.5),  Y(49.5),   9,   15,    20,    22,    23,    3},    // 19
            new int[] { X(50.5),  Y(50.5),   9,   15,    20,    22,    23,    3},    // 20
            new int[] { X(51.5),  Y(51.5),   9,   15,    20,    22,    23,    4},    // 21
            new int[] { X(52.5),  Y(52.5),   9,   15,    20,    22,    23,    4},    // 22
            new int[] { X(53.5),  Y(53.5),   8,   15,    19,    22,    23,    4},    // 23
            new int[] { X(54.5),  Y(54.5),   8,   15,    19,    22,    23,    4},    // 24
            new int[] { X(55.5),  Y(55.5),   8,   15,    19,    22,    23,    5},    // 25
            new int[] { X(56.5),  Y(56.5),   8,   15,    19,    22,    23,    5},    // 26
            new int[] { X(57.5),  Y(57.5),   7,   15,    19,    22,    23,    5},    // 27
            new int[] { X(58.5),  Y(58.5),   7,   15,    19,    22,    23,    6},    // 28
            new int[] { X(59.5),  Y(59.5),   7,   15,    19,    22,    23,    6},    // 29 bottom
            new int[] { X(00.5),  Y(30.5),   6,   14,    19,    22,    24,    6},    // 30 bottom
            new int[] { X(01.5),  Y(31.5),   6,   14,    19,    22,    24,    6},    // 31
            new int[] { X(02.5),  Y(32.5),   6,   14,    19,    22,    24,    7},    // 32
            new int[] { X(03.5),  Y(33.5),   5,   14,    19,    22,    24,    7},    // 33
            new int[] { X(04.5),  Y(34.5),   5,   14,    19,    22,    24,    7},    // 34
            new int[] { X(05.5),  Y(35.5),   5,   14,    19,    22,    24,    8},    // 35
            new int[] { X(06.5),  Y(36.5),   5,   14,    19,    22,    24,    8},    // 36
            new int[] { X(07.5),  Y(37.5),   4,   14,    19,    22,    24,    8},    // 37
            new int[] { X(08.5),  Y(38.5),   4,   14,    18,    22,    24,    8},    // 38
            new int[] { X(09.5),  Y(39.5),   4,   14,    18,    22,    24,    9},    // 39
            new int[] { X(10.5),  Y(40.5),   4,   14,    18,    22,    24,    9},    // 40
            new int[] { X(11.5),  Y(41.5),   4,   14,    18,    22,    24,    9},    // 41
            new int[] { X(12.5),  Y(42.5),   4,   14,    18,    22,    24,    9},    // 42
            new int[] { X(13.5),  Y(43.5),   3,   14,    18,    22,    24,    10},   // 43
            new int[] { X(14.5),  Y(44.5),   3,   14,    18,    22,    24,    10},   // 44 right
            new int[] { X(45.5),  Y(45.5),   3,   13,    18,    21,    24,    10},   // 45 right
            new int[] { X(46.5),  Y(46.5),   3,   13,    18,    21,    24,    10},   // 46
            new int[] { X(47.5),  Y(47.5),   3,   13,    18,    21,    24,    10},   // 47
            new int[] { X(48.5),  Y(48.5),   2,   13,    18,    21,    24,    10},   // 48
            new int[] { X(49.5),  Y(49.5),   2,   13,    18,    21,    24,    10},   // 49
            new int[] { X(50.5),  Y(50.5),   2,   13,    18,    21,    24,    11},   // 50
            new int[] { X(51.5),  Y(51.5),   2,   13,    18,    21,    24,    11},   // 51
            new int[] { X(52.5),  Y(52.5),   2,   13,    18,    21,    24,    11},   // 52
            new int[] { X(53.5),  Y(53.5),   1,   13,    17,    21,    24,    11},   // 53
            new int[] { X(54.5),  Y(54.5),   1,   13,    17,    21,    24,    11},   // 54
            new int[] { X(55.5),  Y(55.5),   1,   13,    17,    21,    24,    12},   // 55
            new int[] { X(56.5),  Y(56.5),   1,   13,    17,    21,    24,    12},   // 56
            new int[] { X(57.5),  Y(57.5),   1,   13,    17,    21,    24,    12},   // 57
            new int[] { X(58.5),  Y(58.5),  13,   13,    17,    21,    24,    12},   // 58
            new int[] { X(59.5),  Y(59.5),  13,   13,    17,    21,    24,    12},   // 59 top circle
        };

        public static readonly int[][] RPGaxes =
        {          //  RPG  x axis    y-axis   1-12  1-7   13-16  21-22  23-24  25-32
            new int[] { X(0.5),   Y(0.5),   12,   4,    13,    21,    23,    25},    // 0  top circle
            new int[] { X(1.5),   Y(1.5),   12,   4,    13,    21,    23,    25},    // 1
            new int[] { X(2.5),   Y(2.5),   12,   4,    13,    21,    23,    25},    // 2
            new int[] { X(3.5),   Y(3.5),   11,   4,    13,    21,    23,    25},    // 3
            new int[] { X(4.5),   Y(4.5),   11,   4,    13,    21,    23,    25},    // 4
            new int[] { X(5.5),   Y(5.5),   11,   4,    13,    21,    23,    25},    // 5
            new int[] { X(6.5),   Y(6.5),   11,   4,    13,    21,    23,    25},    // 6
            new int[] { X(7.5),   Y(7.5),   11,   4,    13,    21,    23,    25},    // 7
            new int[] { X(8.5),   Y(8.5),   10,   1,    15,    21,    23,    26},    // 8
            new int[] { X(9.5),   Y(9.5),   10,   1,    15,    21,    23,    26},    // 9
            new int[] { X(10.5),  Y(10.5),  10,   1,    15,    21,    23,    26},    // 10
            new int[] { X(11.5),  Y(11.5),  10,   1,    15,    21,    23,    26},    // 11
            new int[] { X(12.5),  Y(12.5),  10,   1,    15,    21,    23,    26},    // 12
            new int[] { X(13.5),  Y(13.5),   9,   1,    15,    21,    23,    26},    // 13
            new int[] { X(14.5),  Y(14.5),   9,   1,    15,    21,    23,    26},    // 14 left
            new int[] { X(15.5),  Y(15.5),   9,   1,    15,    22,    23,    26},    // 15 left
            new int[] { X(16.5),  Y(16.5),   9,   1,    15,    22,    23,    27},    // 16
            new int[] { X(17.5),  Y(17.5),   9,   1,    15,    22,    23,    27},    // 17
            new int[] { X(18.5),  Y(18.5),   8,   1,    15,    22,    23,    27},    // 18
            new int[] { X(19.5),  Y(19.5),   8,   1,    15,    22,    23,    27},    // 19
            new int[] { X(20.5),  Y(20.5),   8,   1,    15,    22,    23,    27},    // 20
            new int[] { X(21.5),  Y(21.5),   8,   1,    15,    22,    23,    27},    // 21
            new int[] { X(22.5),  Y(22.5),   8,   1,    15,    22,    23,    27},    // 22
            new int[] { X(23.5),  Y(23.5),   7,   7,    14,    22,    23,    28},    // 23
            new int[] { X(24.5),  Y(24.5),   7,   7,    14,    22,    23,    28},    // 24
            new int[] { X(25.5),  Y(25.5),   7,   7,    14,    22,    23,    28},    // 25
            new int[] { X(26.5),  Y(26.5),   7,   7,    14,    22,    23,    28},    // 26
            new int[] { X(27.5),  Y(27.5),   7,   7,    14,    22,    23,    28},    // 27
            new int[] { X(28.5),  Y(28.5),   6,   7,    14,    22,    23,    28},    // 28
            new int[] { X(29.5),  Y(29.5),   6,   7,    14,    22,    23,    28},    // 29 bottom
            new int[] { X(30.5),  Y(30.5),   6,   7,    14,    22,    24,    29},    // 30 bottom
            new int[] { X(31.5),  Y(31.5),   6,   7,    14,    22,    24,    29},    // 31
            new int[] { X(32.5),  Y(32.5),   6,   7,    14,    22,    24,    29},    // 32
            new int[] { X(33.5),  Y(33.5),   5,   7,    14,    22,    24,    29},    // 33
            new int[] { X(34.5),  Y(34.5),   5,   7,    14,    22,    24,    29},    // 34
            new int[] { X(35.5),  Y(35.5),   5,   7,    14,    22,    24,    29},    // 35
            new int[] { X(36.5),  Y(36.5),   5,   7,    14,    22,    24,    29},    // 36
            new int[] { X(37.5),  Y(37.5),   5,   7,    14,    22,    24,    30},    // 37
            new int[] { X(38.5),  Y(38.5),   4,   2,    16,    22,    24,    30},    // 38
            new int[] { X(39.5),  Y(39.5),   4,   2,    16,    22,    24,    30},    // 39
            new int[] { X(40.5),  Y(40.5),   4,   2,    16,    22,    24,    30},    // 40
            new int[] { X(41.5),  Y(41.5),   4,   2,    16,    22,    24,    30},    // 41
            new int[] { X(42.5),  Y(42.5),   4,   2,    16,    22,    24,    30},    // 42
            new int[] { X(43.5),  Y(43.5),   3,   2,    16,    22,    24,    30},    // 43
            new int[] { X(44.5),  Y(44.5),   3,   2,    16,    22,    24,    31},    // 44 right
            new int[] { X(45.5),  Y(45.5),   3,   2,    16,    21,    24,    31},    // 45 right
            new int[] { X(46.5),  Y(46.5),   3,   2,    16,    21,    24,    31},    // 46
            new int[] { X(47.5),  Y(47.5),   3,   2,    16,    21,    24,    31},    // 47
            new int[] { X(48.5),  Y(48.5),   2,   2,    16,    21,    24,    31},    // 48
            new int[] { X(49.5),  Y(49.5),   2,   2,    16,    21,    24,    31},    // 49
            new int[] { X(50.5),  Y(50.5),   2,   2,    16,    21,    24,    31},    // 50
            new int[] { X(51.5),  Y(51.5),   2,   2,    16,    21,    24,    31},    // 51
            new int[] { X(52.5),  Y(52.5),   2,   2,    16,    21,    24,    32},    // 52
            new int[] { X(53.5),  Y(53.5),   1,   4,    13,    21,    24,    32},    // 53
            new int[] { X(54.5),  Y(54.5),   1,   4,    13,    21,    24,    32},    // 54
            new int[] { X(55.5),  Y(55.5),   1,   4,    13,    21,    24,    32},    // 55
            new int[] { X(56.5),  Y(56.5),   1,   4,    13,    21,    24,    32},    // 56
            new int[] { X(57.5),  Y(57.5),   1,   4,    13,    21,    24,    32},    // 57
            new int[] { X(58.5),  Y(58.5),  12,   4,    13,    21,    24,    32},    // 58
            new int[] { X(59.5),  Y(59.5),  12,   4,    13,    21,    24,    32},    // 59 top circle
        };

        public static LightColor WaccaColor0;
        public static LightColor WaccaColor1;
        public static LightColor WaccaColor2;
        public static LightColor WaccaColor3;
        public static LightColor WaccaColor4;
        public static LightColor WaccaColor5;
        public static LightColor WaccaColor6;
        public static LightColor WaccaColor7;
        public static LightColor WaccaColor8;
        public static LightColor WaccaColor9;
        public static LightColor WaccaColor10;
        public static LightColor WaccaColor11;
        public static LightColor outerL;
        public static LightColor innerL;
        public static LightColor innerR;
        public static LightColor outerR;
        public static LightColor osu0;
        public static LightColor osu1;
        public static LightColor osu2;
        public static LightColor osu3;
        public static LightColor osu4;
        public static LightColor osu5;
        public static LightColor osu6;
        public static LightColor osu7;
        public static LightColor sdvx0;
        public static LightColor sdvx1;
        public static LightColor sdvx2;
        public static LightColor sdvx3;
        public static LightColor sdvx4;
        public static LightColor sdvx5;
        public static LightColor sdvx6;
        public static LightColor sdvx7;
        public static LightColor sdvx8;
        public static LightColor sdvx9;
        public static LightColor sdvx10;
        public static LightColor sdvx11;
        public static LightColor sdvx12;
        public static LightColor sdvxPink;
        public static LightColor sdvxBlue;
        public static LightColor rpgBack;
        public static LightColor rpgEnter;
        public static LightColor rpgMenu;
        public static LightColor rpgAttacc;
        public static LightColor rpgUp;
        public static LightColor rpgDown;
        public static LightColor rpgLeft;
        public static LightColor rpgRight;
        public static LightColor mouseUp;
        public static LightColor mouseRight;
        public static LightColor mouseDown;
        public static LightColor mouseLeft;
        public static LightColor mouseOuter;
        public static LightColor r;

        public static LightColor[] WaccaColor_num =
        {
            WaccaColor0, WaccaColor1, WaccaColor2, WaccaColor3, WaccaColor4, WaccaColor5,
            WaccaColor6, WaccaColor7, WaccaColor8, WaccaColor9, WaccaColor10, WaccaColor11,
            innerL, innerR, outerL, outerR, r,
            mouseUp, mouseRight, mouseDown, mouseLeft,
            sdvx0, sdvx1, sdvx2, sdvx3, sdvx4, sdvx5, sdvx6
        };

        public static LightColor[] arrows = new LightColor[4];
        public static LightColor[] loveLive = new LightColor[13];
        public static LightColor[] sdvx = { sdvx0, sdvx1, sdvx2, sdvx3, sdvx4, sdvx5, sdvx6, sdvx7, sdvx8, sdvx9, sdvx10, sdvx11, sdvx12 };
        public static LightColor[] osu = { osu0, osu1, osu2, osu3, osu4, osu5, osu6, osu7 };
        public static LightColor[] rpg = { r, rpgBack, rpgEnter, r, rpgMenu, r, r, rpgAttacc, rpgUp, rpgDown, rpgLeft, rpgRight };
        public static LightColor white;
        public static LightColor off = new LightColor(0, 0, 0);

        static public int previous = 0;

        private static void TurnOffTheLights()
        {
            for (byte i = 0; i < 60; i++)
            {
                layer0.SetSegmentColor(0, i, off);
                layer0.SetSegmentColor(1, i, off);
                layer0.SetSegmentColor(2, i, off);
                layer0.SetSegmentColor(3, i, off);
            }
        }

        private static LightColor ResolveColor(WaccaColor baseColor)
        {
            WaccaColor src = baseColor ?? new WaccaColor(0, 0, 0);
            double h = src.H;
            double s = src.S;
            double v = src.V;

            byte effectiveMode = (color_anim == 2) ? _lastActiveMode : color_anim;
            switch (effectiveMode)
            {
                case 0: // brightness
                    v = src.V * WaccaLightAnimation.V();
                    break;
                case 1: // hue (localized)
                case 3: // hue (full circle)
                    h = WaccaLightAnimation.H();
                    break;
                default:
                    break;
            }

            byte[] rgbBytes = WaccaColor.HsvToRgb(h, s, v);
            return new LightColor(rgbBytes[0], rgbBytes[1], rgbBytes[2]);
        }

        private static LightColor ToStaticLightColor(WaccaColor color)
        {
            WaccaColor src = color ?? new WaccaColor(0, 0, 0);
            byte[] rgbBytes = src.ToRGB();
            return new LightColor(rgbBytes[0], rgbBytes[1], rgbBytes[2]);
        }

        private static void SetAwesomeWaccaColors()
        {
            if (WaccaColorStorage.animIndex == 14) // Wacca (avant)
            {
                for (int i = 59; i >= 0; i--)
                {
                    byte[] rgbBytes = WaccaColor.HsvToRgb(anim(), 1.0, 1.0);
                    LightColor c = new LightColor(rgbBytes[0], rgbBytes[1], rgbBytes[2]);
                    byte seg = (byte)i;
                    layer0.SetSegmentColor(0, seg, c);
                    layer0.SetSegmentColor(1, seg, c);
                    layer0.SetSegmentColor(2, seg, c);
                    layer0.SetSegmentColor(3, seg, c);
                }
            }
            else // Reverse Wacca (indice 15)
            {
                for (byte i = 0; i < 60; i++)
                {
                    byte[] rgbBytes = WaccaColor.HsvToRgb(anim(), 1.0, 1.0);
                    LightColor c = new LightColor(rgbBytes[0], rgbBytes[1], rgbBytes[2]);
                    layer0.SetSegmentColor(0, i, c);
                    layer0.SetSegmentColor(1, i, c);
                    layer0.SetSegmentColor(2, i, c);
                    layer0.SetSegmentColor(3, i, c);
                }
            }

            int speedStep = WaccaColorStorage.animWaccaColorWaccaSpeedBetween0And60;
            for (int i = 0; i < speedStep; i++)
            {
                anim();
            }
        }

        /// <summary>
        /// Prépare l'affichage 12 zones sur layer0 avec l'animation active.
        /// </summary>
        public static void PrepLight12(LightController lights, bool onlyInner = false)
        {
            if (color_anim == 5) return;
            if (color_anim == 4)
            {
                SetAwesomeWaccaColors();
                return;
            }

            anim();
            for (int i = 0; i < WaccaColorStorage.WaccaColorsHSV12.Length; i++)
            {
                WaccaColor_num[i] = ResolveColor(WaccaColorStorage.WaccaColorsHSV12[i]);
            }

            if (color_anim == 1)
            {
                LightSeparateAnim(axes, 2, -1, onlyInner);
                return;
            }

            if (onlyInner)
            {
                for (byte i = 0; i < 60; i++)
                {
                    LightColor c = WaccaColor_num[axes[i][2] - 1];
                    layer0.SetSegmentColor(0, i, c);
                    layer0.SetSegmentColor(1, i, c);
                }
                return;
            }

            for (byte i = 0; i < 60; i++)
            {
                LightColor c = WaccaColor_num[axes[i][2] - 1];
                layer0.SetSegmentColor(0, i, c);
                layer0.SetSegmentColor(1, i, c);
                layer0.SetSegmentColor(2, i, c);
                layer0.SetSegmentColor(3, i, c);
            }
        }

        private static void LightSeparateAnim(int[][] axes_num, int col, int offset, bool onlyInner)
        {
            int nextGroup = -1;
            bool foundCurrent = false;

            for (int i = 0; i < 60; i++)
            {
                int group = axes_num[i][col] + offset;
                if (group == previous)
                {
                    foundCurrent = true;
                }
                else if (foundCurrent)
                {
                    nextGroup = group;
                    break;
                }
            }

            if (nextGroup < 0)
            {
                nextGroup = axes_num[0][col] + offset;
            }

            previous = nextGroup;
            LightColor nextColor = WaccaColor_num[nextGroup];

            for (byte i = 0; i < 60; i++)
            {
                if ((axes_num[i][col] + offset) == nextGroup)
                {
                    layer0.SetSegmentColor(0, i, nextColor);
                    layer0.SetSegmentColor(1, i, nextColor);
                    if (!onlyInner)
                    {
                        layer0.SetSegmentColor(2, i, nextColor);
                        layer0.SetSegmentColor(3, i, nextColor);
                    }
                }
            }
        }

        public static void PrepLightArrowsOuter(LightController lights)
        {
            if (color_anim == 5) return;
            if (color_anim == 4)
            {
                SetAwesomeWaccaColors();
                return;
            }

            for (int i = 0; i < WaccaColorStorage.ArrowsHSV.Length; i++)
            {
                arrows[i] = ResolveColor(WaccaColorStorage.ArrowsHSV[i]);
            }

            for (byte i = 0; i < 60; i++)
            {
                LightColor c = arrows[axes[i][4] - 17];
                layer0.SetSegmentColor(2, i, c);
                layer0.SetSegmentColor(3, i, c);
            }
        }

        /// <summary>
        /// Prépare l'affichage Love Live (13 zones) sur layer0.
        /// </summary>
        public static void PrepLightLoveLive(LightController lights)
        {
            if (color_anim == 5) return;
            if (color_anim == 4)
            {
                SetAwesomeWaccaColors();
                return;
            }

            anim();
            for (int i = 0; i < WaccaColorStorage.LoveLiveWaccaColorsHSV.Length; i++)
            {
                loveLive[i] = ResolveColor(WaccaColorStorage.LoveLiveWaccaColorsHSV[i]);
            }

            for (byte i = 0; i < 60; i++)
            {
                LightColor c = loveLive[SDVXaxesxy0125LoveLive017[i][7] - 1];
                layer0.SetSegmentColor(0, i, c);
                layer0.SetSegmentColor(1, i, c);
                layer0.SetSegmentColor(2, i, c);
                layer0.SetSegmentColor(3, i, c);
            }
        }

        public static void PrepLightSDVX(LightController lights, byte state)
        {
            if (color_anim == 5) return;
            if (color_anim == 4)
            {
                SetAwesomeWaccaColors();
                return;
            }

            anim();
            for (int i = 0; i < WaccaColorStorage.SDVXWaccaColorsHSV.Length; i++)
            {
                sdvx[i] = ResolveColor(WaccaColorStorage.SDVXWaccaColorsHSV[i]);
            }

            sdvxPink = ToStaticLightColor(WaccaColorStorage.SDVXouterR);
            sdvxBlue = ToStaticLightColor(WaccaColorStorage.SDVXouterL);
            if (state == 0)
            {
                sdvxPink = sdvxBlue; // full blue
            }
            else if (state == 2)
            {
                sdvxBlue = sdvxPink; // full pink
            }

            for (byte i = 0; i < 60; i++)
            {
                LightColor inner = sdvx[SDVXaxesxy0125LoveLive017[i][2] - 1];
                layer0.SetSegmentColor(0, i, inner);
                layer0.SetSegmentColor(1, i, inner);
                if (i < 30)
                {
                    layer0.SetSegmentColor(2, i, sdvxBlue);
                    layer0.SetSegmentColor(3, i, sdvxBlue);
                }
                else
                {
                    layer0.SetSegmentColor(2, i, sdvxPink);
                    layer0.SetSegmentColor(3, i, sdvxPink);
                }
            }
        }

        public static void PrepLightOsu(LightController lights)
        {
            if (color_anim == 5) return;
            if (color_anim == 4)
            {
                SetAwesomeWaccaColors();
                return;
            }

            anim();
            for (int i = 0; i < WaccaColorStorage.OsuWaccaColorsHSV.Length; i++)
            {
                osu[i] = ResolveColor(WaccaColorStorage.OsuWaccaColorsHSV[i]);
            }

            for (byte i = 0; i < 60; i++)
            {
                LightColor c = osu[axes[i][7] - 25];
                layer0.SetSegmentColor(0, i, c);
                layer0.SetSegmentColor(1, i, c);
                layer0.SetSegmentColor(2, i, c);
                layer0.SetSegmentColor(3, i, c);
            }
        }

        public static void PrepLightMouse(LightController lights)
        {
            if (color_anim == 5) return;
            if (color_anim == 4)
            {
                SetAwesomeWaccaColors();
                return;
            }

            anim();
            for (int i = 17; i < 21; i++)
            {
                WaccaColor_num[i] = ResolveColor(WaccaColorStorage.mouseHSV[i - 17]);
            }
            mouseOuter = ToStaticLightColor(WaccaColorStorage.mouseHSV[4]);

            for (byte i = 0; i < 60; i++)
            {
                LightColor inner = WaccaColor_num[mouseAxes[i][4]];
                layer0.SetSegmentColor(0, i, inner);
                layer0.SetSegmentColor(1, i, inner);
                layer0.SetSegmentColor(2, i, mouseOuter);
                layer0.SetSegmentColor(3, i, mouseOuter);
            }
        }

        public static void PrepLightRPG(LightController lights)
        {
            if (color_anim == 5) return;
            if (color_anim == 4)
            {
                SetAwesomeWaccaColors();
                return;
            }

            anim();
            for (int i = 0; i < WaccaColorStorage.RPGWaccaColorsHSV.Length; i++)
            {
                rpg[i] = ResolveColor(WaccaColorStorage.RPGWaccaColorsHSV[i]);
            }

            for (byte i = 0; i < 60; i++)
            {
                layer0.SetSegmentColor(0, i, rpg[RPGaxes[i][3]]);
                layer0.SetSegmentColor(1, i, rpg[RPGaxes[i][3]]);
                layer0.SetSegmentColor(2, i, rpg[RPGaxes[i][4] - 13 + 8]);
                layer0.SetSegmentColor(3, i, rpg[RPGaxes[i][4] - 13 + 8]);
            }
        }

        public static void PrepLightTaiko(LightController lights)
        {
            if (color_anim == 5) return;
            if (color_anim == 4)
            {
                SetAwesomeWaccaColors();
                return;
            }

            anim();
            for (int i = 12; i < 16; i++)
            {
                WaccaColor_num[i] = ResolveColor(WaccaColorStorage.TaikoWaccaColorsHSV[i - 12]);
            }

            for (byte i = 0; i < 60; i++)
            {
                layer0.SetSegmentColor(0, i, WaccaColor_num[axes[i][6] - 23 + 12]);
                layer0.SetSegmentColor(1, i, WaccaColor_num[axes[i][6] - 23 + 12]);
                layer0.SetSegmentColor(2, i, WaccaColor_num[axes[i][6] - 23 + 14]);
                layer0.SetSegmentColor(3, i, WaccaColor_num[axes[i][6] - 23 + 14]);
            }
        }

        public static void PrepLight24(LightController lights)
        {
            if (color_anim == 5) return;
            if (color_anim == 4)
            {
                SetAwesomeWaccaColors();
                return;
            }

            anim();
            for (int i = 0; i < WaccaColorStorage.WaccaColorsHSV12.Length; i++)
            {
                WaccaColor_num[i] = ResolveColor(WaccaColorStorage.WaccaColorsHSV12[i]);
            }
            for (int i = 0; i < WaccaColorStorage.ArrayHSV12.Length; i++)
            {
                WaccaColor_num[i + 12] = ResolveColor(WaccaColorStorage.ArrayHSV12[i]);
            }

            for (byte i = 0; i < 60; i++)
            {
                layer0.SetSegmentColor(0, i, WaccaColor_num[axes[i][2] - 1]);
                layer0.SetSegmentColor(1, i, WaccaColor_num[axes[i][2] - 1]);
                layer0.SetSegmentColor(2, i, WaccaColor_num[axes[i][2] + 11]);
                layer0.SetSegmentColor(3, i, WaccaColor_num[axes[i][2] + 11]);
            }
        }

        public static void PrepLight32(LightController lights)
        {
            if (color_anim == 5) return;
            if (color_anim == 4)
            {
                SetAwesomeWaccaColors();
                return;
            }

            anim();
            for (int i = 0; i < WaccaColorStorage.WaccaColorsHSV12.Length; i++)
            {
                WaccaColor_num[i] = ResolveColor(WaccaColorStorage.WaccaColorsHSV12[i]);
            }
            white = ToStaticLightColor(WaccaColorStorage.outer);

            for (byte i = 0; i < 60; i++)
            {
                LightColor inner = WaccaColor_num[axes[i][2] - 1];
                layer0.SetSegmentColor(0, i, inner);
                layer0.SetSegmentColor(1, i, inner);
                layer0.SetSegmentColor(2, i, white);
                layer0.SetSegmentColor(3, i, white);
            }
        }
    }
}
