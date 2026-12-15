using System.Drawing;
using global::PdfSharp.Drawing;
using global::PdfSharp.Fonts;
using global::PdfSharp.Pdf;

namespace KsefPdf.PdfSharp;

/// <summary>Zapis stron przez PDFsharp. Układ 72 dpi: jednostki to punkty. Fonty Roboto są osadzone w rdzeniu i wstrzykiwane przez IFontResolver.</summary>
internal sealed class RysownikPdfSharp : IRysownik
{
    const string Zwykla = "Roboto", Gruba = "Roboto Medium";

    sealed class Resolver : IFontResolver
    {
        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
            familyName switch
            {
                Zwykla => new FontResolverInfo("Roboto-Regular"),
                Gruba => new FontResolverInfo("Roboto-Medium"),
                _ => null
            };

        public byte[]? GetFont(string faceName) =>
            faceName switch
            {
                "Roboto-Regular" => Font.Zwykly.Bytes,
                "Roboto-Medium" => Font.Gruby.Bytes,
                _ => null
            };
    }

    static readonly Lazy<bool> fonts = new(() =>
    {
        // Globalny resolver ustawiamy tylko, jeśli aplikacja nie ma własnego (wtedy musi znać "Roboto" i "Roboto Medium").
        GlobalFontSettings.FontResolver ??= new Resolver();
        return true;
    });

    public byte[] Zapisz(IReadOnlyList<IReadOnlyList<Rysunek>> pages)
    {
        _ = fonts.Value;
        using var document = new PdfDocument();
        document.Info.Creator = "KsefPdf";

        var brushes = new Dictionary<string, XSolidBrush>();
        var used = new Dictionary<(Font, double), XFont>();
        XSolidBrush Brush(string color) => brushes.TryGetValue(color, out var b) ? b : brushes[color] = new XSolidBrush(Kolor(color));
        XFont Czcionka(Slowo s) => used.TryGetValue((s.Font, s.Rozmiar), out var f) ? f
            : used[(s.Font, s.Rozmiar)] = new XFont(s.Font == Font.Gruby ? Gruba : Zwykla, s.Rozmiar, XFontStyleEx.Regular);

        foreach (var page in pages)
        {
            var p = document.AddPage();
            p.Width = XUnit.FromPoint(KsefPdfRdzen.SzerokoscStrony);
            p.Height = XUnit.FromPoint(KsefPdfRdzen.WysokoscStrony);
            using var g = XGraphics.FromPdfPage(p);
            foreach (var item in page.OrderBy(r => r.Warstwa))
                switch (item)
                {
                    case Prostokat r:
                        g.DrawRectangle(Brush(r.Kolor), r.X, r.Y, r.W, r.H);
                        break;
                    case Linia l:
                        g.DrawLine(new XPen(Kolor(l.Kolor), l.Grubosc), l.X1, l.Y1, l.X2, l.Y2);
                        break;
                    case Napis n:
                        var baseline = n.Y + n.Styl.Wznios;
                        foreach (var (part, dx) in n.Styl.Font.Odcinki(n.Tekst, n.Styl.Rozmiar))
                            g.DrawString(part, Czcionka(n.Styl), Brush(n.Styl.Kolor), new XPoint(n.X + dx, baseline), XStringFormats.BaseLineLeft);
                        if (n.Styl.Link != null && Uri.TryCreate(n.Styl.Link, UriKind.Absolute, out var uri))
                        {
                            var h = n.Styl.Font.LineHeight * n.Styl.Rozmiar;
                            // PdfRectangle liczy od lewego dolnego rogu strony.
                            p.AddWebLink(new PdfRectangle(new XRect(n.X, KsefPdfRdzen.WysokoscStrony - n.Y - h, n.Szerokosc, h)), uri.AbsoluteUri);
                        }
                        break;
                }
        }

        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    static XColor Kolor(string c) => c switch
    {
        "black" => XColors.Black,
        "white" => XColors.White,
        "red" => XColors.Red,
        "blue" => XColors.Blue,
        _ => XColor.FromArgb(ColorTranslator.FromHtml(c).ToArgb())
    };
}
