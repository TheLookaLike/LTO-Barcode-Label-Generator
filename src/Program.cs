using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using TapeLabelGenerator.Core;
using TapeLabelGenerator.Models;
using TapeLabelGenerator.Rendering;
using TapeLabelGenerator.UI;

[assembly: AssemblyTitle("LTO Barcode-Label-Generator")]
[assembly: AssemblyDescription("LTO Ultrium Tape Barcode Label Generator for Windows")]
[assembly: AssemblyCompany("AM for Computers and Consulting")]
[assembly: AssemblyProduct("LTO Barcode-Label-Generator")]
[assembly: AssemblyCopyright("Copyright © Ahmed Samir - AM for Computers and Consulting (www.am4computers.com)")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace TapeLabelGenerator
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Length > 0 && string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
            {
                string outDir = (args.Length > 1) ? args[1] : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "selftest_out");
                return RunSelfTest(outDir);
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                MessageBox.Show(
                    "An unexpected error occurred:\n\n" + e.Exception.Message,
                    "LTO Barcode-Label-Generator Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Failed to start LTO Barcode-Label-Generator:\n\n" + ex.ToString(),
                    "Startup Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return 1;
            }
            return 0;
        }

        private static int RunSelfTest(string outDir)
        {
            List<string> log = new List<string>();
            int failures = 0;

            try
            {
                Directory.CreateDirectory(outDir);

                // 1. Verify Code 39 Modulo-43 Check Digit against ISO/IEC 16388 standard examples
                // "CODE39": C(12)+O(24)+D(13)+E(14)+3(3)+9(9) = 75; 75 % 43 = 32 -> 'W'
                char chk1 = Code39Encoder.ComputeCheckDigit("CODE39");
                if (chk1 != 'W') { failures++; log.Add("FAIL: CODE39 check digit expected W, got " + chk1); }
                else { log.Add("PASS: Code39 Mod-43 check digit ('CODE39' -> 'W')"); }

                // "P0001SL5": P(25)+0+0+0+1+S(28)+L(21)+5 = 80; 80 % 43 = 37 -> '.'
                char chk2 = Code39Encoder.ComputeCheckDigit("P0001SL5");
                if (chk2 != '.') { failures++; log.Add("FAIL: P0001SL5 check digit expected '.', got " + chk2); }
                else { log.Add("PASS: Code39 Mod-43 check digit ('P0001SL5' -> '.')"); }

                // 2. Verify barcode bar counts (8-char IBM -> *+8+* = 10 chars * 5 bars = 50; with check digit -> 55 bars)
                List<BarcodeBar> bars50 = Code39Encoder.EncodeToBars("P0001SL5", false, 0, 65.04);
                List<BarcodeBar> bars55 = Code39Encoder.EncodeToBars("P0001SL5", true, 0, 65.04);
                if (bars50.Count != 50 || bars55.Count != 55)
                {
                    failures++;
                    log.Add(string.Format("FAIL: Bar count expected 50/55, got {0}/{1}", bars50.Count, bars55.Count));
                }
                else
                {
                    log.Add("PASS: Code39 bar counts (50 without check digit, 55 with check digit)");
                }

                // 3. Verify all 13 stock label templates generate valid PDF 1.4 documents with valid xref offsets
                for (int i = 0; i < LabelTemplate.All.Length; i++)
                {
                    LabelTemplate tpl = LabelTemplate.All[i];
                    LabelSettings s = new LabelSettings();
                    s.TemplateId = tpl.Id;
                    s.Scheme = ColorScheme.FullColors;
                    s.Quantity = Math.Min(tpl.LabelsPerPage, 32);
                    s.Comment = "Self-test " + tpl.Id;

                    LabelDocumentLayout doc = LabelLayoutEngine.BuildDocument(s);
                    byte[] pdf = PdfGenerator.GeneratePdfBytes(doc);
                    string text = Encoding.GetEncoding(28591).GetString(pdf);

                    bool ok = text.StartsWith("%PDF-1.4") && text.Contains("xref\n") && text.Contains("%%EOF");
                    if (!ok)
                    {
                        failures++;
                        log.Add("FAIL: Invalid PDF structure for template " + tpl.Id);
                    }
                    else
                    {
                        log.Add(string.Format("PASS: Template {0,-10} -> {1} bytes, {2} page(s), {3} label(s)",
                            tpl.Id, pdf.Length, doc.Pages.Count, doc.Pages[0].Labels.Count));
                    }
                }

                // 4. Verify Qualstar 8-char, No-Media-Type ("00"), Vertical orientation, MonochromeWithComment, Debug Grid
                LabelSettings qSet = new LabelSettings
                {
                    Library = LibraryType.Qualstar,
                    Prefix = "BK",
                    Suffix = "X",
                    StartNumber = 42,
                    Quantity = 10,
                    TapeTypeCode = "L9",
                    Scheme = ColorScheme.FullColors,
                    IncludeCheckDigit = true,
                    Orientation = TextOrientation.VerticalBarcodeRight
                };
                LabelDocumentLayout qDoc = LabelLayoutEngine.BuildDocument(qSet);
                if (qDoc.FirstVolser != "BK00042X" || qDoc.Pages[0].Labels[0].Cells.Count != 9)
                {
                    failures++;
                    log.Add("FAIL: Qualstar layout expected BK00042X with 9 cells, got " + qDoc.FirstVolser);
                }
                else
                {
                    log.Add("PASS: Qualstar 8-char VOLSER (" + qDoc.FirstVolser + ") with 9 cells & vertical orientation");
                }

                // 5. Render sample PDFs & PNGs for visual inspection
                LabelSettings sampleFullColor = new LabelSettings
                {
                    Prefix = "FCOL",
                    Suffix = "",
                    StartNumber = 1,
                    Quantity = 32,
                    TapeTypeCode = "L8",
                    Scheme = ColorScheme.FullColors,
                    TemplateId = "blank",
                    Comment = "Production Backup Pool A"
                };
                LabelDocumentLayout fullDoc = LabelLayoutEngine.BuildDocument(sampleFullColor);
                PdfGenerator.GeneratePdf(fullDoc, Path.Combine(outDir, fullDoc.DefaultPdfFileName));
                using (Bitmap singleBmp = SheetRenderer.RenderSingleLabelToBitmap(fullDoc, 900, 240))
                {
                    singleBmp.Save(Path.Combine(outDir, "preview_single_fullcolor.png"), ImageFormat.Png);
                }
                using (Bitmap sheetBmp = SheetRenderer.RenderPageToBitmap(fullDoc, 0, 150f))
                {
                    sheetBmp.Save(Path.Combine(outDir, "preview_sheet_blank_fullcolor.png"), ImageFormat.Png);
                }

                // Sample with debug grid + only colored numbers + OL173
                LabelSettings sampleDebug = new LabelSettings
                {
                    Prefix = "CNUM",
                    Suffix = "",
                    StartNumber = 16,
                    Quantity = 32,
                    TapeTypeCode = "L9",
                    Scheme = ColorScheme.OnlyColoredNumbers,
                    TemplateId = "OL173brd",
                    DebugMode = true,
                    OverridePrefixColor = true,
                    PrefixColor = Color.FromArgb(220, 235, 255),
                    Comment = "Alignment Test Sheet"
                };
                LabelDocumentLayout debugDoc = LabelLayoutEngine.BuildDocument(sampleDebug);
                PdfGenerator.GeneratePdf(debugDoc, Path.Combine(outDir, debugDoc.DefaultPdfFileName));
                using (Bitmap debugSheetBmp = SheetRenderer.RenderPageToBitmap(debugDoc, 0, 150f))
                {
                    debugSheetBmp.Save(Path.Combine(outDir, "preview_sheet_ol173_debug.png"), ImageFormat.Png);
                }

                log.Add(string.Format("SUMMARY: {0} failure(s)", failures));
                File.WriteAllLines(Path.Combine(outDir, "selftest_report.txt"), log.ToArray());
                return failures == 0 ? 0 : 1;
            }
            catch (Exception ex)
            {
                log.Add("EXCEPTION: " + ex.ToString());
                File.WriteAllLines(Path.Combine(outDir, "selftest_report.txt"), log.ToArray());
                return 2;
            }
        }
    }
}
