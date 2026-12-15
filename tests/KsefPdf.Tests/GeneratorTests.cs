using DevExpress.Pdf;
using Xunit;

namespace KsefPdf.Tests;

public class GeneratorTests
{
    [Fact]
    public void Generuj_ZwracaPdfZKwotaIStronami()
    {
        var xml = FakturaSyntetyczna.Bajty;
        var link = KsefPdfGenerator.LinkWeryfikacyjny(xml);

        var pdf = KsefPdfGenerator.Generuj(xml, "1111111111-20260115-AAAAAAAAAAAA-00", link);

        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
        using var processor = new PdfDocumentProcessor();
        using var ms = new MemoryStream(pdf);
        processor.LoadDocument(ms);
        Assert.True(processor.Document.Pages.Count > 0);
        var text = string.Concat(Enumerable.Range(1, processor.Document.Pages.Count).Select(processor.GetPageText));
        Assert.Contains("1230", text.Replace(" ", "").Replace(" ", ""));
    }

    [Fact]
    public void LinkWeryfikacyjny_ZawieraNipDateIHash()
    {
        var link = KsefPdfGenerator.LinkWeryfikacyjny(FakturaSyntetyczna.Bajty);
        Assert.StartsWith("https://qr.ksef.mf.gov.pl/invoice/1111111111/15-01-2026/", link);
    }

    [Fact]
    public void Generuj_InnaWersjaNizFa3_RzucaNotSupported()
    {
        var xml = System.Text.Encoding.UTF8.GetBytes(FakturaSyntetyczna.Xml.TrimStart().Replace("FA (3)", "FA (2)"));
        Assert.Throws<NotSupportedException>(() => KsefPdfGenerator.Generuj(xml, null, null));
    }
}
