using System.Text.RegularExpressions;
using System.Xml.Linq;
using static KsefPdf.Tresc;

namespace KsefPdf;

/// <summary>Adnotacje, dodatkowe informacje, rozliczenie, płatność, warunki transakcji, transport.</summary>
internal static partial class Fa3
{
    static Stos Adnotacje(XElement? a)
    {
        var result = new List<Wezel>();
        if (a == null) return S(result);
        var first = new List<Wezel>();
        var second = new List<Wezel>();
        void Add(Wezel content, bool balance = false) => (balance && first.Count > second.Count ? second : first).Add(content);

        var exemption = a.E("Zwolnienie");
        if (exemption.V("P_19") == "1")
        {
            Add(T("Dostawa towarów lub świadczenie usług zwolnionych od podatku na podstawie art. 43 ust. 1, art. 113 ust. 1 i 9 albo przepisów wydanych na podstawie art. 82 ust. 3 lub na podstawie innych przepisów"), true);
            void Basis(string field, string document, string label)
            {
                if (exemption.V(field) is not { } value) return;
                Add(Et("Podstawa zwolnienia od podatku: ", document), true);
                Add(Et(label, value), true);
            }
            Basis("P_19A", "Przepis ustawy albo aktu wydanego na podstawie ustawy, na podstawie którego podatnik stosuje zwolnienie od podatku", "Przepis ustawy albo aktu wydanego na podstawie ustawy: ");
            Basis("P_19B", "Przepis dyrektywy 2006/112/WE, który zwalnia od podatku taką dostawę towarów lub takie świadczenie usług", "Przepis dyrektywy: ");
            Basis("P_19C", "Inna podstawa prawna wskazującą na to, że dostawa towarów lub świadczenie usług korzysta ze zwolnienia", "Inna podstawa prawna: ");
        }
        var means = a.E("NoweSrodkiTransportu");
        var p425 = means.V("P_42_5");
        if (p425 is "1" or "2")
            Add(Et("Wewnątrzwspólnotowe dostawy nowych środków transportu: ",
                p425 == "1" ? "Istnieje obowiązek wystawienia dokumentu VAT-22" : "Nie istnieje obowiązek wystawienia dokumentu VAT-22"), true);
        if (a.V("P_18A") == "1") Add(T("Mechanizm podzielonej płatności"));
        if (a.V("P_16") == "1") Add(T("Metoda kasowa"));
        if (a.V("P_18") == "1") Add(T("Odwrotne obciążenie"));
        if (a.V("P_23") == "1")
            Add(Et("VAT: ", "Faktura WE uproszczona na mocy art. 135-138 ustawy o pt/artykułu 141 dyrektywy 2006/112/WE. Podatek z tytułu dokonanej dostawy zostanie rozliczony przez ostatniego w kolejności podatnika podatku od wartości dodanej"));
        var margin = a.E("PMarzy");
        if (margin.V("P_PMarzy") == "1")
            Add(Et("Procedura marży: ",
                margin.V("P_PMarzy_3_1") == "1" ? "towary używane" :
                margin.V("P_PMarzy_3_2") == "1" ? "dzieła sztuki" :
                margin.V("P_PMarzy_2") == "1" ? "biura podróży" :
                margin.V("P_PMarzy_3_3") == "1" ? "przedmioty kolekcjonerskie i antyki" : ""));
        if (a.V("P_17") == "1") Add(T("Samofakturowanie"));

        if (first.Count > 0 || second.Count > 0)
        {
            result.Add(Odstep(1));
            result.Add(Naglowek("Adnotacje"));
            result.Add(Odstep(1));
            result.Add(Rowne(first, second));
            result.Add(Odstep(1));
        }
        if (p425 is "1" or "2") result.Add(S(NoweSrodki(means!)));
        return S(result);
    }

