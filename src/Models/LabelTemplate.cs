using System;

namespace TapeLabelGenerator.Models
{
    public sealed class LabelTemplate
    {
        public string Id { get; private set; }
        public string DisplayName { get; private set; }
        public string PaperFormatName { get; private set; }
        public double PageWidthMm { get; private set; }
        public double PageHeightMm { get; private set; }
        public int Columns { get; private set; }
        public int Rows { get; private set; }
        public double[] ColumnTextStripXMm { get; private set; }
        public double RowCellYStartMm { get; private set; }
        public double RowStepMm { get; private set; }
        public double TextStripWidthMm { get; private set; }
        public double CellHeightAtDefaultHwtsMm { get; private set; }
        public double BarcodeHeightAtDefaultHwtsMm { get; private set; }
        public bool SupportsHorizontalWhitespace { get; private set; }
        public bool DrawOuterBorder { get; private set; }
        public double OuterBoxXOffsetMm { get; private set; }
        public double OuterBoxWidthMm { get; private set; }
        public bool IsSingleLabelPerPage { get; private set; }

        public int LabelsPerPage
        {
            get { return Columns * Rows; }
        }

        public LabelTemplate(
            string id,
            string displayName,
            string paperFormatName,
            double pageWidthMm,
            double pageHeightMm,
            int columns,
            int rows,
            double[] columnTextStripXMm,
            double rowCellYStartMm,
            double rowStepMm,
            double cellHeightAtDefaultHwtsMm,
            double barcodeHeightAtDefaultHwtsMm,
            bool supportsHorizontalWhitespace,
            bool drawOuterBorder,
            double outerBoxXOffsetMm,
            double outerBoxWidthMm,
            bool isSingleLabelPerPage)
        {
            Id = id;
            DisplayName = displayName;
            PaperFormatName = paperFormatName;
            PageWidthMm = pageWidthMm;
            PageHeightMm = pageHeightMm;
            Columns = columns;
            Rows = rows;
            ColumnTextStripXMm = columnTextStripXMm;
            RowCellYStartMm = rowCellYStartMm;
            RowStepMm = rowStepMm;
            TextStripWidthMm = 70.0;
            CellHeightAtDefaultHwtsMm = cellHeightAtDefaultHwtsMm;
            BarcodeHeightAtDefaultHwtsMm = barcodeHeightAtDefaultHwtsMm;
            SupportsHorizontalWhitespace = supportsHorizontalWhitespace;
            DrawOuterBorder = drawOuterBorder;
            OuterBoxXOffsetMm = outerBoxXOffsetMm;
            OuterBoxWidthMm = outerBoxWidthMm;
            IsSingleLabelPerPage = isSingleLabelPerPage;
        }

        public override string ToString()
        {
            return DisplayName;
        }

        // All 13 stock label templates matching tapelabel.de's exact PDF millimeter geometry (at hwts = 0.5 mm)
        public static readonly LabelTemplate[] All = new LabelTemplate[]
        {
            new LabelTemplate(
                "blank", "blank", "A4",
                210.0, 297.0, 2, 16,
                new double[] { 29.25, 107.75 },
                26.30, 16.50, 5.20, 11.30,
                false, true, -4.25, 78.50, false),

            new LabelTemplate(
                "blanknobrd", "blank without border lines (A4)", "A4",
                210.0, 297.0, 2, 16,
                new double[] { 29.25, 107.75 },
                26.30, 16.50, 5.20, 11.30,
                false, false, -4.25, 78.50, false),

            new LabelTemplate(
                "OL173", "Avery 6571/6577 and OL173 (Letter)", "Letter",
                215.9, 279.4, 2, 16,
                new double[] { 24.47, 121.43 },
                23.75, 15.88, 4.08, 11.30,
                true, false, -3.10, 76.20, false),

            new LabelTemplate(
                "OL173brd", "Avery 6571/6577 and OL173 (Letter) with border lines", "Letter",
                215.9, 279.4, 2, 16,
                new double[] { 24.47, 121.43 },
                23.75, 15.88, 4.08, 11.30,
                true, true, -3.10, 76.20, false),

            new LabelTemplate(
                "3484", "Avery 3484 and Unistat 73484 (A4)", "A4",
                210.0, 297.0, 2, 14,
                new double[] { 17.50, 122.50 },
                30.75, 18.50, 5.50, 11.30,
                true, false, -4.25, 78.50, false),

            new LabelTemplate(
                "5161", "Avery 5161", "Letter",
                215.9, 279.4, 2, 10,
                new double[] { 18.98, 125.34 },
                24.10, 25.40, 4.79, 11.30,
                true, false, -4.25, 78.50, false),

            new LabelTemplate(
                "5162", "Avery 5162", "Letter",
                215.9, 279.4, 2, 7,
                new double[] { 19.67, 126.04 },
                33.75, 33.86, 4.78, 11.30,
                true, false, -4.25, 78.50, false),

            new LabelTemplate(
                "L5366", "Avery L5366 (Letter)", "Letter",
                215.9, 279.4, 2, 15,
                new double[] { 22.31, 123.59 },
                24.04, 16.94, 4.79, 11.30,
                true, false, -4.25, 78.50, false),

            new LabelTemplate(
                "L7162", "Avery Zweckform L7162 (A4)", "A4",
                210.0, 297.0, 2, 16,
                new double[] { 19.25, 120.85 },
                24.20, 16.95, 4.80, 11.30,
                true, false, -4.25, 78.50, false),

            new LabelTemplate(
                "4459", "Avery Zweckform 3420 and Herma 4459/4611", "A4",
                210.0, 297.0, 3, 17,
                new double[] { 0.00, 70.00, 140.00 },
                16.00, 16.93, 4.78, 11.65,
                true, false, 0.00, 70.00, false),

            new LabelTemplate(
                "NETC", "Netc #749303-12301 (#749303-12334, Letter)", "Letter",
                215.9, 279.4, 2, 10,
                new double[] { 24.12, 122.54 },
                32.10, 24.55, 4.61, 11.30,
                true, false, -4.25, 78.50, false),

            new LabelTemplate(
                "OLPP", "one label per page", "Custom (78.5 x 16.5 mm)",
                78.5, 16.5, 1, 1,
                new double[] { 4.25 },
                11.30, 16.50, 5.20, 11.30,
                false, false, -4.25, 78.50, true),

            new LabelTemplate(
                "OLPP2", "one label per page for 80 mm x 17 mm labels (78.5 x 16.5 mm centered)", "Custom (80 x 17 mm)",
                80.0, 17.0, 1, 1,
                new double[] { 5.00 },
                11.55, 16.50, 5.20, 11.30,
                false, false, -4.25, 78.50, true)
        };

