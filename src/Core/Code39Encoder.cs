using System;
using System.Collections.Generic;
using System.Text;

namespace TapeLabelGenerator.Core
{
    public sealed class BarcodeBar
    {
        public double XMm { get; private set; }
        public double WidthMm { get; private set; }

        public BarcodeBar(double xMm, double widthMm)
        {
            XMm = xMm;
            WidthMm = widthMm;
        }
    }

    public static class Code39Encoder
    {
        private const string Alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%";
        private const double WideToNarrowRatio = 2.75; // IBM LTO Ultrium spec requires 2.0:1 - 3.0:1

        private static readonly Dictionary<char, string> Patterns = new Dictionary<char, string>
        {
            { '0', "NNNWWNWNN" },
            { '1', "WNNWNNNNW" },
            { '2', "NNWWNNNNW" },
            { '3', "WNWWNNNNN" },
            { '4', "NNNWWNNNW" },
            { '5', "WNNWWNNNN" },
            { '6', "NNWWWNNNN" },
            { '7', "NNNWNNWNW" },
            { '8', "WNNWNNWNN" },
            { '9', "NNWWNNWNN" },
            { 'A', "WNNNNWNNW" },
            { 'B', "NNWNNWNNW" },
            { 'C', "WNWNNWNNN" },
            { 'D', "NNNNWWNNW" },
            { 'E', "WNNNWWNNN" },
            { 'F', "NNWNWWNNN" },
            { 'G', "NNNNNWWNW" },
            { 'H', "WNNNNWWNN" },
            { 'I', "NNWNNWWNN" },
            { 'J', "NNNNWWWNN" },
            { 'K', "WNNNNNNWW" },
            { 'L', "NNWNNNNWW" },
            { 'M', "WNWNNNNWN" },
            { 'N', "NNNNWNNWW" },
            { 'O', "WNNNWNNWN" },
            { 'P', "NNWNWNNWN" },
            { 'Q', "NNNNNNWWW" },
            { 'R', "WNNNNNWWN" },
            { 'S', "NNWNNNWWN" },
            { 'T', "NNNNWNWWN" },
            { 'U', "WWNNNNNNW" },
            { 'V', "NWWNNNNNW" },
            { 'W', "WWWNNNNNN" },
            { 'X', "NWNNWNNNW" },
            { 'Y', "WWNNWNNNN" },
            { 'Z', "NWWNWNNNN" },
            { '-', "NWNNNNWNW" },
            { '.', "WWNNNNWNN" },
            { ' ', "NWWNNNWNN" },
            { '$', "NWNWNWNNN" },
            { '/', "NWNWNNNWN" },
            { '+', "NWNNNWNWN" },
            { '%', "NNNWNWNWN" },
            { '*', "NWNNWNWNN" }
        };

        public static bool IsValidChar(char c)
        {
            char upper = char.ToUpperInvariant(c);
            return Alphabet.IndexOf(upper) >= 0;
        }

        public static bool IsValidData(string data)
        {
            if (string.IsNullOrEmpty(data))
            {
                return true;
            }
            for (int i = 0; i < data.Length; i++)
            {
                if (!IsValidChar(data[i]))
                {
                    return false;
                }
            }
            return true;
        }

        public static char ComputeCheckDigit(string data)
        {
            int sum = 0;
            string upper = (data ?? string.Empty).ToUpperInvariant();
            for (int i = 0; i < upper.Length; i++)
            {
                int val = Alphabet.IndexOf(upper[i]);
                if (val < 0)
                {
                    throw new ArgumentException(string.Format("Invalid Code 39 character '{0}'.", upper[i]));
                }
                sum += val;
            }
            return Alphabet[sum % 43];
        }

        public static string BuildEncodedString(string data, bool includeCheckDigit)
        {
            string upper = (data ?? string.Empty).ToUpperInvariant();
            StringBuilder sb = new StringBuilder(upper.Length + 3);
            sb.Append('*');
            sb.Append(upper);
            if (includeCheckDigit)
            {
                sb.Append(ComputeCheckDigit(upper));
            }
            sb.Append('*');
            return sb.ToString();
        }

        public static List<BarcodeBar> EncodeToBars(string data, bool includeCheckDigit, double startXMm, double targetTotalWidthMm)
        {
            string encoded = BuildEncodedString(data, includeCheckDigit);

            // Compute total width in narrow-module units:
            // Each character has 3 wide + 6 narrow elements, separated by 1 narrow inter-character gap.
            double unitsPerChar = 3.0 * WideToNarrowRatio + 6.0;
            double totalUnits = encoded.Length * unitsPerChar + (encoded.Length - 1) * 1.0;
            double narrowMm = targetTotalWidthMm / totalUnits;
            double wideMm = narrowMm * WideToNarrowRatio;

            List<BarcodeBar> bars = new List<BarcodeBar>(encoded.Length * 5);
            double cursorX = startXMm;

            for (int i = 0; i < encoded.Length; i++)
            {
                string pattern;
                if (!Patterns.TryGetValue(encoded[i], out pattern))
                {
                    throw new ArgumentException(string.Format("Invalid Code 39 character '{0}'.", encoded[i]));
                }

                for (int j = 0; j < 9; j++)
                {
                    double elemWidth = (pattern[j] == 'W') ? wideMm : narrowMm;
                    bool isBar = (j % 2 == 0);
                    if (isBar)
                    {
                        bars.Add(new BarcodeBar(cursorX, elemWidth));
                    }
                    cursorX += elemWidth;
                }

                if (i < encoded.Length - 1)
                {
                    cursorX += narrowMm; // Inter-character narrow space
                }
            }

            return bars;
        }
    }
}