    static List<Wezel> NoweSrodki(XElement means)
    {
        var list = means.L("NowySrodekTransportu");
        if (list.Count == 0) return [];
        var table = new Tabela { Naglowkowe = 1, Szerokosci = ["100", "*"] };
        table.MarginesGorny(4);
        table.Wiersze.Add([F("Data dopuszczenia do użytku", "GrayBoldTitle"), F("Opis", "GrayBoldTitle")]);
        foreach (var x in list)
        {
            var lines = new List<string>();
            bool Has(params string[] names) => names.Any(n => x.V(n) != null);
            bool land = Has("P_22B", "P_22BT", "P_22B1", "P_22B2", "P_22B3", "P_22B4"), boat = Has("P_22C", "P_22C1"), air = Has("P_22D", "P_22D1");
            if (x.V("P_NrWierszaNST") is { } nr) lines.Add(nr);
            if (land) lines.Add("Dostawa dotyczy pojazdów lądowych, o których mowa w art. 2 pkt 10 lit. a ustawy");
            else if (boat) lines.Add("Dostawa dotyczy jednostek pływających, o których mowa w art. 2 pkt 10 lit. b ustawy");
            else if (air) lines.Add("Dostawa dotyczy statków powietrznych, o których mowa w art. 2 pkt 10 lit. c ustawy");
            var properties = new[] { "P_22BMK", "P_22BMD", "P_22BK", "P_22BNR", "P_22BRP" }.Select(n => x.V(n)).Where(v => v != null).ToList();
            if (properties.Count > 0) lines.Add(string.Join(", ", properties));
            if (x.V("DetailsString") is { } details) lines.Add(details);
            if (land || boat || air) lines.Add(x.V("P_22B") ?? x.V("P_22C") ?? x.V("P_22D") ?? "");
            void Labeled(string field, string label)
            {
                if (x.V(field) is { } v) lines.Add($"{label}: {v}");
            }
            Labeled("P_22C1", "Numer kadłuba nowego środka transportu");
            Labeled("P_22D1", "Numer fabryczny nowego środka transportu");
            Labeled("P_22B1", "Numer VIN");
            Labeled("P_22B2", "Numer nadwozia");
            Labeled("P_22B3", "Numer podwozia");
            Labeled("P_22B4", "Numer ramy");
            if (x.V("P_22BT") is { } bt) lines.Add(bt);
            table.Wiersze.Add([F(x.V("P_22A"), "Date"), T(string.Join("\n", lines))]);
        }
        return [table, Odstep(1)];
    }

    static Stos? DodatkoweInformacje(XElement? fa)
    {
        var content = new List<Wezel> { Naglowek("Dodatkowe informacje") };
        if (fa.V("TP") == "1") content.Add(F("- Istniejące powiązania między nabywcą a dokonującym dostawy towarów lub usługodawcą"));
        if (fa.V("FP") == "1") content.Add(F("- Faktura, o której mowa w art. 109 ust. 3d ustawy"));
        if (fa.V("ZwrotAkcyzy") == "1") content.Add(F("- Informacja dodatkowa związana ze zwrotem podatku akcyzowego zawartego w cenie oleju napędowego"));
        var descriptions = fa.L("DodatkowyOpis").Wiersze();
        if (descriptions.Count > 0)
        {
            for (int i = 0; i < descriptions.Count; i++) descriptions[i]["lp"] = (i + 1).ToString();
            content.Add(Podnaglowek("Dodatkowy opis"));
            var table = TabelaDanych(
            [
                new("lp", "Lp.", "Default", "auto"),
                new("NrWiersza", "Numer wiersza", "Default", "auto"),
                new("Klucz", "Rodzaj informacji", "Default", "auto"),
                new("Wartosc", "Treść informacji", "Default", "*")
            ], descriptions, "*").Tabela;
            table?.Margines(0, 0, 0, 0);
            content.AddRange(JesliJest(table));
        }
        return content.Count > 1 ? Sekcja(content, true) : null;
    }

