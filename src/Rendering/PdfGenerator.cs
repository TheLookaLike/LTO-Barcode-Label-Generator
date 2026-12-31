using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using TapeLabelGenerator.Core;
using TapeLabelGenerator.Models;

namespace TapeLabelGenerator.Rendering
{
    public static class PdfGenerator
    {
        private const double MmToPt = 72.0 / 25.4;

        // Standard Adobe AFM glyph widths (in 1/1000 em) for Helvetica-Bold ASCII 32..126
        private static readonly int[] HelveticaBoldWidths = new int[]
        {
            278, 333, 474, 556, 556, 889, 722, 238, 333, 333, 389, 584, 278, 333, 278, 278, // 32..47  space ! " # $ % & ' ( ) * + , - . /
            556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 333, 333, 584, 584, 584, 611, // 48..63  0..9 : ; < = > ?
            975, 722, 722, 722, 722, 667, 611, 778, 722, 278, 556, 722, 611, 833, 722, 778, // 64..79  @ A..O
            667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 333, 278, 333, 584, 556, // 80..95  P..Z [ \ ] ^ _
            333, 556, 611, 556, 611, 556, 333, 611, 611, 278, 278, 556, 278, 889, 611, 611, // 96..111 ` a..o
            611, 611, 389, 556, 333, 611, 556, 778, 556, 556, 500, 389, 280, 389, 584       // 112..126 p..z { | } ~
        };

        // Standard Adobe AFM glyph widths (in 1/1000 em) for Helvetica Regular ASCII 32..126
        private static readonly int[] HelveticaWidths = new int[]
        {
            278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278,
            556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 278, 278, 584, 584, 584, 556,
            1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778,
            667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556,
            333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833, 556, 556,
            556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584
        };

        public static void GeneratePdf(LabelDocumentLayout doc, string filePath)
        {
            byte[] pdfBytes = GeneratePdfBytes(doc);
            File.WriteAllBytes(filePath, pdfBytes);
        }

        public static byte[] GeneratePdfBytes(LabelDocumentLayout doc)
        {
            Encoding latin1 = Encoding.GetEncoding(28591);
            List<byte[]> objects = new List<byte[]>();

            // Object 1: Catalog
            // Object 2: Pages
            // Object 3: Font /F1 (Helvetica)
            // Object 4: Font /F2 (Helvetica-Bold)
            // Object 5: Info dictionary
            // Objects 6.. : For each page -> Page dict, Content stream
            int pageCount = doc.Pages.Count;
            List<int> pageObjNums = new List<int>(pageCount);
            for (int i = 0; i < pageCount; i++)
            {
                pageObjNums.Add(6 + i * 2);
            }

            // Placeholder objects 1..5
            objects.Add(latin1.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));

            StringBuilder kidsSb = new StringBuilder();
            for (int i = 0; i < pageObjNums.Count; i++)
            {
                if (i > 0) kidsSb.Append(' ');
                kidsSb.Append(pageObjNums[i].ToString(CultureInfo.InvariantCulture));
                kidsSb.Append(" 0 R");
            }
            objects.Add(latin1.GetBytes(string.Format(
                CultureInfo.InvariantCulture,
                "<< /Type /Pages /Kids [ {0} ] /Count {1} >>",
                kidsSb.ToString(),
                pageCount)));

