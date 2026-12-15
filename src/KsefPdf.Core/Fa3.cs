using System.Xml.Linq;
using static KsefPdf.Tresc;

namespace KsefPdf;

/// <summary>Kolejność sekcji jak w FA3-generator.ts.</summary>
internal static partial class Fa3
{
    public static Stos Dokument(XElement invoice, string? nrKsef, string? link)
    {
        var fa = invoice.E("Fa");
        bool discount = fa.V("RodzajFaktury") == "KOR" && fa.V("OkresFaKorygowanej") != null;
        var content = new List<Wezel?>();
        content.AddRange(Tytul(fa, nrKsef));
        content.Add(DaneFaKorygowanej(fa));
        content.Add(Podmioty(invoice));
        content.Add(Szczegoly(fa));
        content.Add(discount ? Rabat(fa) : Pozycje(fa));
        content.Add(Zamowienie(fa));
        content.Add(PodsumowanieStawek(fa));
        content.Add(Adnotacje(fa.E("Adnotacje")));
        content.Add(DodatkoweInformacje(fa));
        content.Add(Rozliczenie(fa.E("Rozliczenie"), fa.V("KodWaluty") ?? ""));
        content.Add(Platnosc(fa.E("Platnosc")));
        content.Add(Warunki(fa.E("WarunkiTransakcji")));
        content.Add(Stopka(invoice, nrKsef, link));
        return S(content.OfType<Wezel>());
    }
}
