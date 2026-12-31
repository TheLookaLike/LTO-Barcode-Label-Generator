using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace TapeLabelGenerator.UI
{
    public sealed class AboutDialog : Form
    {
        public AboutDialog()
        {
            Text = "About LTO Barcode-Label-Generator";
            Size = new Size(460, 338);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.White;

            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = Color.FromArgb(32, 62, 95),
                Padding = new Padding(18, 12, 18, 10)
            };

            Label lblTitle = new Label
            {
                Text = "LTO Barcode-Label-Generator",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 12)
            };

            Label lblVersion = new Label
            {
                Text = "Windows Desktop Edition  •  Version 1.0",
                ForeColor = Color.FromArgb(204, 221, 238),
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = true,
                Location = new Point(20, 39)
            };

            header.Controls.Add(lblTitle);
            header.Controls.Add(lblVersion);

            Panel body = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(22, 18, 22, 12)
            };

            Label lblName = new Label
            {
                Text = "Ahmed Samir",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.FromArgb(24, 52, 82),
                AutoSize = true,
                Location = new Point(22, 18)
            };

            Label lblCompany = new Label
            {
                Text = "AM for Computers and Consulting",
                Font = new Font("Segoe UI", 10f, FontStyle.Regular),
                ForeColor = Color.FromArgb(45, 55, 70),
                AutoSize = true,
                Location = new Point(22, 42)
            };

            Label lblWebCaption = new Label
            {
                Text = "Website:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 80, 95),
                AutoSize = true,
                Location = new Point(22, 78)
            };

            LinkLabel lnkWeb = new LinkLabel
            {
                Text = "www.am4computers.com",
                AutoSize = true,
                Location = new Point(92, 78),
                LinkColor = Color.FromArgb(25, 95, 175)
            };
            lnkWeb.LinkClicked += delegate { OpenUrl("https://www.am4computers.com"); };

            Label lblEmailCaption = new Label
            {
                Text = "Email:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(70, 80, 95),
                AutoSize = true,
                Location = new Point(22, 104)
            };

            LinkLabel lnkEmail = new LinkLabel
            {
                Text = "info@am4computers.com",
                AutoSize = true,
                Location = new Point(92, 104),
                LinkColor = Color.FromArgb(25, 95, 175)
            };
            lnkEmail.LinkClicked += delegate { OpenUrl("mailto:info@am4computers.com"); };

            Label lblDesc = new Label
            {
                Text = "Offline LTO Ultrium Code 39 barcode label generator with live preview, vector PDF output, and 1:1 millimeter printing.",
                ForeColor = Color.FromArgb(100, 110, 125),
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(22, 138),
                Size = new Size(400, 36)
            };

            body.Controls.AddRange(new Control[] { lblName, lblCompany, lblWebCaption, lnkWeb, lblEmailCaption, lnkEmail, lblDesc });

            Panel footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                BackColor = Color.FromArgb(245, 247, 250),
                Padding = new Padding(14, 9, 16, 9)
            };

            Button btnOk = new Button
            {
                Text = "OK",
                Width = 88,
                Height = 29,
                Dock = DockStyle.Right,
                DialogResult = DialogResult.OK
            };
            footer.Controls.Add(btnOk);

            Controls.Add(body);
            Controls.Add(header);
            Controls.Add(footer);

            AcceptButton = btnOk;
            CancelButton = btnOk;
        }

        private static void OpenUrl(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch
            {
            }
        }
    }
}
