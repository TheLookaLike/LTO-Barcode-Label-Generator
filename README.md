# LTO Barcode-Label-Generator (Windows Desktop Edition)

A standalone, zero-dependency Microsoft Windows desktop clone of [tapelabel.de](https://tapelabel.de/) for generating printable LTO Ultrium tape barcode labels.

Developed by **Ahmed Samir** — **AM for Computers and Consulting**  
Website: [www.am4computers.com](https://www.am4computers.com)  
Email: [info@am4computers.com](mailto:info@am4computers.com)

## Features

- **100% `tapelabel.de` Parity**:
  - **Libraries**: IBM and other (6-char VOLSER + media type) & Qualstar (8-char VOLSER + media type)
  - **All 32 Tape Types**: LTO-1 through LTO-10, LTO-8 Type M (`M8`), WORM (`LR`–`LH`), Cleaning (`CU`, `C1`–`C9`), and No Media Type (`00`)
  - **Code 39 Barcode Engine**: Exact ISO/IEC 16388 Code 39 encoding with optional Modulo-43 check digit (encoded in barcode only)
  - **All 4 Text Orientations**: Horizontal (barcode bottom/top) and Vertical (barcode right/left)
  - **Font & Barcode Scaling**: Independent scaling factors (`fsca`, `bsca`)
  - **Color Schemes**: Monochrome, Monochrome with Comment on Every Label, Full IBM/LTO 10-Color Palette, Only Colored Numbers, plus custom Prefix & Suffix background color overrides
  - **All 13 Stock Label Templates**: `blank`, `blanknobrd`, `OL173`, `OL173brd`, `3484`, `5161`, `5162`, `L5366`, `L7162`, `4459`, `NETC`, `OLPP`, `OLPP2` with exact millimeter coordinates
  - **Precision Alignment**: Horizontal/Vertical offsets (`+/- mm`), Horizontal whitespace (`0–3 mm`), Comment offset, Debug millimeter grid, and Hide infotext
- **Desktop Upgrades**:
  - **Real-Time Live Preview**: Simultaneous zoomed single-label preview + full multi-page sheet preview
  - **No 200-Label Limit**: Generate up to 10,000 labels in one document
  - **Pure Vector PDF 1.4 Output**: Standalone PDF engine (no external tools, Ghostscript, or internet required)
  - **Direct 1:1 Windows Printing**: Native Windows Print Dialog calibrated in physical millimeters
  - **300 DPI PNG Export** & interactive **Supported Labels** reference table

## Building & Running

No external SDKs or NuGet packages are required—builds directly with the built-in Windows .NET Framework 4.x compiler:

```powershell
.\build.ps1
```

Output executable: `bin\Release\TapeLabelGenerator.exe`

You can also open `TapeLabelGenerator.csproj` in Visual Studio or build with `MSBuild.exe`.

## License

This project is licensed under the [MIT License](LICENSE).

## Contact

**Ahmed Samir**  
AM for Computers and Consulting  
[www.am4computers.com](https://www.am4computers.com)  
[info@am4computers.com](mailto:info@am4computers.com)