    static Stos? Rozliczenie(XElement? r, string currency)
    {
        if (r == null) return null;
        var charges = r.L("Obciazenia").Wiersze();
        var deductions = r.L("Odliczenia").Wiersze();
        List<Wezel> Side(string header, string reason, List<Dictionary<string, string>> rows, string totalLabel, string totalField)
        {
            var side = new List<Wezel> { Podnaglowek(header) };
            side.AddRange(JesliJest(TabelaDanych(
                [new("Powod", reason, "Default", "*"), new("Kwota", "Kwota", "Currency", "auto")], rows, "*", 20).Tabela));
            side.Add(Et(totalLabel, r.V(totalField), "Currency", new Styl(Wyrownaj: Wyrownanie.Prawo)));
            return side;
        }
        var left = Side("Obciążenia", "Powód obciążenia", charges, "Suma kwot obciążenia: ", "SumaObciazen");
        var right = Side("Odliczenia", "Powód odliczenia", deductions, "Suma kwot odliczenia: ", "SumaOdliczen");

        var result = new List<Wezel> { Naglowek("Rozliczenie", 8, 4) };
        if (charges.Count > 0 && deductions.Count > 0) result.Add(Rowne(left, right));
        else if (charges.Count > 0) result.Add(DwieKolumny(S(left), S(), false));
        else if (deductions.Count > 0) result.Add(DwieKolumny(S(), S(right), false));

        void Total(string label, string value) => result.Add(
            S(T(F(label, "LabelGreater"), F(value, "CurrencyGreaterWithSeparator", currency))).Wyrownaj(Wyrownanie.Prawo).Margines(0, 8, 0, 0));
        if (r.V("DoZaplaty") is { } pay) Total("Do zapłaty: ", pay);
        else if (r.V("DoRozliczenia") is { } settle) Total("Do rozliczenia: ", settle);
        return Sekcja(result, true);
    }

    static List<Wezel> RachunekBankowy(XElement account, string title)
    {
        Wezel[] Row(string label, Wezel value) => [F(label, "GrayBoldTitle"), value];
        var table = new Tabela { Szerokosci = ["auto", "*"], Nierozdzielny = true };
        table.Wiersze =
        [
            Row("Pełny numer rachunku", F(account.V("NrRB"), "AccountNumber")),
            Row("Kod SWIFT", F(account.V("SWIFT"), "Default")),
            Row("Rachunek własny banku", F(Lamliwy(Mapa(account.V("RachunekWlasnyBanku"), Stale.RachunekWlasny), 20), "Default")),
            Row("Nazwa banku", F(Lamliwy(account.V("NazwaBanku") ?? "", 20), "Default")),
            Row("Opis rachunku", F(Lamliwy(account.V("OpisRachunku") ?? "", 20), "Default"))
        ];
        return [Sekcja([S(Naglowek(title + " ", 12, 8), table)], false)];
    }

