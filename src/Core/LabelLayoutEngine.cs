using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using TapeLabelGenerator.Models;

namespace TapeLabelGenerator.Core
{
    public sealed class TextCellLayout
    {
        public double XMm { get; set; }
        public double YMm { get; set; } // Bottom edge in PDF mm coordinates
        public double WidthMm { get; set; }
        public double HeightMm { get; set; }
        public string Text { get; set; }
        public Color BackgroundColor { get; set; }
        public bool IsMediaType { get; set; }
        public double FontSizePt { get; set; }
    }

    public sealed class LabelItemLayout
    {
        public int SequenceIndex { get; set; }
        public string Volser { get; set; }
        public string MediaType { get; set; }
        public string BarcodeData { get; set; }

        public double TextStripXMm { get; set; }
        public double TextStripWidthMm { get; set; }
        public double CellBottomYMm { get; set; }
        public double CellHeightMm { get; set; }

        public double BarcodeBottomYMm { get; set; }
        public double BarcodeHeightMm { get; set; }
        public double BarcodeSpanWidthMm { get; set; }

        public double OuterBoxXMm { get; set; }
        public double OuterBoxYMm { get; set; }
        public double OuterBoxWidthMm { get; set; }
        public double OuterBoxHeightMm { get; set; }
        public bool DrawOuterBorder { get; set; }

        public List<TextCellLayout> Cells { get; private set; }
        public List<BarcodeBar> Bars { get; private set; }

        public LabelItemLayout()
        {
            Cells = new List<TextCellLayout>();
            Bars = new List<BarcodeBar>();
        }
    }

    public sealed class LabelPageLayout
    {
        public int PageNumber { get; set; } // 1-based
        public double PageWidthMm { get; set; }
        public double PageHeightMm { get; set; }
        public List<LabelItemLayout> Labels { get; private set; }

        public LabelPageLayout()
        {
            Labels = new List<LabelItemLayout>();
        }
    }

    public sealed class LabelDocumentLayout
    {
        public LabelSettings Settings { get; set; }
        public LabelTemplate Template { get; set; }
        public string DocumentId { get; set; }
        public string TimestampIso { get; set; }
        public string FirstVolser { get; set; }
        public List<LabelPageLayout> Pages { get; private set; }

        public LabelDocumentLayout()
        {
            Pages = new List<LabelPageLayout>();
        }

        public string DefaultPdfFileName
        {
            get
            {
                string safe = string.IsNullOrEmpty(FirstVolser) ? "labels" : FirstVolser.Replace(" ", "_").Replace("/", "_");
                return string.Format("lto{0}.pdf", safe);
            }
        }
    }

    public static class LabelLayoutEngine
    {
        private const double BaseBarcodeSpanMm = 65.04;
        private const double ReferenceCellHeightMm = 5.20;
        private const double ReferenceFontSizePt = 15.035;

        public static string FormatVolser(LabelSettings settings, int offsetIndex, out int prefixLen, out int suffixLen)
        {
            int maxLen = settings.MaxVolserLength;
            string pre = (settings.Prefix ?? string.Empty).ToUpperInvariant();
            string suf = (settings.Suffix ?? string.Empty).ToUpperInvariant();

            if (pre.Length + suf.Length >= maxLen)
            {
                string combined = pre + suf;
                if (combined.Length > maxLen)
                {
                    combined = combined.Substring(0, maxLen);
                }
                prefixLen = Math.Min(pre.Length, combined.Length);
                suffixLen = Math.Max(0, combined.Length - prefixLen);
                return combined;
            }

            int digitSlots = maxLen - pre.Length - suf.Length;
            long num = settings.StartNumber + offsetIndex;
            string numStr = num.ToString(CultureInfo.InvariantCulture);
            if (numStr.Length < digitSlots)
            {
                numStr = numStr.PadLeft(digitSlots, '0');
            }
            else if (numStr.Length > digitSlots)
            {
                numStr = numStr.Substring(numStr.Length - digitSlots);
            }

            prefixLen = pre.Length;
            suffixLen = suf.Length;
            return pre + numStr + suf;
        }

