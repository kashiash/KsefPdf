namespace KsefPdf;

/// <summary>PDF faktury FA(3): układ i treść jak w CIRFMF/ksef-pdf-generator, bez Node i JavaScriptu. Silnik PDF: DevExpress (wymaga licencji).</summary>
public static class KsefPdfGenerator
{
    /// <param name="xml">Oryginalne bajty XML pobrane z KSeF.</param>
    /// <param name="numerKsef">Numer KSeF drukowany w nagłówku i pod kodem QR.</param>
    /// <param name="linkWeryfikacyjny">Treść kodu QR; null = bez kodu.</param>
    public static byte[] Generuj(byte[] xml, string? numerKsef, string? linkWeryfikacyjny) =>
        KsefPdfRdzen.Generuj(xml, numerKsef, linkWeryfikacyjny, new Rysowanie());

    /// <summary>Link weryfikacyjny (KOD I): NIP sprzedawcy, data wystawienia i SHA-256 pliku w Base64URL.</summary>
    public static string LinkWeryfikacyjny(byte[] xml, string adres = "https://qr.ksef.mf.gov.pl") =>
        KsefPdfRdzen.LinkWeryfikacyjny(xml, adres);
}
