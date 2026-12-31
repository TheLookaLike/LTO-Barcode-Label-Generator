using System;
using System.Drawing;
using TapeLabelGenerator.Models;

namespace TapeLabelGenerator.Core
{
    public static class ColorPalette
    {
        // Exact 10-color IBM/LTO cycling RGB palette extracted from tapelabel.de PDF output
        public static readonly Color[] Palette = new Color[]
        {
            Color.FromArgb(217, 0, 28),    // 0, A, K, U - #D9001C (Red)
            Color.FromArgb(233, 232, 0),   // 1, B, L, V - #E9E800 (Yellow)
            Color.FromArgb(164, 205, 22),  // 2, C, M, W - #A4CD16 (Lime Green)
            Color.FromArgb(71, 178, 231),  // 3, D, N, X - #47B2E7 (Light Blue)
            Color.FromArgb(180, 182, 181), // 4, E, O, Y - #B4B6B5 (Gray)
            Color.FromArgb(228, 119, 2),   // 5, F, P, Z - #E47702 (Orange)
            Color.FromArgb(230, 97, 152),  // 6, G, Q    - #E66198 (Pink)
            Color.FromArgb(58, 171, 49),   // 7, H, R    - #3AAB31 (Green)
            Color.FromArgb(240, 185, 0),   // 8, I, S    - #F0B900 (Gold / Amber)
            Color.FromArgb(116, 91, 159)   // 9, J, T    - #745B9F (Purple)
        };

        public static Color GetCharacterColor(char ch, ColorScheme scheme, bool isPrefixChar, bool isSuffixChar, LabelSettings settings)
        {
            if (isPrefixChar && settings.OverridePrefixColor)
            {
                return settings.PrefixColor;
            }
            if (isSuffixChar && settings.OverrideSuffixColor)
            {
                return settings.SuffixColor;
            }

            if (scheme == ColorScheme.Monochrome || scheme == ColorScheme.MonochromeWithComment)
            {
                return Color.White;
            }

            char upper = char.ToUpperInvariant(ch);
            if (upper >= '0' && upper <= '9')
            {
                return Palette[upper - '0'];
            }

            if (scheme == ColorScheme.FullColors && upper >= 'A' && upper <= 'Z')
            {
                return Palette[(upper - 'A') % 10];
            }

            return Color.White;
        }

        public static string ToHex(Color c)
        {
            return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B);
        }

        public static bool TryParseHex(string hex, out Color color)
        {
            color = Color.White;
            if (string.IsNullOrWhiteSpace(hex))
            {
                return false;
            }
            string s = hex.Trim();
            if (s.StartsWith("#"))
            {
                s = s.Substring(1);
            }
            if (s.Length != 6)
            {
                return false;
            }
            int r, g, b;
            if (!int.TryParse(s.Substring(0, 2), System.Globalization.NumberStyles.HexNumber, null, out r)) return false;
            if (!int.TryParse(s.Substring(2, 2), System.Globalization.NumberStyles.HexNumber, null, out g)) return false;
            if (!int.TryParse(s.Substring(4, 2), System.Globalization.NumberStyles.HexNumber, null, out b)) return false;
            color = Color.FromArgb(r, g, b);
            return true;
        }
    }
}