        public static LabelDocumentLayout BuildDocument(LabelSettings settings)
        {
            LabelTemplate template = LabelTemplate.FindById(settings.TemplateId);
            LabelDocumentLayout doc = new LabelDocumentLayout
            {
                Settings = settings.Clone(),
                Template = template,
                DocumentId = Guid.NewGuid().ToString("N").Substring(0, 12).ToUpperInvariant(),
                TimestampIso = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture)
            };

            int perPage = template.LabelsPerPage;
            int totalLabels = Math.Max(1, settings.Quantity);
            int totalPages = (totalLabels + perPage - 1) / perPage;

            // Compute hwts adjustment relative to calibrated 0.5 mm baseline
            double hwts = Math.Max(0.0, Math.Min(3.0, settings.HorizontalWhitespaceMm));
            double hwtsDelta = template.SupportsHorizontalWhitespace ? (hwts - 0.5) : 0.0;

            double cellHeight = Math.Max(2.2, template.CellHeightAtDefaultHwtsMm - hwtsDelta * 0.5);
            double barcodeHeight = Math.Max(4.0, template.BarcodeHeightAtDefaultHwtsMm - hwtsDelta * 0.5);

            // Base font size scales proportionally with cell height and user fsca
            double baseFontPt = ReferenceFontSizePt * (cellHeight / ReferenceCellHeightMm) * settings.FontScaling;
            double mediaTypeRatio = (settings.Orientation == TextOrientation.VerticalBarcodeRight ||
                                     settings.Orientation == TextOrientation.VerticalBarcodeLeft)
                                     ? 0.60 : 0.70;
            double mediaFontPt = baseFontPt * mediaTypeRatio;

            double barcodeSpan = BaseBarcodeSpanMm * settings.BarcodeScaling;
            double stripWidth = template.TextStripWidthMm;

            int labelIndex = 0;
            for (int p = 0; p < totalPages; p++)
            {
                LabelPageLayout page = new LabelPageLayout
                {
                    PageNumber = p + 1,
                    PageWidthMm = template.PageWidthMm,
                    PageHeightMm = template.PageHeightMm
                };

                for (int slot = 0; slot < perPage && labelIndex < totalLabels; slot++, labelIndex++)
                {
                    int col = slot / template.Rows;
                    int row = slot % template.Rows;

                    int prefixLen, suffixLen;
                    string volser = FormatVolser(settings, labelIndex, out prefixLen, out suffixLen);
                    if (labelIndex == 0)
                    {
                        doc.FirstVolser = volser;
                    }

                    string mediaType = settings.HasMediaType ? settings.TapeTypeCode.ToUpperInvariant() : string.Empty;
                    string barcodeData = volser + mediaType;

                    double textStripX = template.ColumnTextStripXMm[col] + settings.HorizontalOffsetMm;
                    double cellBottomY = template.RowCellYStartMm + row * template.RowStepMm + settings.VerticalOffsetMm;
                    double barcodeBottomY = cellBottomY - barcodeHeight;

                    double outerBoxX = textStripX + template.OuterBoxXOffsetMm;
                    double outerBoxY = barcodeBottomY;
                    double outerBoxW = template.OuterBoxWidthMm;
                    double outerBoxH = barcodeHeight + cellHeight;

                    LabelItemLayout item = new LabelItemLayout
                    {
                        SequenceIndex = labelIndex,
                        Volser = volser,
                        MediaType = mediaType,
                        BarcodeData = barcodeData,
                        TextStripXMm = textStripX,
                        TextStripWidthMm = stripWidth,
                        CellBottomYMm = cellBottomY,
                        CellHeightMm = cellHeight,
                        BarcodeBottomYMm = barcodeBottomY,
                        BarcodeHeightMm = barcodeHeight,
                        BarcodeSpanWidthMm = barcodeSpan,
                        OuterBoxXMm = outerBoxX,
                        OuterBoxYMm = outerBoxY,
                        OuterBoxWidthMm = outerBoxW,
                        OuterBoxHeightMm = outerBoxH,
                        DrawOuterBorder = template.DrawOuterBorder
                    };

                    // Build human-readable cells
                    if (settings.Scheme != ColorScheme.MonochromeWithComment)
                    {
                        int cellCount = volser.Length + (settings.HasMediaType ? 1 : 0);
                        double cellW = stripWidth / cellCount;

                        for (int c = 0; c < volser.Length; c++)
                        {
                            bool isPrefix = c < prefixLen;
                            bool isSuffix = c >= (volser.Length - suffixLen);
                            Color bg = ColorPalette.GetCharacterColor(volser[c], settings.Scheme, isPrefix, isSuffix, settings);

                            item.Cells.Add(new TextCellLayout
                            {
                                XMm = textStripX + c * cellW,
                                YMm = cellBottomY,
                                WidthMm = cellW,
                                HeightMm = cellHeight,
                                Text = volser[c].ToString(),
                                BackgroundColor = bg,
                                IsMediaType = false,
                                FontSizePt = baseFontPt
                            });
                        }

                        if (settings.HasMediaType)
                        {
                            item.Cells.Add(new TextCellLayout
                            {
                                XMm = textStripX + volser.Length * cellW,
                                YMm = cellBottomY,
                                WidthMm = cellW,
                                HeightMm = cellHeight,
                                Text = mediaType,
                                BackgroundColor = Color.White,
                                IsMediaType = true,
                                FontSizePt = mediaFontPt
                            });
                        }
                    }

                    // Build barcode bars centered horizontally within the 70 mm text strip
                    double barcodeStartX = textStripX + (stripWidth - barcodeSpan) * 0.5;
                    List<BarcodeBar> bars = Code39Encoder.EncodeToBars(barcodeData, settings.IncludeCheckDigit, barcodeStartX, barcodeSpan);
                    item.Bars.AddRange(bars);

                    page.Labels.Add(item);
                }

                doc.Pages.Add(page);
            }

