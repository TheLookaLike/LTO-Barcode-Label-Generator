using System;
using System.Drawing;
using System.Windows.Forms;
using TapeLabelGenerator.Models;

namespace TapeLabelGenerator.UI
{
    public sealed class SupportedLabelsDialog : Form
    {
        private ListView _listView;
        public SupportedLabelInfo SelectedLabel { get; private set; }

        public SupportedLabelsDialog()
        {
            Text = "Supported Commercial Label Stocks";
            Size = new Size(920, 520);
            MinimumSize = new Size(760, 420);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9f);
            MinimizeBox = false;
            ShowInTaskbar = false;

            Label intro = new Label
            {
                Text = "Reference table of supported commercial label sheets (matching tapelabel.de). Double-click any row or click 'Apply Template' to configure the generator.",
                Dock = DockStyle.Top,
                Height = 36,
                Padding = new Padding(12, 10, 12, 4),
                ForeColor = Color.FromArgb(40, 50, 65)
            };

            _listView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false
            };

            _listView.Columns.Add("Label Type", 200);
            _listView.Columns.Add("Sheet", 60);
            _listView.Columns.Add("Labels/Sheet", 85);
            _listView.Columns.Add("Dimensions", 125);
            _listView.Columns.Add("Description", 220);
            _listView.Columns.Add("Template", 200);

            for (int i = 0; i < SupportedLabelInfo.All.Length; i++)
            {
                SupportedLabelInfo info = SupportedLabelInfo.All[i];
                ListViewItem lvi = new ListViewItem(info.LabelType);
                lvi.SubItems.Add(info.SheetFormat);
                lvi.SubItems.Add(info.LabelsPerSheet);
                lvi.SubItems.Add(info.Dimensions);
                lvi.SubItems.Add(info.Description);
                lvi.SubItems.Add(info.TemplateName);
                lvi.Tag = info;
                _listView.Items.Add(lvi);
            }

            _listView.DoubleClick += delegate { ApplyAndClose(); };

            Label tips = new Label
            {
                Text = "Printing tips: Always print at 100% / Actual Size without scaling or 'Fit to Page'. If your tape library struggles to read barcodes, try a different laser printer (toner reflectivity can affect optical barcode scanners). IBM LTO specs recommend durable polyester labels rather than paper.",
                Dock = DockStyle.Bottom,
                Height = 48,
                Padding = new Padding(12, 6, 12, 6),
                BackColor = Color.FromArgb(245, 248, 252),
                ForeColor = Color.FromArgb(60, 70, 85)
            };

            Panel footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                Padding = new Padding(12, 8, 12, 8)
            };

            Button btnClose = new Button
            {
                Text = "Close",
                Width = 90,
                Height = 30,
                Dock = DockStyle.Right,
                DialogResult = DialogResult.Cancel
            };

            Button btnApply = new Button
            {
                Text = "Apply Template",
                Width = 120,
                Height = 30,
                Dock = DockStyle.Right
            };
            btnApply.Click += delegate { ApplyAndClose(); };

            Panel spacer = new Panel { Width = 8, Dock = DockStyle.Right };

            footer.Controls.Add(btnApply);
            footer.Controls.Add(spacer);
            footer.Controls.Add(btnClose);

            Controls.Add(_listView);
            Controls.Add(intro);
            Controls.Add(tips);
            Controls.Add(footer);

            CancelButton = btnClose;
        }

        private void ApplyAndClose()
        {
            if (_listView.SelectedItems.Count > 0)
            {
                SelectedLabel = (SupportedLabelInfo)_listView.SelectedItems[0].Tag;
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
