using System.Text.RegularExpressions;
using System.Xml.Linq;
using static KsefPdf.Tresc;

namespace KsefPdf;

/// <summary>Nagłówek, faktura korygowana i podmioty (Naglowek.ts, DaneFaKorygowanej.ts, Podmiot*.ts).</summary>
internal static partial class Fa3
{
    static IEnumerable<Wezel> Tytul(XElement? fa, string? nrKsef)
    {
        var name = fa.V("RodzajFaktury") switch
        {
            "VAT" => "Faktura podstawowa",
            "ZAL" => "Faktura zaliczkowa",
            "ROZ" => "Faktura rozliczeniowa",
            "KOR_ROZ" => "Faktura korygująca rozliczeniową",
            "KOR_ZAL" => "Faktura korygująca zaliczkową",
            "KOR" => fa.E("OkresFaKorygowanej") != null ? "Faktura korygująca zbiorcza (rabat)" : "Faktura korygująca",
            "UPR" => "Faktura uproszczona",
            _ => ""
        };
        var title = T(
            new Tekst { Napis = "Krajowy System ", Wlasny = new Styl(Rozmiar: 18) },
            new Tekst { Napis = "e", Wlasny = new Styl(Rozmiar: 18, Kolor: "red", Gruby: true) },
            new Tekst { Napis = "-Faktur", Wlasny = new Styl(Rozmiar: 18, Gruby: true) });
        yield return title;
        yield return F("Numer Faktury:", "ValueMedium").Wyrownaj(Wyrownanie.Prawo);
        var number = Regex.Replace(fa.V("P_2") ?? "", @"\s+", " ").Trim();
        yield return F(number, "HeaderPosition").Wyrownaj(Wyrownanie.Prawo);
        yield return F(name, ["ValueMedium", "Default"]).Wyrownaj(Wyrownanie.Prawo);
        if (!string.IsNullOrEmpty(nrKsef))
            yield return T(F("Numer KSeF:", "LabelMedium"), T(" "), F(nrKsef, "ValueMedium")).Wyrownaj(Wyrownanie.Prawo);
    }

    static Stos DaneFaKorygowanej(XElement? fa)
    {
        var result = new List<Wezel>();
        var first = new List<Wezel>();
        var second = new List<Wezel>();
        bool previous = false;
        if (fa != null)
        {
            var corrected = fa.L("DaneFaKorygowanej");
            if (fa.E("NrFaKorygowany") != null) first.Add(Et("Poprawny numer faktury korygowanej: ", fa.V("NrFaKorygowany")));
            if (fa.E("PrzyczynaKorekty") != null) first.Add(Et("Przyczyna korekty dla faktur korygujących: ", fa.V("PrzyczynaKorekty")));
            if (fa.V("TypKorekty") is { } type) first.Add(Et("Typ skutku korekty: ", Stale.TypKorekty.GetValueOrDefault(type, type)));
            if (first.Count > 0) first.Insert(0, Naglowek("Dane faktury korygowanej"));

            void Data_(XElement item, List<Wezel> column)
            {
                if (item.E("DataWystFaKorygowanej") != null)
                    column.Add(Et("Data wystawienia faktury, której dotyczy faktura korygująca: ", item.V("DataWystFaKorygowanej"), "Date"));
                if (item.E("NrFaKorygowanej") != null) column.Add(Et("Numer faktury korygowanej: ", item.V("NrFaKorygowanej")));
                if (item.E("NrKSeFFaKorygowanej") != null) column.Add(Et("Numer KSeF faktury korygowanej: ", item.V("NrKSeFFaKorygowanej")));
            }

            if (corrected.Count == 1)
            {
                second.Add(Naglowek("Dane identyfikacyjne faktury korygowanej"));
                Data_(corrected[0], second);
                result.Add(first.Count > 0 ? DwieKolumny(S(first), S(second)) : DwieKolumny(S(second), S()));
                previous = true;
                first = [];
                second = [];
            }
            else
            {
                if (first.Count > 1)
                {
                    result.Add(DwieKolumny(S(first), S()));
                    previous = true;
                }
                first = [];
                for (int i = 0; i < corrected.Count; i++)
                {
                    var column = i % 2 == 0 ? first : second;
                    column.Add(Naglowek($"Dane identyfikacyjne faktury korygowanej {i + 1}"));
                    Data_(corrected[i], column);
                }
            }
        }
        if (first.Count > 0 && second.Count > 0) result.Add(Sekcja([DwieKolumny(S(first), S(second), false)], previous));
        return Sekcja(result, true);
    }