    static Stos? Platnosc(XElement? p)
    {
        if (p == null) return null;
        var terms = p.L("TerminPlatnosci");
        var partial = p.L("ZaplataCzesciowa");
        var result = new List<Wezel> { Kreska(), Naglowek("Płatność") };
        const string info = "Informacja o płatności: ";

        if (p.V("Zaplacono") == "1")
        {
            result.Add(Et(info, "Zapłacono"));
            result.Add(Et("Data zapłaty: ", p.V("DataZaplaty"), "Date"));
        }
        else if (p.V("ZnacznikZaplatyCzesciowej") is "1" or "2")
        {
            result.Add(Et(info, "Zapłata częściowa"));
            result.Add(Et("Informacja o płatności (kontynuacja): ",
                p.V("ZnacznikZaplatyCzesciowej") == "1" ? "Zapłacono w części" : "Zapłacono całość w częściach"));
        }
        if (p.V("FormaPlatnosci") is { } form) result.Add(Et("Forma płatności: ", Mapa(form, Stale.FormaPlatnosci)));
        else if (p.V("OpisPlatnosci") is { } other)
        {
            result.Add(Et("Forma płatności: ", "Płatność inna"));
            result.Add(Et("Opis płatności innej: ", other));
        }

        bool descriptions = terms.Any(t => t.E("TerminOpis") != null);
        var termColumns = new List<Pole> { new("Termin", "Termin płatności", "Date") };
        if (descriptions) termColumns.Add(new("TerminOpis", "Opis płatności", "Date"));
        var termRows = terms.Select(t =>
        {
            var row = t.Wiersz();
            if (descriptions)
            {
                var d = t.E("TerminOpis");
                row["TerminOpis"] = $"{d.V("Ilosc")} {d.V("Jednostka")} {d.V("ZdarzeniePoczatkowe")}";
            }
            return row;
        }).ToList();
        var termTable = TabelaDanych(termColumns, termRows, "*", 20).Tabela;

        var partialTable = new Tabela { Naglowkowe = 1, ZNaglowkiem = 1, Szerokosci = ["*", "*", "*"] };
        partialTable.Margines(0, 0, 0, 8);
        partialTable.Wiersze.Add(new[] { "Data zapłaty częściowej", "Kwota zapłaty częściowej", "Forma płatności" }
            .Select(h => (Wezel)F(Lamliwy(h, 20), "GrayBoldTitle")).ToArray());
        foreach (var item in partial)
            partialTable.Wiersze.Add(
            [
                F(item.V("DataZaplatyCzesciowej"), "Date"),
                F(item.V("KwotaZaplatyCzesciowej"), "Currency"),
                item.E("PlatnoscInna") != null
                    ? F(Lamliwy(item.V("OpisPlatnosci") ?? "", 20), "Default")
                    : F(item.V("FormaPlatnosci"), "FormOfPayment")
            ]);

        if (partial.Count > 0 && terms.Count > 0)
            result.Add(DwieKolumny(partialTable, termTable ?? (Wezel)S(), false).Margines(0, 4, 0, 0));
        else if (terms.Count > 0)
        {
            if (termTable != null) result.Add(DwieKolumny(termTable, S(), false));
        }
        else if (partial.Count > 0) result.Add(partialTable);

        if (p.E("LinkDoPlatnosci") != null)
        {
            var link = p.V("LinkDoPlatnosci") ?? "";
            result.Add(F("Link do płatności bezgotówkowej: ", "Label"));
            result.Add(new Tekst { Czesci = [F(link, "Link")], Wlasny = new Styl(Link: link) });
        }
        if (p.V("IPKSeF") is { } ip) result.Add(Et("Identyfikator płatności Krajowego Systemu e-Faktur: ", ip));

        var accounts = p.L("RachunekBankowy").Select(a => RachunekBankowy(a, "Numer rachunku bankowego"))
            .Concat(p.L("RachunekBankowyFaktora").Select(a => RachunekBankowy(a, "Numer rachunku bankowego faktora"))).ToList();
        for (int i = 0; i < accounts.Count; i += 2)
            result.Add(DwieKolumny(S(accounts[i]), S(i + 1 < accounts.Count ? accounts[i + 1] : [])));

        if (p.E("Skonto") is { } discount)
        {
            result.Add(Naglowek("Skonto", 0, 0));
            result.Add(Et("Warunki skonta: ", discount.V("WarunkiSkonta")));
            result.Add(Et("Wysokość skonta: ", discount.V("WysokoscSkonta")));
        }
        return S(result);
    }

    static Stos? Warunki(XElement? w)
    {
        if (w == null) return null;
        var result = new List<Wezel> { Naglowek("Warunki transakcji", 8, 4) };
        var left = S();
        var right = S();
        var contracts = TabelaDanych([new("DataUmowy", "Data umowy", "Date"), new("NrUmowy", "Numer umowy")],
            w.L("Umowy").Wiersze(), "*", 20).Tabela;
        if (contracts != null) left = S(Podnaglowek("Umowa"), contracts);
        var orders = TabelaDanych([new("DataZamowienia", "Data zamówienia", "Date"), new("NrZamowienia", "Numer zamówienia")],
            w.L("Zamowienia").Wiersze(), "*", 20).Tabela;
        if (orders != null) right = S(Podnaglowek("Zamówienie"), orders);
        if (contracts != null || orders != null) result.Add(DwieKolumny(left, right, false));

        if (w.V("WalutaUmowna") != null || w.V("KursUmowny") != null)
        {
            result.Add(Naglowek("Waluta umowna i kurs umowny", 8, 4));
            result.Add(Et("Waluta umowna: ", w.V("WalutaUmowna")));
            result.Add(Et("Kurs umowny: ", w.V("KursUmowny"), "Currency"));
        }
        var batches = TabelaDanych([new("", "Numer partii towaru")], w.L("NrPartiiTowaru").Wiersze(), "*").Tabela;
        if (batches != null)
        {
            batches.Margines(0, 4, 0, 4);
            result.Add(DwieKolumny(batches, T(""), false));
        }
        result.Add(Et("Warunki dostawy towarów: ", w.V("WarunkiDostawy"), "MarginTop4"));
        if (w.V("PodmiotPosredniczacy") == "1")
            result.Add(F("Dostawa dokonana przez podmiot, o którym mowa w art. 22 ust. 2d ustawy. Pole dotyczy sytuacji, w której podmiot uczestniczy w transakcji łańcuchowej innej niż procedura trójstronna uproszczona, o której mowa w art. 135 ust. 1 pkt 4 ustawy", ["Label", "MarginTop4"]));
        var transports = w.L("Transport");
        for (int i = 0; i < transports.Count; i++) result.Add(Transport(transports[i], i + 1));
        return Sekcja(result, true);
    }