        public static LabelTemplate FindById(string id)
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (string.Equals(All[i].Id, id, StringComparison.OrdinalIgnoreCase))
                {
                    return All[i];
                }
            }
            return All[0];
        }
    }

    public sealed class SupportedLabelInfo
    {
        public string LabelType { get; private set; }
        public string SheetFormat { get; private set; }
        public string LabelsPerSheet { get; private set; }
        public string Dimensions { get; private set; }
        public string Description { get; private set; }
        public string TemplateId { get; private set; }
        public string TemplateName { get; private set; }
        public double? RecommendedVOffset { get; private set; }
        public double? RecommendedHwts { get; private set; }

        public SupportedLabelInfo(
            string labelType,
            string sheetFormat,
            string labelsPerSheet,
            string dimensions,
            string description,
            string templateId,
            string templateName,
            double? recommendedVOffset,
            double? recommendedHwts)
        {
            LabelType = labelType;
            SheetFormat = sheetFormat;
            LabelsPerSheet = labelsPerSheet;
            Dimensions = dimensions;
            Description = description;
            TemplateId = templateId;
            TemplateName = templateName;
            RecommendedVOffset = recommendedVOffset;
            RecommendedHwts = recommendedHwts;
        }

        public static readonly SupportedLabelInfo[] All = new SupportedLabelInfo[]
        {
            new SupportedLabelInfo("Avery Zweckform L4775", "A4", "32", "210 x 297 mm", "Heavy Duty Polyester Labels, weatherproof and durable between -20°C and +80°C.", "blank", "blank / blanknobrd", null, null),
            new SupportedLabelInfo("Avery Zweckform L7162", "A4", "32", "99.1 mm x 33.9 mm", "Paper labels, use at your own risk!", "L7162", "Avery Zweckform L7162 (A4)", null, null),
            new SupportedLabelInfo("Avery Zweckform 3420", "A4", "51", "70 x 16.9 mm", "Paper labels, use at your own risk!", "4459", "Avery Zweckform 3420 and Herma 4459/4611", null, null),
            new SupportedLabelInfo("Herma 4459", "A4", "51", "70 x 16.9 mm", "Paper labels, use at your own risk!", "4459", "Avery Zweckform 3420 and Herma 4459/4611", null, null),
            new SupportedLabelInfo("Herma 4611", "A4", "51", "70 x 16.9 mm", "Paper labels, use at your own risk!", "4459", "Avery Zweckform 3420 and Herma 4459/4611", null, null),
            new SupportedLabelInfo("Avery 3484 + Unistat 73484", "A4", "32 (28)", "105 x 37 mm", "Use vertical offset=1 and horizontal whitespace=1 as a starting point. Paper labels, use at your own risk!", "3484", "Avery 3484 and Unistat 73484 (A4)", 1.0, 1.0),
            new SupportedLabelInfo("Avery 6571 + 6577", "Letter", "32", "3\" x 0.625\"", "White durable", "OL173", "Avery 6571/6577 and OL173 (Letter)", null, null),
            new SupportedLabelInfo("Avery 5161", "Letter", "20", "4\" x 1\"", "Paper labels, use at your own risk!", "5161", "Avery 5161", null, null),
            new SupportedLabelInfo("Onlinelabels OL173LP", "Letter", "32", "3\" x 0.625\"", "Weatherproof polyester", "OL173", "Avery 6571/6577 and OL173 (Letter)", null, null),
            new SupportedLabelInfo("Avery 5366", "Letter", "30", "3.4375\" x 2/3\"", "Paper labels, use at your own risk!", "L5366", "Avery L5366 (Letter)", null, null),
            new SupportedLabelInfo("Netc #749303-12301 (#749303-12334)", "Letter", "20", "3.1\" x 0.66\"", "Dedicated LTO tape label stock", "NETC", "Netc #749303-12301 (#749303-12334, Letter)", null, null),
            new SupportedLabelInfo("Avery 5162", "Letter", "14", "4\" x 1.33\"", "Paper labels, use at your own risk!", "5162", "Avery 5162", null, null)
        };
    }
}