            objects.Add(latin1.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));
            objects.Add(latin1.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"));

            string title = EscapePdfString(string.Format("LTO Barcode Labels - {0}", doc.FirstVolser ?? ""));
            objects.Add(latin1.GetBytes(string.Format(
                CultureInfo.InvariantCulture,
                "<< /Title ({0}) /Author (Ahmed Samir - AM for Computers and Consulting) /Creator (LTO Barcode-Label-Generator - www.am4computers.com) /Producer (AM for Computers and Consulting - info@am4computers.com) >>",
                title)));

            for (int i = 0; i < pageCount; i++)
            {
                LabelPageLayout page = doc.Pages[i];
                int contentObjNum = 6 + i * 2 + 1;
                double wPt = page.PageWidthMm * MmToPt;
                double hPt = page.PageHeightMm * MmToPt;

                string pageDict = string.Format(
                    CultureInfo.InvariantCulture,
                    "<< /Type /Page /Parent 2 0 R /MediaBox [ 0 0 {0:0.###} {1:0.###} ] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {2} 0 R >>",
                    wPt, hPt, contentObjNum);
                objects.Add(latin1.GetBytes(pageDict));

                string streamText = BuildPageContentStream(doc, page);
                byte[] streamBytes = latin1.GetBytes(streamText);
                string header = string.Format(CultureInfo.InvariantCulture, "<< /Length {0} >>\nstream\n", streamBytes.Length);
                string footer = "\nendstream";

                byte[] headerBytes = latin1.GetBytes(header);
                byte[] footerBytes = latin1.GetBytes(footer);
                byte[] combined = new byte[headerBytes.Length + streamBytes.Length + footerBytes.Length];
                Buffer.BlockCopy(headerBytes, 0, combined, 0, headerBytes.Length);
                Buffer.BlockCopy(streamBytes, 0, combined, headerBytes.Length, streamBytes.Length);
                Buffer.BlockCopy(footerBytes, 0, combined, headerBytes.Length + streamBytes.Length, footerBytes.Length);
                objects.Add(combined);
            }

            using (MemoryStream ms = new MemoryStream())
            {
                WriteAscii(ms, "%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");

                List<long> offsets = new List<long>(objects.Count);
                for (int i = 0; i < objects.Count; i++)
                {
                    offsets.Add(ms.Position);
                    WriteAscii(ms, string.Format(CultureInfo.InvariantCulture, "{0} 0 obj\n", i + 1));
                    ms.Write(objects[i], 0, objects[i].Length);
                    WriteAscii(ms, "\nendobj\n");
                }

                long xrefPos = ms.Position;
                WriteAscii(ms, string.Format(CultureInfo.InvariantCulture, "xref\n0 {0}\n", objects.Count + 1));
                WriteAscii(ms, "0000000000 65535 f \n");
                for (int i = 0; i < offsets.Count; i++)
                {
                    WriteAscii(ms, string.Format(CultureInfo.InvariantCulture, "{0:0000000000} 00000 n \n", offsets[i]));
                }

                WriteAscii(ms, string.Format(
                    CultureInfo.InvariantCulture,
                    "trailer\n<< /Size {0} /Root 1 0 R /Info 5 0 R >>\nstartxref\n{1}\n%%EOF\n",
                    objects.Count + 1,
                    xrefPos));

                return ms.ToArray();
            }
        }

        private static string BuildPageContentStream(LabelDocumentLayout doc, LabelPageLayout page)
        {
            StringBuilder sb = new StringBuilder(32768);
            LabelSettings settings = doc.Settings;

            // 1. Optional debug millimeter grid (drawn beneath labels or over page; drawing first keeps barcode scannable, plus grid lines on edges)
            if (settings.DebugMode)
            {
                AppendDebugGrid(sb, page.PageWidthMm, page.PageHeightMm);
            }

            // 2. Labels
            for (int i = 0; i < page.Labels.Count; i++)
            {
                AppendLabel(sb, doc, page.Labels[i]);
            }

            // 3. Page info text (unless hidden or single-label-per-page)
            if (!settings.HideInfoText && !doc.Template.IsSingleLabelPerPage)
            {
                AppendPageInfoText(sb, doc, page);
            }

            return sb.ToString();
        }

        private static void AppendLabel(StringBuilder sb, LabelDocumentLayout doc, LabelItemLayout item)
        {
            LabelSettings s = doc.Settings;

            sb.Append("q\n");

            // Outer cutting border (for blank and OL173brd)
            if (item.DrawOuterBorder)
            {
                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "0 0 0 RG 0.4 w {0:0.###} {1:0.###} {2:0.###} {3:0.###} re S\n",
                    Pt(item.OuterBoxXMm), Pt(item.OuterBoxYMm), Pt(item.OuterBoxWidthMm), Pt(item.OuterBoxHeightMm));
            }

