using KsefPdf.PdfSharp;
using UglyToad.PdfPig;
using Xunit;

namespace KsefPdf.Tests;

public class PdfSharpGeneratorTests
{
    [Fact]
    public void Generuj_ZwracaPdfZKwotaIStronami()
    {
        var xml = FakturaSyntetyczna.Bajty;
        var link = KsefPdfSharpGenerator.LinkWeryfikacyjny(xml);

        var pdf = KsefPdfSharpGenerator.Generuj(xml, "1111111111-20260115-AAAAAAAAAAAA-00", link);

        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
        using var doc = PdfDocument.Open(pdf);
        Assert.True(doc.NumberOfPages > 0);
        var text = string.Concat(doc.GetPages().Select(p => p.Text)).Replace(" ", "").Replace("\u00a0", "");
        Assert.Contains("1230", text);
        Assert.Contains("FV/TEST/1", text);
    }

    [Fact]
    public void Generuj_DodajeLinkWeryfikacyjny()
    {
        var xml = FakturaSyntetyczna.Bajty;
        var pdf = KsefPdfSharpGenerator.Generuj(xml, "1111111111-20260115-AAAAAAAAAAAA-00", KsefPdfSharpGenerator.LinkWeryfikacyjny(xml));
        using var doc = PdfDocument.Open(pdf);
        Assert.Contains(doc.GetPages().SelectMany(p => p.GetAnnotations()), a => a.Action is UglyToad.PdfPig.Actions.UriAction);
    }

    [Fact]
    public void LinkWeryfikacyjny_ZawieraNipDateIHash()
    {
        var link = KsefPdfSharpGenerator.LinkWeryfikacyjny(FakturaSyntetyczna.Bajty);
        Assert.StartsWith("https://qr.ksef.mf.gov.pl/invoice/1111111111/15-01-2026/", link);
    }

    [Fact]
    public void Generuj_InnaWersjaNizFa3_RzucaNotSupported()
    {
        var xml = System.Text.Encoding.UTF8.GetBytes(FakturaSyntetyczna.Xml.TrimStart().Replace("FA (3)", "FA (2)"));
        Assert.Throws<NotSupportedException>(() => KsefPdfSharpGenerator.Generuj(xml, null, null));
    }
}