    // ---------------- podmioty ----------------

    static List<Wezel> Adres(XElement? a)
    {
        var result = new List<Wezel>();
        if (a.E("AdresL1") != null) result.Add(F(a.V("AdresL1"), "Value"));
        if (a.E("AdresL2") != null) result.Add(F(a.V("AdresL2"), "Value"));
        if (a.E("KodKraju") != null) result.Add(F(Kraj(a.V("KodKraju")), "Value"));
        result.Add(Et("GLN: ", a.V("GLN")));
        return result;
    }

    static Tekst Srodtytul(string text) => F(text, ["Label", "LabelMargin"]);

    static List<Wezel> DaneKontaktowe(List<XElement> list) => list.Select(d => (Wezel)(
        d.E("Email") != null || d.E("Telefon") != null
            ? S(Et("E-mail: ", d.V("Email")), Et("Tel.: ", d.V("Telefon")))
            : T("-"))).ToList();

    static List<Wezel> Identyfikacja1(XElement? d) => [Et("NIP: ", d.V("NIP")), Et("Nazwa: ", d.V("Nazwa"))];

    static List<Wezel> Identyfikacja2(XElement? d)
    {
        var result = new List<Wezel> { Et("NIP: ", d.V("NIP")) };
        if (d.V("NrVatUE") != null)
            result.Add(Fragmenty(("Numer VAT-UE: ", "Label", ""), (d.V("KodUE"), "Value", ""), (" ", "Label", ""), (d.V("NrVatUE"), "Value", "")));
        if (d.V("NrID") != null)
            result.Add(Fragmenty(("Identyfikator podatkowy inny: ", "Label", ""), (d.V("KodKraju"), "Value", ""), (" ", "Label", ""), (d.V("NrID"), "Value", "")));
        if (d.V("BrakID") == "1") result.Add(F("Brak identyfikatora", "Label"));
        result.Add(Et("Nazwa: ", d.V("Nazwa")));
        return result;
    }

    static List<Wezel> Identyfikacja3(XElement? d)
    {
        var result = new List<Wezel>();
        if (d == null) return result;
        if (d.V("NIP") != null) result.Add(Et("NIP: ", d.V("NIP"), "Default"));
        else if (d.V("IDWew") != null) result.Add(Et("Identyfikator wewnętrzny: ", d.V("IDWew"), "Default"));
        else if (d.V("KodUE") != null)
            result.Add(Fragmenty(("Numer VAT-UE: ", "Label", ""), (d.V("KodUE"), "Default", ""), ("", "Label", ""), (d.V("NrVatUE"), "Default", "")));
        else if (d.V("NrID") != null)
            result.Add(Fragmenty(("Identyfikator podatkowy inny: ", "Label", ""), (d.V("KodKraju"), "Default", ""), ("", "Label", ""), (d.V("NrID"), "Default", "")));
        else if (d.V("BrakID") == "1") result.Add(Et("Brak identyfikatora", " ", "Default"));
        if (d.V("Nazwa") != null) result.Add(Et("Nazwa: ", d.V("Nazwa"), "Default"));
        return result;
    }

    static List<Wezel> Podmiot1(XElement? p)
    {
        var result = new List<Wezel> { Naglowek("Sprzedawca"), Et("Numer EORI: ", p.V("NrEORI")), Et("Prefiks VAT: ", p.V("PrefiksPodatnika")) };
        if (p.E("DaneIdentyfikacyjne") is { } id) result.AddRange(Identyfikacja1(id));
        if (p.E("Adres") is { } address) { result.Add(Srodtytul("Adres")); result.Add(S(Adres(address))); }
        if (p.E("AdresKoresp") is { } mail) { result.Add(Srodtytul("Adres do korespondencji")); result.AddRange(Adres(mail)); }
        if (p.E("DaneKontaktowe") != null) { result.Add(Srodtytul("Dane kontaktowe")); result.AddRange(DaneKontaktowe(p.L("DaneKontaktowe"))); }
        if (p.V("StatusInfoPodatnika") is { } status) result.Add(Et("Status podatnika: ", Mapa(status, Stale.StatusPodatnika)));
        return result;
    }