            // Human-readable text area
            if (s.Scheme == ColorScheme.MonochromeWithComment)
            {
                AppendMonochromeCommentHeader(sb, doc, item);
            }
            else
            {
                for (int c = 0; c < item.Cells.Count; c++)
                {
                    TextCellLayout cell = item.Cells[c];
                    double x = Pt(cell.XMm);
                    double y = Pt(cell.YMm);
                    double w = Pt(cell.WidthMm);
                    double h = Pt(cell.HeightMm);

                    // Fill background if not pure white
                    if (cell.BackgroundColor.R != 255 || cell.BackgroundColor.G != 255 || cell.BackgroundColor.B != 255)
                    {
                        sb.AppendFormat(
                            CultureInfo.InvariantCulture,
                            "{0:0.###} {1:0.###} {2:0.###} rg {3:0.###} {4:0.###} {5:0.###} {6:0.###} re f\n",
                            cell.BackgroundColor.R / 255.0,
                            cell.BackgroundColor.G / 255.0,
                            cell.BackgroundColor.B / 255.0,
                            x, y, w, h);
                    }

                    // Cell border
                    sb.AppendFormat(
                        CultureInfo.InvariantCulture,
                        "0 0 0 RG 0.45 w {0:0.###} {1:0.###} {2:0.###} {3:0.###} re S\n",
                        x, y, w, h);

                    // Centered rotated text inside cell
                    AppendCenteredCellText(sb, cell, s.Orientation);
                }
            }

