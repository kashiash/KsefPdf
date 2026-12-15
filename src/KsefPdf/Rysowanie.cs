using System.Drawing;
using DevExpress.Drawing;
using DevExpress.Pdf;

namespace KsefPdf;

/// <summary>Zapis stron przez PdfDocumentProcessor (DevExpress Office File API). Układ 72 dpi: jednostki to punkty.</summary>
internal sealed class Rysowanie : IRysownik
{
    static readonly Lazy<bool> fonts = new(() =>
    {
        DXFontRepository.Instance.AddFont(Font.Zwykly.Bytes);
        DXFontRepository.Instance.AddFont(Font.Gruby.Bytes);
        return true;
    });

    public byte[] Zapisz(IReadOnlyList<IReadOnlyList<Rysunek>> pages)
    {
        _ = fonts.Value;
        using var processor = new PdfDocumentProcessor();
        using var output = new MemoryStream();
        processor.CreateEmptyDocument();

        var brushes = new Dictionary<string, DXSolidBrush>();
        var used = new Dictionary<(Font, double), DXFont>();
        DXSolidBrush Brush(string color) => brushes.TryGetValue(color, out var b) ? b : brushes[color] = new DXSolidBrush(Color(color));
        DXFont Czcionka(Slowo s) => used.TryGetValue((s.Font, s.Rozmiar), out var f) ? f
            : used[(s.Font, s.Rozmiar)] = new DXFont(s.Font == Font.Gruby ? "Roboto Medium" : "Roboto", (float)s.Rozmiar);
        var format = new PdfStringFormat(PdfStringFormat.GenericTypographic);
        format.FormatFlags |= PdfStringFormatFlags.NoWrap | PdfStringFormatFlags.NoClip | PdfStringFormatFlags.MeasureTrailingSpaces;

        foreach (var page in pages)
        {
            using var g = processor.CreateGraphics();
            foreach (var item in page.OrderBy(r => r.Warstwa))
                switch (item)
                {
                    case Prostokat r:
                        g.FillRectangle(Brush(r.Kolor), new RectangleF((float)r.X, (float)r.Y, (float)r.W, (float)r.H));
                        break;
                    case Linia l:
                        using (var pen = new DXPen(Color(l.Kolor), (float)l.Grubosc))
                            g.DrawLine(pen, (float)l.X1, (float)l.Y1, (float)l.X2, (float)l.Y2);
                        break;
                    case Napis n:
                        foreach (var (part, dx) in n.Styl.Font.Odcinki(n.Tekst, n.Styl.Rozmiar))
                            g.DrawString(part, Czcionka(n.Styl), Brush(n.Styl.Kolor), new PointF((float)(n.X + dx), (float)n.Y), format);
                        if (n.Styl.Link != null && Uri.TryCreate(n.Styl.Link, UriKind.Absolute, out var uri))
                            g.AddLinkToUri(new RectangleF((float)n.X, (float)n.Y, (float)n.Szerokosc, (float)(n.Styl.Font.LineHeight * n.Styl.Rozmiar)), uri);
                        break;
                }
            processor.RenderNewPage(new PdfRectangle(0, 0, KsefPdfRdzen.SzerokoscStrony, KsefPdfRdzen.WysokoscStrony), g, 72, 72);
        }

        processor.Document.Creator = "KsefPdf";
        processor.Document.Producer = "KsefPdf";
        processor.SaveDocument(output);
        foreach (var b in brushes.Values) b.Dispose();
        return output.ToArray();
    }

    static Color Color(string c) => c switch
    {
        "black" => System.Drawing.Color.Black,
        "white" => System.Drawing.Color.White,
        "red" => System.Drawing.Color.Red,
        "blue" => System.Drawing.Color.Blue,
        _ => ColorTranslator.FromHtml(c)
    };
}