    static Stos Transport(XElement t, int index)
    {
        var result = new List<Wezel> { Naglowek($"Transport {index}") };
        var kind = new List<Wezel>();
        if (t.V("RodzajTransportu") is { } type) kind.Add(Et("Rodzaj transportu: ", Mapa(type, Stale.Transport)));
        else if (t.V("TransportInny") == "1" && t.V("OpisInnegoTransportu") != null)
        {
            kind.Add(Et("Rodzaj transportu: ", "Transport inny"));
            kind.Add(Et("Opis innego rodzaju transportu: ", t.V("OpisInnegoTransportu")));
        }
        static string When(string? v) => Data(v, "dd.MM.yyyy HH:mm");
        var data = new List<Wezel> { Podnaglowek("Dane transportu", 0, 0), Et("Numer zlecenia transportu: ", t.V("NrZleceniaTransportu")) };
        if (t.V("OpisLadunku") is { } cargo) data.Add(Et("Opis ładunku: ", Mapa(cargo, Stale.Ladunek)));
        if (t.V("LadunekInny") == "1" && t.V("OpisInnegoLadunku") != null)
        {
            data.Add(Et("Opis ładunku: ", "Ładunek inny"));
            data.Add(Et("Opis innego ładunku: ", t.V("OpisInnegoLadunku")));
        }
        data.Add(Et("Jednostka opakowania: ", t.V("JednostkaOpakowania")));
        data.Add(Et("Data i godzina rozpoczęcia transportu: ", When(t.V("DataGodzRozpTransportu"))));
        data.Add(Et("Data i godzina zakończenia transportu: ", When(t.V("DataGodzZakTransportu"))));
        result.Add(DwieKolumny(S(kind), S(data)));

        if (t.E("Przewoznik") is { } carrier)
        {
            result.Add(Naglowek("Przewoźnik"));
            result.Add(DwieKolumny(S(Identyfikacja2(carrier.E("DaneIdentyfikacyjne"))),
                S(PodmiotAdres(carrier.E("AdresPrzewoznika"), "Adres przewoźnika", true, 0, 0))).Margines(0, 0, 0, 8));
        }

        static List<Wezel> Place(XElement a, Wezel title) =>
        [
            title, F(a.V("AdresL1"), "Default"), F(a.V("AdresL2"), "Default"), F(Kraj(a.V("KodKraju")), "Default"), Et("GLN: ", a.V("GLN"))
        ];
        var from = t.E("WysylkaZ") is { } z && z.E("AdresL1") != null ? Place(z, Podnaglowek("Adres miejsca wysyłki", 0, 0)) : [];
        var to = t.E("WysylkaDo") is { } d && d.E("AdresL1") != null
            ? Place(d, Podnaglowek("Adres miejsca docelowego, do którego został zlecony transport", 0, 0)) : [];
        var via = new List<Wezel>();
        var middle = t.L("WysylkaPrzez");
        for (int i = 0; i < middle.Count; i++)
        {
            if (i > 0) via.Add(T("\n"));
            via.AddRange(Place(middle[i], Podnaglowek("Adres pośredni wysyłki", 4, 0)));
        }
        if (from.Count > 0 || to.Count > 0 || middle.Count > 0)
        {
            result.Add(Naglowek("Wysyłka"));
            result.Add(DwieKolumny(S(from), S(to)));
            result.Add(DwieKolumny(S(via), S()));
        }
        return Sekcja(result, true);
    }
}