            // Code 39 Barcode bars (small inset below text cells and above bottom cut border)
            sb.Append("0 0 0 rg\n");
            double barInsetBottom = 0.35;
            double barInsetTop = 0.25;
            double barY = Pt(item.BarcodeBottomYMm + barInsetBottom);
            double barH = Pt(Math.Max(2.0, item.BarcodeHeightMm - barInsetBottom - barInsetTop));
            for (int b = 0; b < item.Bars.Count; b++)
            {
                BarcodeBar bar = item.Bars[b];
                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "{0:0.###} {1:0.###} {2:0.###} {3:0.###} re f\n",
                    Pt(bar.XMm), barY, Pt(bar.WidthMm), barH);
            }

            sb.Append("Q\n");
        }

        private static void AppendMonochromeCommentHeader(StringBuilder sb, LabelDocumentLayout doc, LabelItemLayout item)
        {
            LabelSettings s = doc.Settings;
            double stripX = Pt(item.TextStripXMm);
            double stripY = Pt(item.CellBottomYMm);
            double stripW = Pt(item.TextStripWidthMm);
            double stripH = Pt(item.CellHeightMm);

            double commentFont = Math.Min(11.5 * s.FontScaling, stripH * 0.80);
            double volserFont = Math.Min(9.77 * s.FontScaling, stripH * 0.72);
            double mediaFont = Math.Min(11.5 * s.FontScaling, stripH * 0.80);

            string comment = (s.Comment ?? string.Empty).Trim();
            string volser = item.Volser;
            string media = item.MediaType;

            double mediaW = string.IsNullOrEmpty(media) ? 0.0 : MeasureTextPt(media, mediaFont, true);
            double volserW = MeasureTextPt(volser, volserFont, false);
            double gap = 5.0;

            double rightEdge = stripX + stripW - 1.5;
            double mediaX = rightEdge - mediaW;
            double volserX = string.IsNullOrEmpty(media) ? (rightEdge - volserW) : (mediaX - gap - volserW);

            // Fit comment in remaining left width
            double maxCommentW = Math.Max(0.0, (volserX - stripX) - 6.0);
            if (!string.IsNullOrEmpty(comment) && maxCommentW > 10.0)
            {
                while (comment.Length > 1 && MeasureTextPt(comment, commentFont, true) > maxCommentW)
                {
                    comment = comment.Substring(0, comment.Length - 1);
                }
                double cBaseline = stripY + (stripH - commentFont * 0.718) * 0.5;
                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "0 0 0 rg BT /F2 {0:0.###} Tf 1 0 0 1 {1:0.###} {2:0.###} Tm ({3}) Tj ET\n",
                    commentFont, stripX + 1.5, cBaseline, EscapePdfString(comment));
            }

            double vBaseline = stripY + (stripH - volserFont * 0.718) * 0.5;
            sb.AppendFormat(
                CultureInfo.InvariantCulture,
                "0 0 0 rg BT /F1 {0:0.###} Tf 1 0 0 1 {1:0.###} {2:0.###} Tm ({3}) Tj ET\n",
                volserFont, volserX, vBaseline, EscapePdfString(volser));

            if (!string.IsNullOrEmpty(media))
            {
                double mBaseline = stripY + (stripH - mediaFont * 0.718) * 0.5;
                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "0 0 0 rg BT /F2 {0:0.###} Tf 1 0 0 1 {1:0.###} {2:0.###} Tm ({3}) Tj ET\n",
                    mediaFont, mediaX, mBaseline, EscapePdfString(media));
            }
        }

        private static void AppendCenteredCellText(StringBuilder sb, TextCellLayout cell, TextOrientation orientation)
        {
            double cx = Pt(cell.XMm + cell.WidthMm * 0.5);
            double cy = Pt(cell.YMm + cell.HeightMm * 0.5);
            double fontPt = cell.FontSizePt;

            // Clamp font size gently if extremely scaled so glyph doesn't explode beyond 2x cell box
            double textWidthPt = MeasureTextPt(cell.Text, fontPt, true);
            double capHeightPt = fontPt * 0.718;

            string rotMatrix;
            switch (orientation)
            {
                case TextOrientation.HorizontalBarcodeTop:
                    rotMatrix = "-1 0 0 -1 0 0";
                    break;
                case TextOrientation.VerticalBarcodeRight:
                    rotMatrix = "0 -1 1 0 0 0";
                    break;
                case TextOrientation.VerticalBarcodeLeft:
                    rotMatrix = "0 1 -1 0 0 0";
                    break;
                default:
                    rotMatrix = "1 0 0 1 0 0";
                    break;
            }

            sb.AppendFormat(
                CultureInfo.InvariantCulture,
                "q 0 0 0 rg 1 0 0 1 {0:0.###} {1:0.###} cm {2} cm BT /F2 {3:0.###} Tf {4:0.###} {5:0.###} Td ({6}) Tj ET Q\n",
                cx, cy, rotMatrix, fontPt,
                -textWidthPt * 0.5, -capHeightPt * 0.5,
                EscapePdfString(cell.Text));
        }

        private static void AppendDebugGrid(StringBuilder sb, double pageWidthMm, double pageHeightMm)
        {
            sb.Append("q\n");
            double wPt = Pt(pageWidthMm);
            double hPt = Pt(pageHeightMm);

            // 1 mm minor grid lines
            sb.Append("0.78 0.78 0.78 RG 0.25 w\n");
            for (int x = 0; x <= (int)Math.Ceiling(pageWidthMm); x++)
            {
                if (x % 10 == 0) continue;
                double xPt = Pt(x);
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0:0.###} 0 m {0:0.###} {1:0.###} l S\n", xPt, hPt);
            }
            for (int y = 0; y <= (int)Math.Ceiling(pageHeightMm); y++)
            {
                if (y % 10 == 0) continue;
                double yPt = Pt(y);
                sb.AppendFormat(CultureInfo.InvariantCulture, "0 {0:0.###} m {1:0.###} {0:0.###} l S\n", yPt, wPt);
            }

            // 10 mm major grid lines
            sb.Append("0.55 0.55 0.55 RG 0.55 w\n");
            for (int x = 0; x <= (int)Math.Ceiling(pageWidthMm); x += 10)
            {
                double xPt = Pt(x);
                sb.AppendFormat(CultureInfo.InvariantCulture, "{0:0.###} 0 m {0:0.###} {1:0.###} l S\n", xPt, hPt);
            }
            for (int y = 0; y <= (int)Math.Ceiling(pageHeightMm); y += 10)
            {
                double yPt = Pt(y);
                sb.AppendFormat(CultureInfo.InvariantCulture, "0 {0:0.###} m {1:0.###} {0:0.###} l S\n", yPt, wPt);
            }

            // 10 mm coordinate labels
            sb.Append("0.30 0.30 0.30 rg\n");
            for (int x = 0; x <= (int)Math.Floor(pageWidthMm); x += 10)
            {
                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "BT /F2 6 Tf 1 0 0 1 {0:0.###} 3 Tm ({1}) Tj ET\n",
                    Pt(x) + 1.2, x);
            }
            for (int y = 10; y <= (int)Math.Floor(pageHeightMm); y += 10)
            {
                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "BT /F2 6 Tf 1 0 0 1 3 {0:0.###} Tm ({1}) Tj ET\n",
                    Pt(y) + 1.2, y);
            }

            sb.Append("Q\n");
        }

        private static void AppendPageInfoText(StringBuilder sb, LabelDocumentLayout doc, LabelPageLayout page)
        {
            LabelSettings s = doc.Settings;
            sb.Append("q 0 0 0 rg\n");

            // Bottom-left: Page N
            sb.AppendFormat(
                CultureInfo.InvariantCulture,
                "BT /F1 5 Tf 1 0 0 1 {0:0.###} {1:0.###} Tm (Page {2}) Tj ET\n",
                Pt(10.0), Pt(6.0), page.PageNumber);

            // Top-left: Timestamp | Comment (offset downward by CommentOffsetMm)
            string topLine = string.IsNullOrWhiteSpace(s.Comment)
                ? doc.TimestampIso
                : string.Format("{0} | {1}", doc.TimestampIso, s.Comment.Trim());
            double topY = Pt(page.PageHeightMm - 8.0 - s.CommentOffsetMm);
            sb.AppendFormat(
                CultureInfo.InvariantCulture,
                "BT /F1 5 Tf 1 0 0 1 {0:0.###} {1:0.###} Tm ({2}) Tj ET\n",
                Pt(10.0), topY, EscapePdfString(topLine));

            // Left margin rotated 90 deg CCW
            string creditLine = "LTO Barcode-Label-Generator | Ahmed Samir - AM for Computers and Consulting | www.am4computers.com | info@am4computers.com";
            sb.AppendFormat(
                CultureInfo.InvariantCulture,
                "BT /F1 5 Tf 0 1 -1 0 {0:0.###} {1:0.###} Tm ({2}) Tj ET\n",
                Pt(6.0), Pt(25.0), EscapePdfString(creditLine));

            // Right margin rotated 90 deg CCW: audit parameters
            string auditLine = LabelLayoutEngine.BuildAuditLine(doc);
            sb.AppendFormat(
                CultureInfo.InvariantCulture,
                "BT /F1 5 Tf 0 1 -1 0 {0:0.###} {1:0.###} Tm ({2}) Tj ET\n",
                Pt(page.PageWidthMm - 4.0), Pt(20.0), EscapePdfString(auditLine));

            sb.Append("Q\n");
        }

        private static double Pt(double mm)
        {
            return mm * MmToPt;
        }

        private static double MeasureTextPt(string text, double fontSizePt, bool bold)
        {
            if (string.IsNullOrEmpty(text)) return 0.0;
            int[] table = bold ? HelveticaBoldWidths : HelveticaWidths;
            double totalUnits = 0.0;
            for (int i = 0; i < text.Length; i++)
            {
                int code = text[i];
                if (code >= 32 && code <= 126)
                {
                    totalUnits += table[code - 32];
                }
                else
                {
                    totalUnits += 556;
                }
            }
            return (totalUnits / 1000.0) * fontSizePt;
        }

        private static string EscapePdfString(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            StringBuilder sb = new StringBuilder(text.Length + 8);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\\' || c == '(' || c == ')')
                {
                    sb.Append('\\');
                    sb.Append(c);
                }
                else if (c >= 32 && c <= 255)
                {
                    sb.Append(c);
                }
                else
                {
                    sb.Append('?');
                }
            }
            return sb.ToString();
        }

        private static void WriteAscii(Stream stream, string text)
        {
            byte[] bytes = Encoding.GetEncoding(28591).GetBytes(text);
            stream.Write(bytes, 0, bytes.Length);
        }
    }
}
