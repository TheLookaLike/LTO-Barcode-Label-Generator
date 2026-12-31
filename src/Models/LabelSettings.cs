using System;
using System.Collections.Generic;
using System.Drawing;

namespace TapeLabelGenerator.Models
{
    public enum LibraryType
    {
        IBM,
        Qualstar
    }

    public enum TextOrientation
    {
        HorizontalBarcodeBottom, // h
        HorizontalBarcodeTop,    // h2
        VerticalBarcodeRight,    // v
        VerticalBarcodeLeft      // v2
    }

    public enum ColorScheme
    {
        Monochrome,              // mono
        MonochromeWithComment,   // monc
        FullColors,              // tov
        OnlyColoredNumbers       // tov2
    }

    public sealed class TapeTypeOption
    {
        public string Code { get; private set; }
        public string DisplayName { get; private set; }

        public TapeTypeOption(string code, string displayName)
        {
            Code = code;
            DisplayName = displayName;
        }

        public override string ToString()
        {
            if (Code == "00")
            {
                return DisplayName;
            }
            return string.Format("{0} ({1})", DisplayName, Code);
        }

        public static readonly TapeTypeOption[] All = new TapeTypeOption[]
        {
            new TapeTypeOption("LA", "LTO Ultrium Gen. 10"),
            new TapeTypeOption("L9", "LTO Ultrium Gen. 9"),
            new TapeTypeOption("L8", "LTO Ultrium Gen. 8"),
            new TapeTypeOption("M8", "LTO Ultrium Gen. 8 Type M"),
            new TapeTypeOption("L7", "LTO Ultrium Gen. 7"),
            new TapeTypeOption("L6", "LTO Ultrium Gen. 6"),
            new TapeTypeOption("L5", "LTO Ultrium Gen. 5"),
            new TapeTypeOption("L4", "LTO Ultrium Gen. 4"),
            new TapeTypeOption("L3", "LTO Ultrium Gen. 3"),
            new TapeTypeOption("L2", "LTO Ultrium Gen. 2"),
            new TapeTypeOption("L1", "LTO Ultrium Gen. 1"),
            new TapeTypeOption("LH", "LTO Ultrium Gen. 10 WORM"),
            new TapeTypeOption("LZ", "LTO Ultrium Gen. 9 WORM"),
            new TapeTypeOption("LY", "LTO Ultrium Gen. 8 WORM"),
            new TapeTypeOption("LX", "LTO Ultrium Gen. 7 WORM"),
            new TapeTypeOption("LW", "LTO Ultrium Gen. 6 WORM"),
            new TapeTypeOption("LV", "LTO Ultrium Gen. 5 WORM"),
            new TapeTypeOption("LU", "LTO Ultrium Gen. 4 WORM"),
            new TapeTypeOption("LT", "LTO Ultrium Gen. 3 WORM"),
            new TapeTypeOption("LS", "LTO Ultrium Gen. 2 WORM"),
            new TapeTypeOption("LR", "LTO Ultrium Gen. 1 WORM"),
            new TapeTypeOption("CU", "LTO Universal Cleaning Cartridge"),
            new TapeTypeOption("C1", "LTO Gen. 1 Cleaning Cartridge"),
            new TapeTypeOption("C2", "LTO Gen. 2 Cleaning Cartridge"),
            new TapeTypeOption("C3", "LTO Gen. 3 Cleaning Cartridge"),
            new TapeTypeOption("C4", "LTO Gen. 4 Cleaning Cartridge"),
            new TapeTypeOption("C5", "LTO Gen. 5 Cleaning Cartridge"),
            new TapeTypeOption("C6", "LTO Gen. 6 Cleaning Cartridge"),
            new TapeTypeOption("C7", "LTO Gen. 7 Cleaning Cartridge"),
            new TapeTypeOption("C8", "LTO Gen. 8 Cleaning Cartridge"),
            new TapeTypeOption("C9", "LTO Gen. 9 Cleaning Cartridge"),
            new TapeTypeOption("00", "no media type identifier")
        };