    static IEnumerable<Wezel> Znaczniki(XElement? p)
    {
        if (p.E("JST") != null)
            yield return Et("Faktura dotyczy jednostki podrzędnej JST: ", p.V("JST") == "1" ? "TAK" : "NIE", "Default", new Styl(MarginesG: 8));
        if (p.E("GV") != null)
            yield return Et("Faktura dotyczy członka grupy GV: ", p.V("GV") == "1" ? "TAK" : "NIE", "Default",
                p.E("JST") != null ? null : new Styl(MarginesG: 8));
    }

    static List<Wezel> Podmiot2(XElement? p)
    {
        var result = new List<Wezel> { Naglowek("Nabywca"), Et("Identyfikator nabywcy: ", p.V("IDNabywcy")), Et("Numer EORI: ", p.V("NrEORI")) };
        if (p.E("DaneIdentyfikacyjne") is { } id) result.AddRange(Identyfikacja2(id));
        if (p.E("Adres") is { } address) { result.Add(Srodtytul("Adres")); result.Add(S(Adres(address))); }
        if (p.E("AdresKoresp") is { } mail) { result.Add(Srodtytul("Adres do korespondencji")); result.AddRange(Adres(mail)); }
        if (p.E("DaneKontaktowe") != null || p.E("NrKlienta") != null)
        {
            result.Add(Srodtytul("Dane kontaktowe"));
            result.AddRange(DaneKontaktowe(p.L("DaneKontaktowe")));
            result.Add(Et("Numer klienta: ", p.V("NrKlienta")));
        }
        result.AddRange(Znaczniki(p));
        return result;
    }

    static List<Wezel> Podmiot1K(XElement? p, XElement before)
    {
        var result = new List<Wezel> { Naglowek("Sprzedawca") };
        var common = new List<Wezel> { Naglowek("Dane identyfikacyjne"), Et("Numer EORI: ", p.V("NrEORI")) };
        if (p.E("DaneIdentyfikacyjne") is { } id) common.AddRange(Identyfikacja1(id));
        if (p.E("DaneKontaktowe") != null)
        {
            common.Add(Naglowek("Dane kontaktowe"));
            common.Add(S(DaneKontaktowe(p.L("DaneKontaktowe"))));
        }
        if (p.E("StatusInfoPodatnika") != null)
            common.Add(Et("Status podatnika: ", Mapa(p.V("StatusInfoPodatnika"), Stale.StatusPodatnika)));
        result.Add(S(common));

        List<Wezel> Content(XElement? x, string header)
        {
            var c = new List<Wezel> { Naglowek(header) };
            if (x.V("PrefiksPodatnika") != null) c.Add(Et("Prefiks VAT: ", x.V("PrefiksPodatnika")));
            if (x.E("DaneIdentyfikacyjne") is { } d) c.AddRange(Identyfikacja1(d));
            if (x.E("Adres") is { } a) { c.Add(Srodtytul("Adres")); c.Add(S(Adres(a))); }
            return c;
        }
        var left = Content(before, "Treść korygowana");
        var right = Content(p, "Treść korygująca");
        if (p.E("AdresKoresp") is { } mail) { right.Add(Srodtytul("Adres do korespondencji")); right.Add(S(Adres(mail))); }
        result.Add(Rowne(left, right));
        result.Add(Odstep(1));
        return result;
    }

