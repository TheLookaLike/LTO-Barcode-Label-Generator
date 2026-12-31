using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using TapeLabelGenerator.Core;
using TapeLabelGenerator.Models;

namespace TapeLabelGenerator.Rendering
{
    public static class SheetRenderer
    {
        private const float PtToMm = 25.4f / 72.0f;

        /// <summary>
        /// Renders a full page onto a Graphics surface whose coordinates are in millimeters (top-left origin).
        /// Callers can transform the Graphics before calling (for screen preview zoom or 1:1 physical printing).
        /// </summary>
        public static void RenderPageInMillimeters(Graphics g, LabelDocumentLayout doc, int pageIndex, bool drawPageBorder)
        {
            if (doc == null || pageIndex < 0 || pageIndex >= doc.Pages.Count) return;

            LabelPageLayout page = doc.Pages[pageIndex];
            LabelSettings settings = doc.Settings;
            float pageW = (float)page.PageWidthMm;
            float pageH = (float)page.PageHeightMm;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // Paper background
            g.FillRectangle(Brushes.White, 0f, 0f, pageW, pageH);

            if (settings.DebugMode)
            {
                DrawDebugGrid(g, pageW, pageH);
            }

            for (int i = 0; i < page.Labels.Count; i++)
            {
                DrawLabel(g, doc, page.Labels[i], pageH);
            }

            if (!settings.HideInfoText && !doc.Template.IsSingleLabelPerPage)
            {
                DrawPageInfoText(g, doc, page, pageW, pageH);
            }

            if (drawPageBorder)
            {
                using (Pen borderPen = new Pen(Color.FromArgb(170, 170, 170), 0.35f))
                {
                    g.DrawRectangle(borderPen, 0f, 0f, pageW, pageH);
                }
            }
        }

        /// <summary>
        /// Renders a crisp zoomed-in preview of a single label (e.g. the first label) centered in the target rectangle.
        /// </summary>
        public static void RenderSingleLabelPreview(Graphics g, LabelDocumentLayout doc, Rectangle targetBounds)
        {
            if (doc == null || doc.Pages.Count == 0 || doc.Pages[0].Labels.Count == 0) return;

            LabelItemLayout item = doc.Pages[0].Labels[0];

            // Compute logical bounding box of this label in mm
            double boxX = Math.Min(item.OuterBoxXMm, item.TextStripXMm);
            double boxY = item.BarcodeBottomYMm;
            double boxW = Math.Max(item.OuterBoxWidthMm, item.TextStripWidthMm);
            double boxH = item.CellHeightMm + item.BarcodeHeightMm;

            // Add small breathing margin around label
            double padMm = 3.0;
            double totalW = boxW + padMm * 2.0;
            double totalH = boxH + padMm * 2.0;

            float scaleX = (targetBounds.Width - 20f) / (float)totalW;
            float scaleY = (targetBounds.Height - 20f) / (float)totalH;
            float scale = Math.Max(0.5f, Math.Min(scaleX, scaleY));

            float originX = targetBounds.Left + (targetBounds.Width - (float)totalW * scale) * 0.5f;
            float originY = targetBounds.Top + (targetBounds.Height - (float)totalH * scale) * 0.5f;

            GraphicsState saved = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                g.TranslateTransform(originX, originY);
                g.ScaleTransform(scale, scale);

                // Drop shadow for physical label card look
                using (SolidBrush shadow = new SolidBrush(Color.FromArgb(35, 0, 0, 0)))
                {
                    g.FillRectangle(shadow, (float)(padMm + 0.9), (float)(padMm + 0.9), (float)boxW, (float)boxH);
                }

                // White label stock background
                g.FillRectangle(Brushes.White, (float)padMm, (float)padMm, (float)boxW, (float)boxH);

                // Translate so PDF coords of this label map cleanly into [padMm .. padMm+boxW] x [padMm .. padMm+boxH]
                // In DrawLabel, gdiY = virtualPageH - pdfY.
                // We want pdfY = boxY + boxH (top of label) -> gdiY = padMm
                // So virtualPageH = boxY + boxH + padMm
                // And gdiX = pdfX - boxX + padMm
                g.TranslateTransform((float)(-boxX + padMm), 0f);
                float virtualPageH = (float)(boxY + boxH + padMm);

                DrawLabel(g, doc, item, virtualPageH);

                // Subtle dashed cut-outline if template doesn't draw an outer border
                if (!item.DrawOuterBorder)
                {
                    using (Pen dashed = new Pen(Color.FromArgb(180, 180, 180), 0.25f))
                    {
                        dashed.DashStyle = DashStyle.Dash;
                        g.DrawRectangle(dashed, (float)boxX, (float)padMm, (float)boxW, (float)boxH);
                    }
                }
            }
            finally
            {
                g.Restore(saved);
            }
        }

