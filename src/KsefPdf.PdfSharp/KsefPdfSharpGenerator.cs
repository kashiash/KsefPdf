namespace KsefPdf.PdfSharp;

/// <summary>PDF faktury FA(3) przez PDFsharp (MIT): układ i treść jak w KsefPdf (wersja DevExpress), bez licencji komercyjnej.</summary>
public static class KsefPdfSharpGenerator
{
    /// <param name="xml">Oryginalne bajty XML pobrane z KSeF.</param>
    /// <param name="numerKsef">Numer KSeF drukowany w nagłówku i pod kodem QR.</param>
    /// <param name="linkWeryfikacyjny">Treść kodu QR; null = bez kodu.</param>
    public static byte[] Generuj(byte[] xml, string? numerKsef, string? linkWeryfikacyjny) =>
        KsefPdfRdzen.Generuj(xml, numerKsef, linkWeryfikacyjny, new RysownikPdfSharp());

    /// <summary>Link weryfikacyjny (KOD I): NIP sprzedawcy, data wystawienia i SHA-256 pliku w Base64URL.</summary>
    public static string LinkWeryfikacyjny(byte[] xml, string adres = "https://qr.ksef.mf.gov.pl") =>
        KsefPdfRdzen.LinkWeryfikacyjny(xml, adres);
}