    static List<Wezel> Podmiot2K(XElement? p, XElement before)
    {
        var result = new List<Wezel> { Kreska(), Naglowek("Nabywca") };
        var first = new List<Wezel> { Naglowek("Dane identyfikacyjne"), Et("Numer EORI: ", p.V("NrEORI")) };
        if (p.E("DaneIdentyfikacyjne") is { } id) first.AddRange(Identyfikacja2(id));
        first.Add(Srodtytul("Dane kontaktowe"));
        if (p.E("NrKlienta") != null) first.Add(Et("Numer klienta: ", p.V("NrKlienta")));
        if (p.E("DaneKontaktowe") != null) first.Add(S(DaneKontaktowe(p.L("DaneKontaktowe"))));
        first.AddRange(Znaczniki(p));
        result.Add(new Kolumny { Lista = [new Kolumna { Tresc = S(first) }, new Kolumna { Tresc = S() }], Odstep = 20 });

        var second = new List<Wezel>();
        List<Wezel> Content(XElement? x, string header)
        {
            var c = new List<Wezel> { Naglowek(header) };
            if (x.V("IDNabywcy") != null) c.Add(Et("Identyfikator nabywcy: ", x.V("IDNabywcy")));
            if (x.E("DaneIdentyfikacyjne") is { } d) c.AddRange(Identyfikacja2(d));
            if (x.E("Adres") is { } a) { c.Add(Srodtytul("Adres")); c.Add(S(Adres(a))); }
            return c;
        }
        if (before.E("DaneIdentyfikacyjne") != null)
        {
            first = Content(before, "Treść korygowana");
            second = Content(p, "Treść korygująca");
        }
        if (p.E("AdresKoresp") is { } mail) { second.Add(Srodtytul("Adres do korespondencji")); second.Add(S(Adres(mail))); }
        result.Add(Rowne(first, second));
        result.Add(Odstep(1));
        return result;
    }

    static List<Wezel> Podmiot3(XElement p, int index)
    {
        var first = new List<Wezel> { Naglowek($"Podmiot inny {index + 1}"), Et("Identyfikator nabywcy: ", p.V("IDNabywcy")), Et("Numer EORI: ", p.V("NrEORI")) };
        first.AddRange(Identyfikacja3(p.E("DaneIdentyfikacyjne")));
        first.Add(Et("Rola: ", Mapa(p.V("Rola"), Stale.RolaPodmiotu3)));
        first.Add(Et("Rola inna: ", p.V("OpisRoli")));
        first.Add(Et("Udział: ", p.V("Udzial"), "Percentage"));
        var second = new List<Wezel>();
        if (p.E("Adres") is { } address) { second.Add(Srodtytul("Adres")); second.Add(S(Adres(address))); }
        if (p.E("AdresKoresp") is { } mail) { second.Add(Srodtytul("Adres do korespondencji")); second.AddRange(Adres(mail)); }
        if (p.E("DaneKontaktowe") != null || p.E("NrKlienta") != null)
        {
            second.Add(Srodtytul("Dane kontaktowe"));
            second.AddRange(DaneKontaktowe(p.L("DaneKontaktowe")));
            if (p.E("NrKlienta") != null) second.Add(Et("Numer klienta: ", p.V("NrKlienta")));
        }
        return [Kreska(), DwieKolumny(S(first), S(second))];
    }

    static List<Wezel> Podmiot3K(XElement p, XElement? before, int index)
    {
        var result = new List<Wezel> { Kreska(), Naglowek($"Podmiot inny {index + 1}") };
        if (p.V("NrEORI") != null || p.V("Rola") != null || p.V("OpisRoli") != null || p.V("Udzial") != null)
        {
            result.Add(Naglowek("Dane identyfikacyjne"));
            result.Add(Et("Numer EORI: ", p.V("NrEORI")));
            result.Add(Et("Rola: ", Mapa(p.V("Rola"), Stale.RolaPodmiotu3)));
            result.Add(Et("Rola inna: ", p.V("OpisRoli")));
            result.Add(Et("Udział: ", p.V("Udzial"), "Percentage"));
        }
        if (p.E("DaneKontaktowe") != null || p.V("NrKlienta") != null)
        {
            result.Add(S(DaneKontaktowe(p.L("DaneKontaktowe"))));
            result.Add(Et("Numer klienta: ", p.V("NrKlienta")));
        }
        var left = new List<Wezel> { Naglowek("Treść korygowana"), Et("Identyfikator nabywcy: ", before.V("IDNabywcy")) };
        if (before.E("DaneIdentyfikacyjne") is { } d1) left.Add(S(Identyfikacja2(d1)));
        if (before.E("Adres") is { } a1) left.Add(S(PodmiotAdres(a1)));
        var right = new List<Wezel> { Naglowek("Treść korygująca"), Et("Identyfikator nabywcy: ", p.V("IDNabywcy")) };
        if (p.E("DaneIdentyfikacyjne") is { } d2) right.Add(S(Identyfikacja2(d2)));
        if (p.E("Adres") is { } a2) right.Add(S(PodmiotAdres(a2)));
        if (p.E("AdresKoresp") is { } mail) right.Add(S(PodmiotAdres(mail, "Adres korespondencyjny")));
        result.Add(DwieKolumny(S(left), S(right)));
        return result;
    }

