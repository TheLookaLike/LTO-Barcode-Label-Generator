using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using TapeLabelGenerator.Core;
using TapeLabelGenerator.Models;
using TapeLabelGenerator.Rendering;

namespace TapeLabelGenerator.UI
{
    internal sealed class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }

    public sealed class MainForm : Form
    {
        private readonly LabelSettings _settings = new LabelSettings();
        private LabelDocumentLayout _currentDoc;
        private int _currentPageIndex = 0;
        private bool _isLoadingUi = false;

        // Form controls
        private TextBox _txtComment;
        private NumericUpDown _numCommentOffset;
        private ComboBox _cmbLibrary;
        private ComboBox _cmbTapeType;
        private TextBox _txtPrefix;
        private TextBox _txtSuffix;
        private Label _lblPrefixHint;
        private Label _lblSuffixHint;
        private Label _lblStartHint;
        private NumericUpDown _numStart;
        private NumericUpDown _numQuantity;
        private CheckBox _chkCheckDigit;

        private RadioButton _radOriH;
        private RadioButton _radOriH2;
        private RadioButton _radOriV;
        private RadioButton _radOriV2;
        private NumericUpDown _numFontScale;
        private NumericUpDown _numBarcodeScale;

        private RadioButton _radClrMono;
        private RadioButton _radClrMonc;
        private RadioButton _radClrTov;
        private RadioButton _radClrTov2;
        private CheckBox _chkPrefixColor;
        private Button _btnPrefixColor;
        private TextBox _txtPrefixHex;
        private CheckBox _chkSuffixColor;
        private Button _btnSuffixColor;
        private TextBox _txtSuffixHex;

        private ComboBox _cmbTemplate;
        private NumericUpDown _numHOffset;
        private NumericUpDown _numVOffset;
        private NumericUpDown _numHWhitespace;
        private CheckBox _chkDebugMode;
        private CheckBox _chkHideInfo;
        private CheckBox _chkOpenAfterSave;

        // Preview controls
        private Label _lblStatusBanner;
        private BufferedPanel _pnlSinglePreview;
        private BufferedPanel _pnlSheetPreview;
        private Button _btnPrevPage;
        private Button _btnNextPage;
        private Label _lblPageIndicator;
        private Label _lblTemplateMeta;
        private Button _btnGeneratePdf;
        private Button _btnPrint;
        private Button _btnExportPng;

        // Printing state
        private int _printPageCursor = 0;

        public MainForm()
        {
            Text = "LTO Barcode-Label-Generator — AM for Computers and Consulting";
            Size = new Size(1260, 900);
            MinimumSize = new Size(1060, 750);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(245, 247, 250);

            BuildLayout();
            LoadSettingsIntoControls();
            RebuildPreview();
        }

        private void BuildLayout()
        {
            // Top Header Bar
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.FromArgb(32, 62, 95),
                Padding = new Padding(16, 8, 14, 8)
            };

            Label lblTitle = new Label
            {
                Text = "LTO Barcode-Label-Generator",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 14f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(16, 6)
            };

            Label lblSubtitle = new Label
            {
                Text = "LTO Ultrium Tape Barcode Labels  •  Vector PDF && Direct 1:1 Print  •  AM for Computers and Consulting",
                ForeColor = Color.FromArgb(204, 221, 238),
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = true,
                Location = new Point(18, 33)
            };

            FlowLayoutPanel headerButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Padding = new Padding(0, 5, 0, 0),
                BackColor = Color.Transparent
            };

            Button btnSupported = new Button
            {
                Text = "Supported Labels...",
                Width = 140,
                Height = 30,
                Margin = new Padding(0, 0, 8, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 88, 128),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnSupported.FlatAppearance.BorderColor = Color.FromArgb(120, 155, 190);
            btnSupported.Click += OnSupportedLabelsClick;

            Button btnReset = new Button
            {
                Text = "Reset Defaults",
                Width = 108,
                Height = 30,
                Margin = new Padding(0, 0, 8, 0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 88, 128),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnReset.FlatAppearance.BorderColor = Color.FromArgb(120, 155, 190);
            btnReset.Click += OnResetDefaultsClick;

            Button btnAbout = new Button
            {
                Text = "About",
                Width = 74,
                Height = 30,
                Margin = new Padding(0),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(52, 88, 128),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            btnAbout.FlatAppearance.BorderColor = Color.FromArgb(120, 155, 190);
            btnAbout.Click += OnAboutClick;

            headerButtons.Controls.Add(btnSupported);
            headerButtons.Controls.Add(btnReset);
            headerButtons.Controls.Add(btnAbout);

            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSubtitle);
            header.Controls.Add(headerButtons);

            // Bottom Contact / Branding Footer Bar
            Panel contactBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                BackColor = Color.FromArgb(236, 241, 247),
                Padding = new Padding(12, 4, 12, 3)
            };

            FlowLayoutPanel contactFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                BackColor = Color.Transparent
            };

            Font footerFont = new Font("Segoe UI", 8.5f, FontStyle.Regular);
            Font footerBold = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            Color footerText = Color.FromArgb(50, 62, 78);

            contactFlow.Controls.Add(new Label { Text = "Ahmed Samir", Font = footerBold, ForeColor = footerText, AutoSize = true, Margin = new Padding(0, 2, 4, 0) });
            contactFlow.Controls.Add(new Label { Text = "|  AM for Computers and Consulting  |", Font = footerFont, ForeColor = footerText, AutoSize = true, Margin = new Padding(0, 2, 6, 0) });

            LinkLabel lnkWeb = new LinkLabel { Text = "www.am4computers.com", Font = footerFont, AutoSize = true, Margin = new Padding(0, 2, 6, 0), LinkColor = Color.FromArgb(25, 95, 175) };
            lnkWeb.LinkClicked += delegate { OpenExternalLink("https://www.am4computers.com"); };
            contactFlow.Controls.Add(lnkWeb);

            contactFlow.Controls.Add(new Label { Text = "|", Font = footerFont, ForeColor = footerText, AutoSize = true, Margin = new Padding(0, 2, 6, 0) });

            LinkLabel lnkEmail = new LinkLabel { Text = "info@am4computers.com", Font = footerFont, AutoSize = true, Margin = new Padding(0, 2, 0, 0), LinkColor = Color.FromArgb(25, 95, 175) };
            lnkEmail.LinkClicked += delegate { OpenExternalLink("mailto:info@am4computers.com"); };
            contactFlow.Controls.Add(lnkEmail);

            contactBar.Controls.Add(contactFlow);

            // Main SplitContainer (configure sizes safely inside BeginInit/EndInit)
            SplitContainer split = new SplitContainer();
            ((System.ComponentModel.ISupportInitialize)split).BeginInit();
            split.SuspendLayout();
            split.Dock = DockStyle.Fill;
            split.Size = new Size(1240, 760);
            split.SplitterWidth = 6;
            split.Panel1MinSize = 480;
            split.Panel2MinSize = 360;
            split.SplitterDistance = 585;

            BuildLeftFormPane(split.Panel1);
            BuildRightPreviewPane(split.Panel2);

            ((System.ComponentModel.ISupportInitialize)split).EndInit();
            split.ResumeLayout(false);

            Controls.Add(split);
            Controls.Add(header);
            Controls.Add(contactBar);
        }

        private void BuildLeftFormPane(SplitterPanel panel)
        {
            panel.BackColor = Color.FromArgb(245, 247, 250);

            // Bottom action bar (pinned)
            Panel actionBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 70,
                BackColor = Color.FromArgb(232, 239, 247),
                Padding = new Padding(12, 4, 12, 6)
            };

            _chkOpenAfterSave = new CheckBox
            {
                Text = "Open PDF automatically after saving",
                Checked = true,
                AutoSize = true,
                Location = new Point(14, 5)
            };

            _btnGeneratePdf = new Button
            {
                Text = "Generate PDF...",
                Location = new Point(14, 28),
                Size = new Size(185, 34),
                BackColor = Color.FromArgb(30, 102, 178),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnGeneratePdf.FlatAppearance.BorderSize = 0;
            _btnGeneratePdf.Click += OnGeneratePdfClick;

            _btnPrint = new Button
            {
                Text = "Print Directly...",
                Location = new Point(208, 28),
                Size = new Size(140, 34),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnPrint.FlatAppearance.BorderColor = Color.FromArgb(140, 165, 195);
            _btnPrint.Click += OnPrintClick;

            _btnExportPng = new Button
            {
                Text = "Export Sheet PNG...",
                Location = new Point(356, 28),
                Size = new Size(150, 34),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            _btnExportPng.FlatAppearance.BorderColor = Color.FromArgb(140, 165, 195);
            _btnExportPng.Click += OnExportPngClick;

            actionBar.Controls.Add(_chkOpenAfterSave);
            actionBar.Controls.Add(_btnGeneratePdf);
            actionBar.Controls.Add(_btnPrint);
            actionBar.Controls.Add(_btnExportPng);

            // Scrollable form container
            Panel scrollHost = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(8, 6, 8, 6)
            };

            FlowLayoutPanel stack = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Location = new Point(8, 6)
            };

            stack.Controls.Add(BuildContentGroupBox());
            stack.Controls.Add(BuildAppearanceGroupBox());
            stack.Controls.Add(BuildTemplateGroupBox());

            scrollHost.Controls.Add(stack);

            panel.Controls.Add(scrollHost);
            panel.Controls.Add(actionBar);
        }

        private GroupBox BuildContentGroupBox()
        {
            GroupBox grp = CreateSectionGroupBox("1. Label Content && Sequence", 542, 236);
            int y = 21;
            Font regular = new Font("Segoe UI", 9f, FontStyle.Regular);

            // Comment
            AddFieldLabel(grp, "Comment", 12, y + 3);
            _txtComment = new TextBox { Location = new Point(135, y), Width = 392, MaxLength = 140, Font = regular };
            _txtComment.TextChanged += OnAnyInputChanged;
            grp.Controls.Add(_txtComment);
            y += 26;

            // Comment-Offset
            AddFieldLabel(grp, "Comment-Offset", 12, y + 3);
            _numCommentOffset = CreateNumeric(135, y, 75, -50, 200, 1, 0.5m);
            grp.Controls.Add(_numCommentOffset);
            AddHintLabel(grp, "offset to add to the top border of the comment (mm)", 218, y + 4);
            y += 26;

            // Library type
            AddFieldLabel(grp, "Library type", 12, y + 3);
            _cmbLibrary = new ComboBox
            {
                Location = new Point(135, y),
                Width = 260,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = regular
            };
            _cmbLibrary.Items.Add("IBM and other (6 characters + media type)");
            _cmbLibrary.Items.Add("Qualstar (8 characters + media type)");
            _cmbLibrary.SelectedIndexChanged += OnLibraryChanged;
            grp.Controls.Add(_cmbLibrary);
            AddHintLabel(grp, "Library manufacturer", 402, y + 4);
            y += 26;

            // Tape type
            AddFieldLabel(grp, "Tape type", 12, y + 3);
            _cmbTapeType = new ComboBox
            {
                Location = new Point(135, y),
                Width = 260,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = regular
            };
            for (int i = 0; i < TapeTypeOption.All.Length; i++)
            {
                _cmbTapeType.Items.Add(TapeTypeOption.All[i]);
            }
            _cmbTapeType.SelectedIndexChanged += OnAnyInputChanged;
            grp.Controls.Add(_cmbTapeType);
            AddHintLabel(grp, "Media type of your tapes", 402, y + 4);
            y += 26;

            // Prefix
            AddFieldLabel(grp, "Prefix", 12, y + 3);
            _txtPrefix = new TextBox { Location = new Point(135, y), Width = 90, MaxLength = 7, CharacterCasing = CharacterCasing.Upper, Font = regular };
            _txtPrefix.TextChanged += OnAnyInputChanged;
            grp.Controls.Add(_txtPrefix);
            _lblPrefixHint = AddHintLabel(grp, "fixed string (5 chars max.)", 232, y + 4);
            y += 26;

            // Suffix
            AddFieldLabel(grp, "Suffix", 12, y + 3);
            _txtSuffix = new TextBox { Location = new Point(135, y), Width = 90, MaxLength = 7, CharacterCasing = CharacterCasing.Upper, Font = regular };
            _txtSuffix.TextChanged += OnAnyInputChanged;
            grp.Controls.Add(_txtSuffix);
            _lblSuffixHint = AddHintLabel(grp, "fixed string (5 chars max.)", 232, y + 4);
            y += 26;

            // Start + Quantity on same row
            AddFieldLabel(grp, "Start", 12, y + 3);
            _numStart = CreateNumeric(135, y, 90, 0, 99999999, 0, 1m);
            grp.Controls.Add(_numStart);

            AddFieldLabel(grp, "Quantity", 242, y + 3);
            _numQuantity = CreateNumeric(305, y, 75, 1, 10000, 0, 1m);
            grp.Controls.Add(_numQuantity);

            _lblStartHint = AddHintLabel(grp, "max 6 chars total", 388, y + 4);
            y += 26;

            // Check Digit
            AddFieldLabel(grp, "Check Digit", 12, y + 2);
            _chkCheckDigit = new CheckBox
            {
                Text = "include Code 39 Modulo-43 check digit in barcode",
                Location = new Point(135, y),
                AutoSize = true,
                Font = regular,
                ForeColor = Color.FromArgb(30, 35, 42)
            };
            _chkCheckDigit.CheckedChanged += OnAnyInputChanged;
            grp.Controls.Add(_chkCheckDigit);

            return grp;
        }

        private GroupBox BuildAppearanceGroupBox()
        {
            GroupBox grp = CreateSectionGroupBox("2. Text Orientation, Scaling && Color Scheme", 542, 214);
            int y = 20;
            Font regular = new Font("Segoe UI", 9f, FontStyle.Regular);
            Color fg = Color.FromArgb(30, 35, 42);

            // Orientation panel
            AddFieldLabel(grp, "Text orientation", 12, y + 4);
            Panel pnlOri = new Panel { Location = new Point(135, y), Size = new Size(396, 44), Font = regular, ForeColor = fg };
            _radOriH = new RadioButton { Text = "horizontal (barcode bottom)", Location = new Point(0, 1), AutoSize = true };
            _radOriH2 = new RadioButton { Text = "horizontal (barcode top)", Location = new Point(205, 1), AutoSize = true };
            _radOriV = new RadioButton { Text = "vertical (barcode right)", Location = new Point(0, 22), AutoSize = true };
            _radOriV2 = new RadioButton { Text = "vertical (barcode left)", Location = new Point(205, 22), AutoSize = true };
            _radOriH.CheckedChanged += OnAnyInputChanged;
            _radOriH2.CheckedChanged += OnAnyInputChanged;
            _radOriV.CheckedChanged += OnAnyInputChanged;
            _radOriV2.CheckedChanged += OnAnyInputChanged;
            pnlOri.Controls.AddRange(new Control[] { _radOriH, _radOriH2, _radOriV, _radOriV2 });
            grp.Controls.Add(pnlOri);
            y += 46;

            // Fontscaling & Barcodescaling
            AddFieldLabel(grp, "Font scaling", 12, y + 3);
            _numFontScale = CreateNumeric(135, y, 70, 0.2m, 3.0m, 2, 0.05m);
            grp.Controls.Add(_numFontScale);

            AddFieldLabel(grp, "Barcode scaling", 225, y + 3);
            _numBarcodeScale = CreateNumeric(332, y, 70, 0.5m, 1.3m, 2, 0.05m);
            grp.Controls.Add(_numBarcodeScale);
            AddHintLabel(grp, "(e.g. 1.05 = +5%)", 408, y + 4);
            y += 27;

            // Color scheme radios
            AddFieldLabel(grp, "Color scheme", 12, y + 3);
            Panel pnlClr = new Panel { Location = new Point(135, y), Size = new Size(396, 66), Font = regular, ForeColor = fg };
            _radClrMono = new RadioButton { Text = "monochrome", Location = new Point(0, 1), AutoSize = true };
            _radClrMonc = new RadioButton { Text = "monochrome with comment on every label", Location = new Point(0, 22), AutoSize = true };
            _radClrTov = new RadioButton { Text = "full colors (IBM/LTO)", Location = new Point(0, 43), AutoSize = true };
            _radClrTov2 = new RadioButton { Text = "only colored numbers", Location = new Point(175, 43), AutoSize = true };
            _radClrMono.CheckedChanged += OnColorSchemeChanged;
            _radClrMonc.CheckedChanged += OnColorSchemeChanged;
            _radClrTov.CheckedChanged += OnColorSchemeChanged;
            _radClrTov2.CheckedChanged += OnColorSchemeChanged;
            pnlClr.Controls.AddRange(new Control[] { _radClrMono, _radClrMonc, _radClrTov, _radClrTov2 });
            grp.Controls.Add(pnlClr);
            y += 69;

            // Custom prefix & suffix colors
            _chkPrefixColor = new CheckBox { Text = "Prefix color:", Location = new Point(135, y + 2), AutoSize = true, Font = regular, ForeColor = fg };
            _chkPrefixColor.CheckedChanged += OnAnyInputChanged;
            _btnPrefixColor = new Button { Location = new Point(226, y), Size = new Size(26, 22), BackColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            _btnPrefixColor.Click += OnPickPrefixColor;
            _txtPrefixHex = new TextBox { Location = new Point(256, y), Width = 66, MaxLength = 7, Text = "#FFFFFF", Font = regular };
            _txtPrefixHex.TextChanged += OnPrefixHexChanged;

            _chkSuffixColor = new CheckBox { Text = "Suffix color:", Location = new Point(332, y + 2), AutoSize = true, Font = regular, ForeColor = fg };
            _chkSuffixColor.CheckedChanged += OnAnyInputChanged;
            _btnSuffixColor = new Button { Location = new Point(422, y), Size = new Size(26, 22), BackColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
            _btnSuffixColor.Click += OnPickSuffixColor;
            _txtSuffixHex = new TextBox { Location = new Point(452, y), Width = 66, MaxLength = 7, Text = "#FFFFFF", Font = regular };
            _txtSuffixHex.TextChanged += OnSuffixHexChanged;

            grp.Controls.AddRange(new Control[] {
                _chkPrefixColor, _btnPrefixColor, _txtPrefixHex,
                _chkSuffixColor, _btnSuffixColor, _txtSuffixHex
            });

            return grp;
        }

        private GroupBox BuildTemplateGroupBox()
        {
            GroupBox grp = CreateSectionGroupBox("3. Stock Label Template && Alignment", 542, 136);
            int y = 21;
            Font regular = new Font("Segoe UI", 9f, FontStyle.Regular);
            Color fg = Color.FromArgb(30, 35, 42);

            // Template
            AddFieldLabel(grp, "Stock label type", 12, y + 3);
            _cmbTemplate = new ComboBox
            {
                Location = new Point(135, y),
                Width = 392,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = regular
            };
            for (int i = 0; i < LabelTemplate.All.Length; i++)
            {
                _cmbTemplate.Items.Add(LabelTemplate.All[i]);
            }
            _cmbTemplate.SelectedIndexChanged += OnTemplateChanged;
            grp.Controls.Add(_cmbTemplate);
            y += 27;

            // H-Offset & V-Offset
            AddFieldLabel(grp, "Horizontal offset", 12, y + 3);
            _numHOffset = CreateNumeric(135, y, 75, -50, 50, 2, 0.25m);
            grp.Controls.Add(_numHOffset);
            AddHintLabel(grp, "mm (+/-)", 215, y + 4);

            AddFieldLabel(grp, "Vertical offset", 285, y + 3);
            _numVOffset = CreateNumeric(378, y, 75, -50, 50, 2, 0.25m);
            grp.Controls.Add(_numVOffset);
            AddHintLabel(grp, "mm (+/-)", 458, y + 4);
            y += 27;

            // Horizontal whitespace
            AddFieldLabel(grp, "H-whitespace", 12, y + 3);
            _numHWhitespace = CreateNumeric(135, y, 75, 0, 3, 2, 0.25m);
            grp.Controls.Add(_numHWhitespace);
            AddHintLabel(grp, "vertical gap between die-cut labels (0 to 3 mm max.)", 218, y + 4);
            y += 27;

            // Debug mode & Hide infotext side-by-side
            _chkDebugMode = new CheckBox
            {
                Text = "Debug mode (mm grid)",
                Location = new Point(135, y),
                AutoSize = true,
                Font = regular,
                ForeColor = fg
            };
            _chkDebugMode.CheckedChanged += OnAnyInputChanged;

            _chkHideInfo = new CheckBox
            {
                Text = "Hide infotext (no margins/page#)",
                Location = new Point(305, y),
                AutoSize = true,
                Font = regular,
                ForeColor = fg
            };
            _chkHideInfo.CheckedChanged += OnAnyInputChanged;

            grp.Controls.Add(_chkDebugMode);
            grp.Controls.Add(_chkHideInfo);

            return grp;
        }

        private void BuildRightPreviewPane(SplitterPanel panel)
        {
            panel.BackColor = Color.FromArgb(234, 238, 243);
            panel.Padding = new Padding(10);

            // Top summary / validation banner
            _lblStatusBanner = new Label
            {
                Dock = DockStyle.Top,
                Height = 32,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 10, 0),
                BackColor = Color.FromArgb(224, 236, 248),
                ForeColor = Color.FromArgb(24, 58, 92),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };

            // Upper preview: Single Label Zoom
            GroupBox grpSingle = new GroupBox
            {
                Text = "Live Single Label Preview (First Label)",
                Dock = DockStyle.Top,
                Height = 175,
                BackColor = Color.White,
                Padding = new Padding(6)
            };

            _pnlSinglePreview = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(244, 246, 249)
            };
            _pnlSinglePreview.Paint += OnPaintSinglePreview;
            grpSingle.Controls.Add(_pnlSinglePreview);

            // Lower preview: Full Sheet Preview
            GroupBox grpSheet = new GroupBox
            {
                Text = "Full Sheet Layout Preview",
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(6)
            };

            Panel navBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 32,
                BackColor = Color.FromArgb(246, 248, 251)
            };

            _btnPrevPage = new Button { Text = "< Prev", Location = new Point(4, 3), Size = new Size(64, 25) };
            _btnPrevPage.Click += delegate
            {
                if (_currentPageIndex > 0)
                {
                    _currentPageIndex--;
                    UpdatePageNav();
                    _pnlSheetPreview.Invalidate();
                }
            };

            _lblPageIndicator = new Label
            {
                Text = "Page 1 / 1",
                Location = new Point(74, 7),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
            };

            _btnNextPage = new Button { Text = "Next >", Location = new Point(155, 3), Size = new Size(64, 25) };
            _btnNextPage.Click += delegate
            {
                if (_currentDoc != null && _currentPageIndex < _currentDoc.Pages.Count - 1)
                {
                    _currentPageIndex++;
                    UpdatePageNav();
                    _pnlSheetPreview.Invalidate();
                }
            };

            _lblTemplateMeta = new Label
            {
                Dock = DockStyle.Right,
                Width = 340,
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 8, 0),
                ForeColor = Color.FromArgb(90, 100, 115),
                Font = new Font("Segoe UI", 8.5f)
            };

            navBar.Controls.Add(_btnPrevPage);
            navBar.Controls.Add(_lblPageIndicator);
            navBar.Controls.Add(_btnNextPage);
            navBar.Controls.Add(_lblTemplateMeta);

            _pnlSheetPreview = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(215, 220, 228)
            };
            _pnlSheetPreview.Paint += OnPaintSheetPreview;

            grpSheet.Controls.Add(_pnlSheetPreview);
            grpSheet.Controls.Add(navBar);

            Panel spacer = new Panel { Dock = DockStyle.Top, Height = 8 };

            panel.Controls.Add(grpSheet);
            panel.Controls.Add(spacer);
            panel.Controls.Add(grpSingle);
            panel.Controls.Add(_lblStatusBanner);
        }

        private GroupBox CreateSectionGroupBox(string title, int width, int height)
        {
            return new GroupBox
            {
                Text = title,
                Size = new Size(width, height),
                BackColor = Color.White,
                Margin = new Padding(0, 0, 0, 6),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(32, 62, 95)
            };
        }

        private Label AddFieldLabel(Control parent, string text, int x, int y)
        {
            Label lbl = new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = Color.FromArgb(30, 35, 42)
            };
            parent.Controls.Add(lbl);
            return lbl;
        }

        private Label AddHintLabel(Control parent, string text, int x, int y)
        {
            Label lbl = new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true,
                Font = new Font("Segoe UI", 8f, FontStyle.Regular),
                ForeColor = Color.FromArgb(105, 115, 128)
            };
            parent.Controls.Add(lbl);
            return lbl;
        }

        private NumericUpDown CreateNumeric(int x, int y, int width, decimal min, decimal max, int decimals, decimal increment)
        {
            NumericUpDown num = new NumericUpDown
            {
                Location = new Point(x, y),
                Width = width,
                Minimum = min,
                Maximum = max,
                DecimalPlaces = decimals,
                Increment = increment,
                Font = new Font("Segoe UI", 9f, FontStyle.Regular)
            };
            num.ValueChanged += OnAnyInputChanged;
            return num;
        }

        private void LoadSettingsIntoControls()
        {
            _isLoadingUi = true;
            try
            {
                _txtComment.Text = _settings.Comment;
                _numCommentOffset.Value = ClampDecimal(_numCommentOffset, (decimal)_settings.CommentOffsetMm);
                _cmbLibrary.SelectedIndex = (_settings.Library == LibraryType.Qualstar) ? 1 : 0;

                for (int i = 0; i < _cmbTapeType.Items.Count; i++)
                {
                    TapeTypeOption opt = (TapeTypeOption)_cmbTapeType.Items[i];
                    if (string.Equals(opt.Code, _settings.TapeTypeCode, StringComparison.OrdinalIgnoreCase))
                    {
                        _cmbTapeType.SelectedIndex = i;
                        break;
                    }
                }

                _txtPrefix.Text = _settings.Prefix;
                _txtSuffix.Text = _settings.Suffix;
                _numStart.Value = ClampDecimal(_numStart, _settings.StartNumber);
                _numQuantity.Value = ClampDecimal(_numQuantity, _settings.Quantity);
                _chkCheckDigit.Checked = _settings.IncludeCheckDigit;

                _radOriH.Checked = (_settings.Orientation == TextOrientation.HorizontalBarcodeBottom);
                _radOriH2.Checked = (_settings.Orientation == TextOrientation.HorizontalBarcodeTop);
                _radOriV.Checked = (_settings.Orientation == TextOrientation.VerticalBarcodeRight);
                _radOriV2.Checked = (_settings.Orientation == TextOrientation.VerticalBarcodeLeft);

                _numFontScale.Value = ClampDecimal(_numFontScale, (decimal)_settings.FontScaling);
                _numBarcodeScale.Value = ClampDecimal(_numBarcodeScale, (decimal)_settings.BarcodeScaling);

                _radClrMono.Checked = (_settings.Scheme == ColorScheme.Monochrome);
                _radClrMonc.Checked = (_settings.Scheme == ColorScheme.MonochromeWithComment);
                _radClrTov.Checked = (_settings.Scheme == ColorScheme.FullColors);
                _radClrTov2.Checked = (_settings.Scheme == ColorScheme.OnlyColoredNumbers);

                _chkPrefixColor.Checked = _settings.OverridePrefixColor;
                _btnPrefixColor.BackColor = _settings.PrefixColor;
                _txtPrefixHex.Text = Core.ColorPalette.ToHex(_settings.PrefixColor);

                _chkSuffixColor.Checked = _settings.OverrideSuffixColor;
                _btnSuffixColor.BackColor = _settings.SuffixColor;
                _txtSuffixHex.Text = Core.ColorPalette.ToHex(_settings.SuffixColor);

                for (int i = 0; i < _cmbTemplate.Items.Count; i++)
                {
                    LabelTemplate t = (LabelTemplate)_cmbTemplate.Items[i];
                    if (string.Equals(t.Id, _settings.TemplateId, StringComparison.OrdinalIgnoreCase))
                    {
                        _cmbTemplate.SelectedIndex = i;
                        break;
                    }
                }

                _numHOffset.Value = ClampDecimal(_numHOffset, (decimal)_settings.HorizontalOffsetMm);
                _numVOffset.Value = ClampDecimal(_numVOffset, (decimal)_settings.VerticalOffsetMm);
                _numHWhitespace.Value = ClampDecimal(_numHWhitespace, (decimal)_settings.HorizontalWhitespaceMm);
                _chkDebugMode.Checked = _settings.DebugMode;
                _chkHideInfo.Checked = _settings.HideInfoText;

                UpdateLibraryHints();
                UpdateOrientationEnabledState();
            }
            finally
            {
                _isLoadingUi = false;
            }
        }

        private void ReadControlsIntoSettings()
        {
            _settings.Comment = _txtComment.Text;
            _settings.CommentOffsetMm = (double)_numCommentOffset.Value;
            _settings.Library = (_cmbLibrary.SelectedIndex == 1) ? LibraryType.Qualstar : LibraryType.IBM;

            TapeTypeOption selectedTape = _cmbTapeType.SelectedItem as TapeTypeOption;
            _settings.TapeTypeCode = (selectedTape != null) ? selectedTape.Code : "L5";

            _settings.Prefix = _txtPrefix.Text.ToUpperInvariant();
            _settings.Suffix = _txtSuffix.Text.ToUpperInvariant();
            _settings.StartNumber = (long)_numStart.Value;
            _settings.Quantity = (int)_numQuantity.Value;
            _settings.IncludeCheckDigit = _chkCheckDigit.Checked;

            if (_radOriH2.Checked) _settings.Orientation = TextOrientation.HorizontalBarcodeTop;
            else if (_radOriV.Checked) _settings.Orientation = TextOrientation.VerticalBarcodeRight;
            else if (_radOriV2.Checked) _settings.Orientation = TextOrientation.VerticalBarcodeLeft;
            else _settings.Orientation = TextOrientation.HorizontalBarcodeBottom;

            _settings.FontScaling = (double)_numFontScale.Value;
            _settings.BarcodeScaling = (double)_numBarcodeScale.Value;

            if (_radClrMonc.Checked) _settings.Scheme = ColorScheme.MonochromeWithComment;
            else if (_radClrTov.Checked) _settings.Scheme = ColorScheme.FullColors;
            else if (_radClrTov2.Checked) _settings.Scheme = ColorScheme.OnlyColoredNumbers;
            else _settings.Scheme = ColorScheme.Monochrome;

            _settings.OverridePrefixColor = _chkPrefixColor.Checked;
            _settings.OverrideSuffixColor = _chkSuffixColor.Checked;

            LabelTemplate tpl = _cmbTemplate.SelectedItem as LabelTemplate;
            _settings.TemplateId = (tpl != null) ? tpl.Id : "blank";

            _settings.HorizontalOffsetMm = (double)_numHOffset.Value;
            _settings.VerticalOffsetMm = (double)_numVOffset.Value;
            _settings.HorizontalWhitespaceMm = (double)_numHWhitespace.Value;
            _settings.DebugMode = _chkDebugMode.Checked;
            _settings.HideInfoText = _chkHideInfo.Checked;
        }

        private void RebuildPreview()
        {
            if (_isLoadingUi) return;

            ReadControlsIntoSettings();
            List<string> errors = _settings.Validate();

            if (errors.Count > 0)
            {
                _currentDoc = null;
                _lblStatusBanner.BackColor = Color.FromArgb(253, 232, 232);
                _lblStatusBanner.ForeColor = Color.FromArgb(165, 28, 28);
                _lblStatusBanner.Text = "Validation: " + errors[0];
                _btnGeneratePdf.Enabled = false;
                _btnPrint.Enabled = false;
                _btnExportPng.Enabled = false;
                UpdatePageNav();
                _pnlSinglePreview.Invalidate();
                _pnlSheetPreview.Invalidate();
                return;
            }

            _currentDoc = LabelLayoutEngine.BuildDocument(_settings);
            if (_currentPageIndex >= _currentDoc.Pages.Count)
            {
                _currentPageIndex = Math.Max(0, _currentDoc.Pages.Count - 1);
            }

            LabelPageLayout lastPage = _currentDoc.Pages[_currentDoc.Pages.Count - 1];
            LabelItemLayout firstItem = _currentDoc.Pages[0].Labels[0];
            LabelItemLayout lastItem = lastPage.Labels[lastPage.Labels.Count - 1];

            string firstDisplay = string.IsNullOrEmpty(firstItem.MediaType)
                ? firstItem.Volser
                : (firstItem.Volser + " " + firstItem.MediaType);
            string lastDisplay = string.IsNullOrEmpty(lastItem.MediaType)
                ? lastItem.Volser
                : (lastItem.Volser + " " + lastItem.MediaType);

            _lblStatusBanner.BackColor = Color.FromArgb(224, 236, 248);
            _lblStatusBanner.ForeColor = Color.FromArgb(24, 58, 92);
            _lblStatusBanner.Text = string.Format(
                "Range: {0}  ->  {1}   |   {2} label(s)   |   {3} page(s)   |   File: {4}",
                firstDisplay,
                lastDisplay,
                _settings.Quantity,
                _currentDoc.Pages.Count,
                _currentDoc.DefaultPdfFileName);

            _lblTemplateMeta.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0} ({1:0.#} x {2:0.#} mm) • {3}x{4} = {5}/page",
                _currentDoc.Template.PaperFormatName,
                _currentDoc.Template.PageWidthMm,
                _currentDoc.Template.PageHeightMm,
                _currentDoc.Template.Columns,
                _currentDoc.Template.Rows,
                _currentDoc.Template.LabelsPerPage);

            _btnGeneratePdf.Enabled = true;
            _btnPrint.Enabled = true;
            _btnExportPng.Enabled = true;

            UpdatePageNav();
            _pnlSinglePreview.Invalidate();
            _pnlSheetPreview.Invalidate();
        }

        private void UpdatePageNav()
        {
            int total = (_currentDoc != null) ? _currentDoc.Pages.Count : 0;
            _lblPageIndicator.Text = (total > 0)
                ? string.Format("Page {0} / {1}", _currentPageIndex + 1, total)
                : "Page 0 / 0";
            _btnPrevPage.Enabled = (_currentPageIndex > 0);
            _btnNextPage.Enabled = (total > 0 && _currentPageIndex < total - 1);
        }

        private void UpdateLibraryHints()
        {
            bool qualstar = (_cmbLibrary.SelectedIndex == 1);
            int maxFixed = qualstar ? 7 : 5;
            int maxTotal = qualstar ? 8 : 6;
            _lblPrefixHint.Text = string.Format("fixed string ({0} chars max.)", maxFixed);
            _lblSuffixHint.Text = string.Format("fixed string ({0} chars max.)", maxFixed);
            _lblStartHint.Text = string.Format("max {0} chars total", maxTotal);
            _txtPrefix.MaxLength = maxFixed;
            _txtSuffix.MaxLength = maxFixed;
        }

        private void UpdateOrientationEnabledState()
        {
            bool enabled = !_radClrMonc.Checked;
            _radOriH.Enabled = enabled;
            _radOriH2.Enabled = enabled;
            _radOriV.Enabled = enabled;
            _radOriV2.Enabled = enabled;
        }

        private void OnAnyInputChanged(object sender, EventArgs e)
        {
            RebuildPreview();
        }

        private void OnLibraryChanged(object sender, EventArgs e)
        {
            UpdateLibraryHints();
            RebuildPreview();
        }

        private void OnColorSchemeChanged(object sender, EventArgs e)
        {
            UpdateOrientationEnabledState();
            RebuildPreview();
        }

        private void OnTemplateChanged(object sender, EventArgs e)
        {
            LabelTemplate tpl = _cmbTemplate.SelectedItem as LabelTemplate;
            if (tpl != null)
            {
                _numHWhitespace.Enabled = tpl.SupportsHorizontalWhitespace;
            }
            _currentPageIndex = 0;
            RebuildPreview();
        }

        private void OnPickPrefixColor(object sender, EventArgs e)
        {
            using (ColorDialog dlg = new ColorDialog { Color = _settings.PrefixColor, FullOpen = true })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _settings.PrefixColor = dlg.Color;
                    _btnPrefixColor.BackColor = dlg.Color;
                    _txtPrefixHex.Text = Core.ColorPalette.ToHex(dlg.Color);
                    _chkPrefixColor.Checked = true;
                    RebuildPreview();
                }
            }
        }

        private void OnPickSuffixColor(object sender, EventArgs e)
        {
            using (ColorDialog dlg = new ColorDialog { Color = _settings.SuffixColor, FullOpen = true })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _settings.SuffixColor = dlg.Color;
                    _btnSuffixColor.BackColor = dlg.Color;
                    _txtSuffixHex.Text = Core.ColorPalette.ToHex(dlg.Color);
                    _chkSuffixColor.Checked = true;
                    RebuildPreview();
                }
            }
        }

        private void OnPrefixHexChanged(object sender, EventArgs e)
        {
            if (_isLoadingUi) return;
            Color c;
            if (Core.ColorPalette.TryParseHex(_txtPrefixHex.Text, out c))
            {
                _settings.PrefixColor = c;
                _btnPrefixColor.BackColor = c;
                RebuildPreview();
            }
        }

        private void OnSuffixHexChanged(object sender, EventArgs e)
        {
            if (_isLoadingUi) return;
            Color c;
            if (Core.ColorPalette.TryParseHex(_txtSuffixHex.Text, out c))
            {
                _settings.SuffixColor = c;
                _btnSuffixColor.BackColor = c;
                RebuildPreview();
            }
        }

        private void OnSupportedLabelsClick(object sender, EventArgs e)
        {
            using (SupportedLabelsDialog dlg = new SupportedLabelsDialog())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.SelectedLabel != null)
                {
                    _settings.TemplateId = dlg.SelectedLabel.TemplateId;
                    if (dlg.SelectedLabel.RecommendedVOffset.HasValue)
                    {
                        _settings.VerticalOffsetMm = dlg.SelectedLabel.RecommendedVOffset.Value;
                    }
                    if (dlg.SelectedLabel.RecommendedHwts.HasValue)
                    {
                        _settings.HorizontalWhitespaceMm = dlg.SelectedLabel.RecommendedHwts.Value;
                    }
                    LoadSettingsIntoControls();
                    RebuildPreview();
                }
            }
        }

        private void OnResetDefaultsClick(object sender, EventArgs e)
        {
            _settings.ResetToDefaults();
            _currentPageIndex = 0;
            LoadSettingsIntoControls();
            RebuildPreview();
        }

        private void OnAboutClick(object sender, EventArgs e)
        {
            using (AboutDialog dlg = new AboutDialog())
            {
                dlg.ShowDialog(this);
            }
        }

        private static void OpenExternalLink(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch
            {
            }
        }

        private void OnGeneratePdfClick(object sender, EventArgs e)
        {
            if (_currentDoc == null) return;

            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Save LTO Barcode Labels PDF";
                dlg.Filter = "PDF Files (*.pdf)|*.pdf";
                dlg.FileName = _currentDoc.DefaultPdfFileName;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        PdfGenerator.GeneratePdf(_currentDoc, dlg.FileName);
                        if (_chkOpenAfterSave.Checked)
                        {
                            Process.Start(new ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
                        }
                        else
                        {
                            MessageBox.Show(
                                this,
                                string.Format("PDF saved successfully:\n{0}", dlg.FileName),
                                "PDF Generated",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Information);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Failed to generate PDF:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnPrintClick(object sender, EventArgs e)
        {
            if (_currentDoc == null) return;

            using (PrintDocument pd = new PrintDocument())
            {
                pd.DocumentName = _currentDoc.DefaultPdfFileName;
                pd.OriginAtMargins = false;

                // Configure exact paper size matching the selected template (in hundredths of an inch)
                int wHundredths = (int)Math.Round(_currentDoc.Template.PageWidthMm / 25.4 * 100.0);
                int hHundredths = (int)Math.Round(_currentDoc.Template.PageHeightMm / 25.4 * 100.0);
                pd.DefaultPageSettings.PaperSize = new PaperSize(_currentDoc.Template.PaperFormatName, wHundredths, hHundredths);
                pd.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);

                _printPageCursor = 0;
                pd.PrintPage += delegate(object s, PrintPageEventArgs args)
                {
                    args.Graphics.PageUnit = GraphicsUnit.Millimeter;
                    // Compensate for printer's physical unprintable margin so coordinates stay 1:1 from physical paper edge
                    float hardXMm = args.PageSettings.HardMarginX * 25.4f / 100.0f;
                    float hardYMm = args.PageSettings.HardMarginY * 25.4f / 100.0f;
                    args.Graphics.TranslateTransform(-hardXMm, -hardYMm);

                    SheetRenderer.RenderPageInMillimeters(args.Graphics, _currentDoc, _printPageCursor, false);

                    _printPageCursor++;
                    args.HasMorePages = (_printPageCursor < _currentDoc.Pages.Count);
                };

                using (PrintDialog dlg = new PrintDialog())
                {
                    dlg.Document = pd;
                    dlg.AllowSomePages = false;
                    dlg.UseEXDialog = true;
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        try
                        {
                            pd.Print();
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(this, "Printing failed:\n" + ex.Message, "Print Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
        }

        private void OnExportPngClick(object sender, EventArgs e)
        {
            if (_currentDoc == null || _currentPageIndex >= _currentDoc.Pages.Count) return;

            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Export Current Sheet Page as 300 DPI PNG";
                dlg.Filter = "PNG Image (*.png)|*.png";
                dlg.FileName = Path.ChangeExtension(_currentDoc.DefaultPdfFileName, string.Format("_page{0}.png", _currentPageIndex + 1));

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        using (Bitmap bmp = SheetRenderer.RenderPageToBitmap(_currentDoc, _currentPageIndex, 300f))
                        {
                            bmp.Save(dlg.FileName, ImageFormat.Png);
                        }
                        MessageBox.Show(
                            this,
                            string.Format("PNG exported (300 DPI):\n{0}", dlg.FileName),
                            "Export Complete",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, "Failed to export PNG:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void OnPaintSinglePreview(object sender, PaintEventArgs e)
        {
            if (_currentDoc == null)
            {
                DrawCenteredMessage(e.Graphics, _pnlSinglePreview.ClientRectangle, "Fix validation errors to preview label");
                return;
            }

            SheetRenderer.RenderSingleLabelPreview(e.Graphics, _currentDoc, _pnlSinglePreview.ClientRectangle);
        }

        private void OnPaintSheetPreview(object sender, PaintEventArgs e)
        {
            if (_currentDoc == null || _currentPageIndex >= _currentDoc.Pages.Count)
            {
                DrawCenteredMessage(e.Graphics, _pnlSheetPreview.ClientRectangle, "No preview available");
                return;
            }

            LabelPageLayout page = _currentDoc.Pages[_currentPageIndex];
            Rectangle bounds = _pnlSheetPreview.ClientRectangle;
            float margin = 16f;
            float availW = Math.Max(10f, bounds.Width - margin * 2f);
            float availH = Math.Max(10f, bounds.Height - margin * 2f);

            float scale = Math.Min(availW / (float)page.PageWidthMm, availH / (float)page.PageHeightMm);
            float drawW = (float)page.PageWidthMm * scale;
            float drawH = (float)page.PageHeightMm * scale;
            float ox = (bounds.Width - drawW) * 0.5f;
            float oy = (bounds.Height - drawH) * 0.5f;

            // Paper drop shadow
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(45, 0, 0, 0)))
            {
                e.Graphics.FillRectangle(shadow, ox + 4f, oy + 4f, drawW, drawH);
            }

            e.Graphics.TranslateTransform(ox, oy);
            e.Graphics.ScaleTransform(scale, scale);
            SheetRenderer.RenderPageInMillimeters(e.Graphics, _currentDoc, _currentPageIndex, true);
        }

        private static void DrawCenteredMessage(Graphics g, Rectangle bounds, string msg)
        {
            using (StringFormat fmt = new StringFormat())
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(120, 130, 145)))
            {
                fmt.Alignment = StringAlignment.Center;
                fmt.LineAlignment = StringAlignment.Center;
                g.DrawString(msg, SystemFonts.DefaultFont, brush, bounds, fmt);
            }
        }

        private static decimal ClampDecimal(NumericUpDown ctrl, decimal val)
        {
            if (val < ctrl.Minimum) return ctrl.Minimum;
            if (val > ctrl.Maximum) return ctrl.Maximum;
            return val;
        }
    }
}
