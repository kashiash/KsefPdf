using System.Security.Cryptography;
using System.Xml.Linq;

namespace KsefPdf;

/// <summary>Silnik rysowania stron. Rdzeń układa strony, a silnik (DevExpress, PDFsharp) zapisuje je do PDF.</summary>
public interface IRysownik
{
    /// <summary>Zapisuje gotowy układ: lista stron, każda to lista rysunków (jednostki: punkty, 72 dpi, początek w lewym górnym rogu).</summary>
    byte[] Zapisz(IReadOnlyList<IReadOnlyList<Rysunek>> strony);
}

/// <summary>Układ i treść faktury FA(3) jak w CIRFMF/ksef-pdf-generator, niezależne od silnika PDF.</summary>
public static class KsefPdfRdzen
{
    /// <summary>Wymiary strony A4 w punktach.</summary>
    public const double SzerokoscStrony = Skladacz.Szer, WysokoscStrony = Skladacz.Wys;

    /// <param name="xml">Oryginalne bajty XML pobrane z KSeF.</param>
    /// <param name="numerKsef">Numer KSeF drukowany w nagłówku i pod kodem QR.</param>
    /// <param name="linkWeryfikacyjny">Treść kodu QR; null = bez kodu.</param>
    /// <param name="rysownik">Silnik zapisujący strony do PDF.</param>
    public static byte[] Generuj(byte[] xml, string? numerKsef, string? linkWeryfikacyjny, IRysownik rysownik)
    {
        var invoice = Wczytaj(xml);
        var version = invoice.E("Naglowek").E("KodFormularza")?.Attribute("kodSystemowy")?.Value;
        if (version != "FA (3)") throw new NotSupportedException($"Obsługiwana jest tylko FA (3), a nie: {version}");

        var content = Fa3.Dokument(invoice, numerKsef, linkWeryfikacyjny);
        var root = new Styl();
        Skladacz.Zmierz(content, root);
        var document = new Skladacz();
        document.Uloz(content, root, Skladacz.Brzeg, Skladacz.Szer - 2 * Skladacz.Brzeg,
            new Punkt(0, Skladacz.Brzeg));

        // numeracja stron w dolnym marginesie
        for (int i = 0; i < document.Strony.Count; i++)
        {
            var footer = new Tekst { Napis = $"{i + 1} z {document.Strony.Count}", Wlasny = new Styl(Wyrownaj: Wyrownanie.Prawo) };
            Skladacz.Zmierz(footer, root);
            var page = new Skladacz(0, double.MaxValue);
            page.Uloz(footer, root, 0, Skladacz.Szer - Skladacz.Brzeg, new Punkt(0, 0));
            document.Strony[i].AddRange(page.Strony[0].Select(r => r.Przesun(Skladacz.Wys - Skladacz.Brzeg)));
        }
        return rysownik.Zapisz(document.Strony);
    }

    /// <summary>Link weryfikacyjny (KOD I): NIP sprzedawcy, data wystawienia i SHA-256 pliku w Base64URL.</summary>
    public static string LinkWeryfikacyjny(byte[] xml, string adres = "https://qr.ksef.mf.gov.pl")
    {
        var invoice = Wczytaj(xml);
        var nip = invoice.E("Podmiot1").E("DaneIdentyfikacyjne").V("NIP");
        var date = Tresc.Data(invoice.E("Fa").V("P_1"), "dd-MM-yyyy");
        var hash = Convert.ToBase64String(SHA256.HashData(xml)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return $"{adres}/invoice/{nip}/{date}/{hash}";
    }

    static XElement Wczytaj(byte[] xml)
    {
        using var stream = new MemoryStream(xml);
        return XDocument.Load(stream).Root!;
    }
}
