using UglyToad.PdfPig;
using Xunit;

namespace KsefPdf.Tests;

/// <summary>Ta sama faktura przez oba silniki (DevExpress i PDFsharp): ta sama liczba stron i ten sam tekst.</summary>
public class ParzystoscSilnikowTests
{
    static (int Strony, string[] Tekst) Wczytaj(byte[] pdf)
    {
        using var doc = PdfDocument.Open(pdf);
        var pages = doc.GetPages().ToList();
        return (pages.Count, pages.Select(p => string.Concat(p.Letters.Select(l => l.Value)).Replace(" ", "").Replace("\u00a0", "")).ToArray());
    }

    [Fact]
    public void FakturaSyntetyczna_TaSamaLiczbaStronITekst()
    {
        var xml = FakturaSyntetyczna.Bajty;
        var numer = "1111111111-20260115-AAAAAAAAAAAA-00";
        var link = KsefPdfGenerator.LinkWeryfikacyjny(xml);

        var dx = Wczytaj(KsefPdfGenerator.Generuj(xml, numer, link));
        var ps = Wczytaj(KsefPdf.PdfSharp.KsefPdfSharpGenerator.Generuj(xml, numer, link));

        Assert.Equal(dx.Strony, ps.Strony);
        Assert.Equal(dx.Tekst, ps.Tekst);
    }
}