        public static TapeTypeOption FindByCode(string code)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i].Code, code, StringComparison.OrdinalIgnoreCase))
                {
                    return All[i];
                }
            }
            return All[6]; // L5 default
        }
    }

    public sealed class LabelSettings
    {
        public string Comment { get; set; }
        public double CommentOffsetMm { get; set; }
        public LibraryType Library { get; set; }
        public string TapeTypeCode { get; set; }
        public string Prefix { get; set; }
        public string Suffix { get; set; }
        public long StartNumber { get; set; }
        public int Quantity { get; set; }
        public bool IncludeCheckDigit { get; set; }
        public TextOrientation Orientation { get; set; }
        public double FontScaling { get; set; }
        public double BarcodeScaling { get; set; }
        public ColorScheme Scheme { get; set; }
        public bool OverridePrefixColor { get; set; }
        public Color PrefixColor { get; set; }
        public bool OverrideSuffixColor { get; set; }
        public Color SuffixColor { get; set; }
        public string TemplateId { get; set; }
        public double HorizontalOffsetMm { get; set; }
        public double VerticalOffsetMm { get; set; }
        public double HorizontalWhitespaceMm { get; set; }
        public bool DebugMode { get; set; }
        public bool HideInfoText { get; set; }

        public LabelSettings()
        {
            ResetToDefaults();
        }

        public void ResetToDefaults()
        {
            Comment = string.Empty;
            CommentOffsetMm = 0.0;
            Library = LibraryType.IBM;
            TapeTypeCode = "L5";
            Prefix = "P";
            Suffix = "S";
            StartNumber = 1;
            Quantity = 32;
            IncludeCheckDigit = false;
            Orientation = TextOrientation.HorizontalBarcodeBottom;
            FontScaling = 1.0;
            BarcodeScaling = 1.0;
            Scheme = ColorScheme.Monochrome;
            OverridePrefixColor = false;
            PrefixColor = Color.White;
            OverrideSuffixColor = false;
            SuffixColor = Color.White;
            TemplateId = "blank";
            HorizontalOffsetMm = 0.0;
            VerticalOffsetMm = 0.0;
            HorizontalWhitespaceMm = 0.5;
            DebugMode = false;
            HideInfoText = false;
        }

        public int MaxVolserLength
        {
            get { return Library == LibraryType.Qualstar ? 8 : 6; }
        }

        public int MaxFixedStringLength
        {
            get { return Library == LibraryType.Qualstar ? 7 : 5; }
        }

        public bool HasMediaType
        {
            get { return !string.Equals(TapeTypeCode, "00", StringComparison.OrdinalIgnoreCase); }
        }

        public LabelSettings Clone()
        {
            return (LabelSettings)MemberwiseClone();
        }

        public List<string> Validate()
        {
            List<string> errors = new List<string>();
            string pre = (Prefix ?? string.Empty).ToUpperInvariant();
            string suf = (Suffix ?? string.Empty).ToUpperInvariant();

            if (Comment != null && Comment.Length > 140)
            {
                errors.Add("Comment must be 140 characters or fewer.");
            }

            if (pre.Length > MaxFixedStringLength)
            {
                errors.Add(string.Format("Prefix can be at most {0} characters for {1} libraries.", MaxFixedStringLength, Library));
            }

            if (suf.Length > MaxFixedStringLength)
            {
                errors.Add(string.Format("Suffix can be at most {0} characters for {1} libraries.", MaxFixedStringLength, Library));
            }

            if (pre.Length + suf.Length > MaxVolserLength)
            {
                errors.Add(string.Format("Prefix + Suffix cannot exceed {0} characters.", MaxVolserLength));
            }

            if (!Core.Code39Encoder.IsValidData(pre))
            {
                errors.Add("Prefix contains characters unsupported by Code 39 (allowed: A-Z, 0-9, - . $ / + % space).");
            }

            if (!Core.Code39Encoder.IsValidData(suf))
            {
                errors.Add("Suffix contains characters unsupported by Code 39 (allowed: A-Z, 0-9, - . $ / + % space).");
            }

            if (StartNumber < 0)
            {
                errors.Add("Start number cannot be negative.");
            }

            if (Quantity < 1 || Quantity > 10000)
            {
                errors.Add("Quantity must be between 1 and 10,000 labels.");
            }

            int digitSlots = MaxVolserLength - pre.Length - suf.Length;
            if (digitSlots > 0 && Quantity > 0)
            {
                long maxNumber = StartNumber + Quantity - 1;
                if (maxNumber.ToString().Length > digitSlots)
                {
                    errors.Add(string.Format(
                        "Ending number ({0}) does not fit in the remaining {1} digit slot(s). Reduce Start, Quantity, Prefix, or Suffix.",
                        maxNumber, digitSlots));
                }
            }

            if (FontScaling < 0.2 || FontScaling > 3.0)
            {
                errors.Add("Font scaling must be between 0.2 and 3.0.");
            }

            if (BarcodeScaling < 0.5 || BarcodeScaling > 1.3)
            {
                errors.Add("Barcode scaling must be between 0.5 and 1.3.");
            }

            if (HorizontalWhitespaceMm < 0.0 || HorizontalWhitespaceMm > 3.0)
            {
                errors.Add("Horizontal whitespace must be between 0.0 and 3.0 mm.");
            }

            return errors;
        }
    }
}