    static List<Wezel> PodmiotAdres(XElement? a, string title = "Adres", bool subHeader = false, double g = 8, double d = 8)
    {
        if (a == null) return [];
        var result = new List<Wezel> { subHeader ? Podnaglowek(title, g, d) : Naglowek(title, g, d) };
        result.AddRange(Adres(a));
        return result;
    }

    static List<Wezel> Upowazniony(XElement? p)
    {
        if (p == null) return [];
        var result = new List<Wezel> { Naglowek("Podmiot upoważniony") };
        if (p.V("RolaPU") is { } role) result.Add(Et("Rola: ", Mapa(role, Stale.RolaUpowaznionego)));
        if (p.V("NrEORI") != null) result.Add(Et("Numer EORI: ", p.V("NrEORI")));
        if (p.E("DaneIdentyfikacyjne") is { } id) result.Add(S(Identyfikacja1(id)));
        var rest = PodmiotAdres(p.E("Adres"));
        rest.AddRange(PodmiotAdres(p.E("AdresKoresp"), "Adres korespondencyjny"));
        if (p.E("DaneKontaktowe") != null)
        {
            rest.Add(F("Dane kontaktowe", "Description"));
            foreach (var k in p.L("DaneKontaktowe"))
            {
                if (k.V("EmailPU") != null) rest.Add(Et("E-mail: ", k.V("EmailPU")));
                if (k.V("TelefonPU") != null) rest.Add(Et("Tel.: ", k.V("TelefonPU")));
                rest.Add(Odstep(1));
            }
        }
        result.Add(S(rest));
        return result;
    }

    static Stos Podmioty(XElement invoice)
    {
        var fa = invoice.E("Fa");
        var result = new List<Wezel>();
        var buyersBefore = fa.L("Podmiot2K");
        var others = invoice.L("Podmiot3");
        var buyer = invoice.E("Podmiot2");

        if (fa.E("Podmiot1K") != null || buyersBefore.Count > 0)
        {
            if (fa.E("Podmiot1K") is { } sellerBefore) result.Add(S(Podmiot1K(invoice.E("Podmiot1"), sellerBefore)));
            else if (invoice.E("Podmiot1") is { } seller) result.Add(S(Podmiot1(seller)));

            var match = buyersBefore.FirstOrDefault(p => p.V("IDNabywcy") == buyer.V("IDNabywcy"));
            if (match != null) result.Add(S(Podmiot2K(buyer, match)));
            else if (buyer != null) result.Add(Sekcja(Podmiot2(buyer), true));
        }
        else
        {
            var columns = Rowne(Podmiot1(invoice.E("Podmiot1")), Podmiot2(buyer)).Margines(0, 0, 0, 8);
            result.Add(S(columns));
        }

        // dodatkowy nabywca (rola 4) z danymi przed korektą
        bool additionalBuyer = others.Any(p => p.V("Rola") == "4");
        for (int i = 0; i < others.Count; i++)
        {
            var before = additionalBuyer && others[i].V("Rola") == "4"
                ? buyersBefore.FirstOrDefault(p => p.V("IDNabywcy") == others[i].V("IDNabywcy"))
                : null;
            result.Add(S(before != null ? Podmiot3K(others[i], before, i) : Podmiot3(others[i], i)));
            if (i < others.Count - 1) result.Add(T("").Margines(0, 8, 0, 0));
        }
        result.Add(S(Upowazniony(invoice.E("PodmiotUpowazniony"))));
        return Sekcja(result, true, 0);
    }
}