            return doc;
        }

        public static string BuildAuditLine(LabelDocumentLayout doc)
        {
            LabelSettings s = doc.Settings;
            string oriStr;
            switch (s.Orientation)
            {
                case TextOrientation.HorizontalBarcodeTop: oriStr = "horizontal (barcode on top)"; break;
                case TextOrientation.VerticalBarcodeRight: oriStr = "vertical (barcode on right)"; break;
                case TextOrientation.VerticalBarcodeLeft: oriStr = "vertical (barcode on left)"; break;
                default: oriStr = "horizontal (barcode on bottom)"; break;
            }

            string schemeStr;
            switch (s.Scheme)
            {
                case ColorScheme.MonochromeWithComment: schemeStr = "monochrome with comment"; break;
                case ColorScheme.FullColors: schemeStr = "full colors"; break;
                case ColorScheme.OnlyColoredNumbers: schemeStr = "only colored numbers"; break;
                default: schemeStr = "monochrome"; break;
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "ID: {0} | TS: {1} | LIB: {2} | Tape type: {3} | P: {4} | S: {5} | Start: {6} | Qty: {7} | {8} | Orientation: {9} | Fontscaling: {10:0.##} | Barcodescaling: {11:0.##} | {12} | Label type: {13} | H-Offset: {14:0.##} | V-Offset: {15:0.##} | H-Whitespace: {16:0.##}",
                doc.DocumentId,
                doc.TimestampIso,
                s.Library == LibraryType.Qualstar ? "QUALSTAR" : "IBM",
                s.TapeTypeCode,
                s.Prefix,
                s.Suffix,
                s.StartNumber,
                s.Quantity,
                s.IncludeCheckDigit ? "checkdigit" : "no checkdigit",
                oriStr,
                s.FontScaling,
                s.BarcodeScaling,
                schemeStr,
                doc.Template.Id,
                s.HorizontalOffsetMm,
                s.VerticalOffsetMm,
                s.HorizontalWhitespaceMm);
        }
    }
}