        public static Bitmap RenderPageToBitmap(LabelDocumentLayout doc, int pageIndex, float dpi)
        {
            LabelPageLayout page = doc.Pages[pageIndex];
            float pxPerMm = dpi / 25.4f;
            int widthPx = Math.Max(1, (int)Math.Ceiling(page.PageWidthMm * pxPerMm));
            int heightPx = Math.Max(1, (int)Math.Ceiling(page.PageHeightMm * pxPerMm));

            Bitmap bmp = new Bitmap(widthPx, heightPx);
            bmp.SetResolution(dpi, dpi);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.ScaleTransform(pxPerMm, pxPerMm);
                RenderPageInMillimeters(g, doc, pageIndex, false);
            }
            return bmp;
        }

        public static Bitmap RenderSingleLabelToBitmap(LabelDocumentLayout doc, int widthPx, int heightPx)
        {
            Bitmap bmp = new Bitmap(widthPx, heightPx);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(242, 245, 249));
                RenderSingleLabelPreview(g, doc, new Rectangle(0, 0, widthPx, heightPx));
            }
            return bmp;
        }

        private static void DrawLabel(Graphics g, LabelDocumentLayout doc, LabelItemLayout item, float pageHeightMm)
        {
            LabelSettings s = doc.Settings;

            // Outer cutting border
            if (item.DrawOuterBorder)
            {
                float topY = pageHeightMm - (float)(item.OuterBoxYMm + item.OuterBoxHeightMm);
                using (Pen outerPen = new Pen(Color.Black, 0.16f))
                {
                    g.DrawRectangle(outerPen, (float)item.OuterBoxXMm, topY, (float)item.OuterBoxWidthMm, (float)item.OuterBoxHeightMm);
                }
            }

            // Human-readable text area
            if (s.Scheme == ColorScheme.MonochromeWithComment)
            {
                DrawMonochromeCommentHeader(g, doc, item, pageHeightMm);
            }
            else
            {
                using (Pen cellPen = new Pen(Color.Black, 0.16f))
                {
                    for (int c = 0; c < item.Cells.Count; c++)
                    {
                        TextCellLayout cell = item.Cells[c];
                        float x = (float)cell.XMm;
                        float topY = pageHeightMm - (float)(cell.YMm + cell.HeightMm);
                        float w = (float)cell.WidthMm;
                        float h = (float)cell.HeightMm;

                        if (cell.BackgroundColor.R != 255 || cell.BackgroundColor.G != 255 || cell.BackgroundColor.B != 255)
                        {
                            using (SolidBrush fill = new SolidBrush(cell.BackgroundColor))
                            {
                                g.FillRectangle(fill, x, topY, w, h);
                            }
                        }

                        g.DrawRectangle(cellPen, x, topY, w, h);
                        DrawCenteredCellText(g, cell, x, topY, w, h, s.Orientation);
                    }
                }
            }

            // Barcode bars (sharp, no anti-aliasing blur on vertical edges)
            SmoothingMode prevSmooth = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            try
            {
                double barInsetBottom = 0.35;
                double barInsetTop = 0.25;
                double effBarBottom = item.BarcodeBottomYMm + barInsetBottom;
                double effBarH = Math.Max(2.0, item.BarcodeHeightMm - barInsetBottom - barInsetTop);
                float barTopY = pageHeightMm - (float)(effBarBottom + effBarH);
                float barH = (float)effBarH;
                for (int b = 0; b < item.Bars.Count; b++)
                {
                    BarcodeBar bar = item.Bars[b];
                    g.FillRectangle(Brushes.Black, (float)bar.XMm, barTopY, (float)bar.WidthMm, barH);
                }
            }
            finally
            {
                g.SmoothingMode = prevSmooth;
            }
        }

        private static void DrawMonochromeCommentHeader(Graphics g, LabelDocumentLayout doc, LabelItemLayout item, float pageHeightMm)
        {
            LabelSettings s = doc.Settings;
            float stripX = (float)item.TextStripXMm;
            float stripTopY = pageHeightMm - (float)(item.CellBottomYMm + item.CellHeightMm);
            float stripW = (float)item.TextStripWidthMm;
            float stripH = (float)item.CellHeightMm;

            float commentMm = Math.Min((float)(11.5 * s.FontScaling) * PtToMm, stripH * 0.80f);
            float volserMm = Math.Min((float)(9.77 * s.FontScaling) * PtToMm, stripH * 0.72f);
            float mediaMm = Math.Min((float)(11.5 * s.FontScaling) * PtToMm, stripH * 0.80f);

            using (Font commentFont = new Font("Arial", Math.Max(0.5f, commentMm), FontStyle.Bold, GraphicsUnit.World))
            using (Font volserFont = new Font("Arial", Math.Max(0.5f, volserMm), FontStyle.Regular, GraphicsUnit.World))
            using (Font mediaFont = new Font("Arial", Math.Max(0.5f, mediaMm), FontStyle.Bold, GraphicsUnit.World))
            using (StringFormat leftFmt = new StringFormat(StringFormatFlags.NoWrap))
            using (StringFormat rightFmt = new StringFormat(StringFormatFlags.NoWrap))
            {
                leftFmt.LineAlignment = StringAlignment.Center;
                leftFmt.Alignment = StringAlignment.Near;
                leftFmt.Trimming = StringTrimming.Character;

                rightFmt.LineAlignment = StringAlignment.Center;
                rightFmt.Alignment = StringAlignment.Far;

                string media = item.MediaType;
                float mediaW = string.IsNullOrEmpty(media) ? 0f : g.MeasureString(media, mediaFont).Width;
                float volserW = g.MeasureString(item.Volser, volserFont).Width;
                float rightEdge = stripX + stripW - 0.5f;

                if (!string.IsNullOrEmpty(media))
                {
                    RectangleF mediaRect = new RectangleF(rightEdge - mediaW - 0.5f, stripTopY, mediaW + 0.5f, stripH);
                    g.DrawString(media, mediaFont, Brushes.Black, mediaRect, rightFmt);
                }

                float volserRight = string.IsNullOrEmpty(media) ? rightEdge : (rightEdge - mediaW - 1.5f);
                RectangleF volserRect = new RectangleF(volserRight - volserW - 0.5f, stripTopY, volserW + 0.5f, stripH);
                g.DrawString(item.Volser, volserFont, Brushes.Black, volserRect, rightFmt);

                string comment = (s.Comment ?? string.Empty).Trim();
                float maxCommentW = Math.Max(0f, (volserRight - volserW - 2.0f) - (stripX + 0.5f));
                if (!string.IsNullOrEmpty(comment) && maxCommentW > 2f)
                {
                    RectangleF commentRect = new RectangleF(stripX + 0.5f, stripTopY, maxCommentW, stripH);
                    g.DrawString(comment, commentFont, Brushes.Black, commentRect, leftFmt);
                }
            }
        }

        private static void DrawCenteredCellText(Graphics g, TextCellLayout cell, float x, float topY, float w, float h, TextOrientation orientation)
        {
            float cx = x + w * 0.5f;
            float cy = topY + h * 0.5f;
            float emMm = Math.Max(0.4f, (float)cell.FontSizePt * PtToMm);

            GraphicsState saved = g.Save();
            try
            {
                g.TranslateTransform(cx, cy);
                switch (orientation)
                {
                    case TextOrientation.HorizontalBarcodeTop:
                        g.RotateTransform(180f);
                        break;
                    case TextOrientation.VerticalBarcodeRight:
                        g.RotateTransform(90f);
                        break;
                    case TextOrientation.VerticalBarcodeLeft:
                        g.RotateTransform(-90f);
                        break;
                }

                using (Font font = new Font("Arial", emMm, FontStyle.Bold, GraphicsUnit.World))
                using (StringFormat fmt = new StringFormat(StringFormat.GenericTypographic))
                {
                    fmt.Alignment = StringAlignment.Center;
                    fmt.LineAlignment = StringAlignment.Center;
                    fmt.FormatFlags = StringFormatFlags.NoClip | StringFormatFlags.NoWrap;
                    // Slight vertical nudge (+0.04 em) visually centers uppercase glyphs in Arial/Helvetica
                    g.DrawString(cell.Text, font, Brushes.Black, new PointF(0f, emMm * 0.04f), fmt);
                }
            }
            finally
            {
                g.Restore(saved);
            }
        }

        private static void DrawDebugGrid(Graphics g, float pageW, float pageH)
        {
            SmoothingMode prev = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            try
            {
                using (Pen minor = new Pen(Color.FromArgb(200, 200, 200), 0.10f))
                using (Pen major = new Pen(Color.FromArgb(140, 140, 140), 0.22f))
                {
                    for (int x = 0; x <= (int)Math.Ceiling(pageW); x++)
                    {
                        g.DrawLine((x % 10 == 0) ? major : minor, x, 0f, x, pageH);
                    }
                    for (int y = 0; y <= (int)Math.Ceiling(pageH); y++)
                    {
                        float gdiY = pageH - y;
                        g.DrawLine((y % 10 == 0) ? major : minor, 0f, gdiY, pageW, gdiY);
                    }
                }
            }
            finally
            {
                g.SmoothingMode = prev;
            }

            using (Font labelFont = new Font("Arial", 6.0f * PtToMm, FontStyle.Bold, GraphicsUnit.World))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(80, 80, 80)))
            {
                for (int x = 0; x <= (int)Math.Floor(pageW); x += 10)
                {
                    g.DrawString(x.ToString(), labelFont, brush, x + 0.4f, pageH - 2.6f);
                }
                for (int y = 10; y <= (int)Math.Floor(pageH); y += 10)
                {
                    g.DrawString(y.ToString(), labelFont, brush, 0.8f, pageH - y - 2.4f);
                }
            }
        }

        private static void DrawPageInfoText(Graphics g, LabelDocumentLayout doc, LabelPageLayout page, float pageW, float pageH)
        {
            LabelSettings s = doc.Settings;
            float fontMm = 5.0f * PtToMm;

            using (Font infoFont = new Font("Arial", fontMm, FontStyle.Regular, GraphicsUnit.World))
            {
                // Bottom-left: Page N
                g.DrawString(string.Format("Page {0}", page.PageNumber), infoFont, Brushes.Black, 10.0f, pageH - 7.8f);

                // Top-left: Timestamp | Comment
                string topLine = string.IsNullOrWhiteSpace(s.Comment)
                    ? doc.TimestampIso
                    : string.Format("{0} | {1}", doc.TimestampIso, s.Comment.Trim());
                g.DrawString(topLine, infoFont, Brushes.Black, 10.0f, (float)(6.2 + s.CommentOffsetMm));

                // Left margin rotated 90 deg CCW
                GraphicsState saved = g.Save();
                try
                {
                    g.TranslateTransform(4.2f, pageH - 25.0f);
                    g.RotateTransform(-90f);
                    g.DrawString("LTO Barcode-Label-Generator | Ahmed Samir - AM for Computers and Consulting | www.am4computers.com | info@am4computers.com", infoFont, Brushes.Black, 0f, 0f);
                }
                finally
                {
                    g.Restore(saved);
                }

                // Right margin rotated 90 deg CCW
                saved = g.Save();
                try
                {
                    g.TranslateTransform(pageW - 5.8f, pageH - 20.0f);
                    g.RotateTransform(-90f);
                    g.DrawString(LabelLayoutEngine.BuildAuditLine(doc), infoFont, Brushes.Black, 0f, 0f);
                }
                finally
                {
                    g.Restore(saved);
                }
            }
        }
    }
}
