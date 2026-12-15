using System.Xml.Linq;
using static KsefPdf.Tresc;

namespace KsefPdf;

/// <summary>Szczegóły, pozycje, rabat, zamówienie i podsumowanie stawek (Szczegoly/Wiersze/Rabat/Zamowienie/PodsumowanieStawek.ts).</summary>
internal static partial class Fa3
{
    static Stos Szczegoly(XElement? fa)
    {
        var rows = fa.L("FaWiersz").Wiersze();
        var orderRows = fa.E("Zamowienie").L("ZamowienieWiersz").Wiersze();
        var labelP6 = fa.V("RodzajFaktury") is "ZAL" or "KOR_ZAL"
            ? "Data otrzymania zapłaty: "
            : "Data dokonania lub zakończenia dostawy towarów lub wykonania usługi: ";

        var period = S();
        string? from = fa.E("OkresFa").V("P_6_Od"), to = fa.E("OkresFa").V("P_6_Do");
        const string rangeFrom = "Data dokonania lub zakończenia dostawy towarów lub wykonania usługi: od ";
        if (from != null && to != null)
            period = S(Fragmenty((rangeFrom, "Label", ""), (Data(from), "Value", ""), (" do ", "Label", ""), (Data(to), "Value", "")));
        else if (from != null) period = Et(rangeFrom, Data(from));
        else if (to != null) period = Et("Data dokonania lub zakończenia dostawy towarów lub wykonania usługi: do ", Data(to));

        var currency = fa.V("KodWaluty");
        var rateLabel = S();
        var rate = S();
        if (currency != null && currency != "PLN")
        {
            var common = fa.V("KursWalutyZ");
            if (common == null)
            {
                var rates = rows.Select(r => r.GetValueOrDefault("KursWaluty")).Where(v => v != null).Distinct().ToList();
                if (rates.Count == 1) common = rates[0];
            }
            if (common != null)
            {
                rateLabel = Et("Kurs waluty wspólny dla wszystkich wierszy faktury", " ");
                rate = Et("Kurs waluty: ", common, "Currency6");
            }
        }
        var oss = rows.Concat(orderRows).Any(r => r.ContainsKey("P_12_XII")) ? Et("Procedura One Stop Shop", " ") : S();

        Stos[] items =
        [
            Et("Data wystawienia, z zastrzeżeniem art. 106na ust. 1 ustawy: ", fa.V("P_1"), "Date"),
            Et("Miejsce wystawienia: ", fa.V("P_1M")),
            Et("Okres, którego dotyczy rabat: ", fa.V("OkresFaKorygowanej")),
            Et(labelP6, fa.V("P_6"), "Date"),
            period,
            currency != null ? Et("Kod waluty: ", currency) : S(),
            oss, rateLabel, rate
        ];
        var filled = items.Where(i => i.Elementy.Count > 0).Cast<Wezel>().ToList();

        var result = new List<Wezel>
        {
            Naglowek("Szczegóły"),
            DwieKolumny(S(filled.Where((_, i) => i % 2 == 0)), S(filled.Where((_, i) => i % 2 == 1)))
        };

        var partial = TabelaDanych(
        [
            new("P_6Z", "Data otrzymania płatności", "Date"),
            new("P_15Z", "Kwota płatności"),
            new("KursWalutyZW", "Kurs waluty", "Currency6")
        ], fa.L("ZaliczkaCzesciowa").Wiersze(), "auto");
        result.AddRange(JesliJest(partial.Tabela));

        var advances = fa.L("FakturaZaliczkowa").Select(x => new Dictionary<string, string>
        {
            ["NrFaZaliczkowej"] = (x.E("NrFaZaliczkowej") != null ? x.V("NrFaZaliczkowej") : x.V("NrKSeFFaZaliczkowej")) ?? ""
        }).ToList();
        foreach (var a in advances.Where(a => a["NrFaZaliczkowej"].Length == 0)) a.Clear();
        var advanceTable = TabelaDanych([new("NrFaZaliczkowej", "Numery wcześniejszych faktur zaliczkowych")], advances, "auto").Tabela;
        advanceTable?.Margines(0, 4, 0, 0);
        result.AddRange(JesliJest(advanceTable));

        return Sekcja(result, true);
    }

    // ---------------- pozycje ----------------

    static List<Wezel> KwotaPodsumowania(string label, string? value, string? currency, bool bold = true) =>
    [
        S(T(F(label, "LabelGreater"),
            F(value ?? "", bold ? ["CurrencyGreaterWithSeparator", "HeaderContent", "Value"] : ["CurrencyGreaterWithSeparator"], currency ?? "")))
    ];

    static Wezel DoZaplatyPozycji(string label, string? value, string? currency, bool bold = true) =>
        S(KwotaPodsumowania(label, value, currency, bold)).Wyrownaj(Wyrownanie.Prawo).Margines(0, 8, 0, 0);

    /// <summary>Do 8 kolumn jedna tabela; więcej: dane podstawowe i osobno klasyfikacje.</summary>
    static List<Wezel> TabelaPozycji(Pole lp, List<Pole> main, List<Pole> extra, List<Dictionary<string, string>> rows,
        string defaultWidth, bool separator)
    {
        var result = new List<Wezel>();
        var all = TabelaDanych(main.Prepend(lp).Concat(extra), rows, defaultWidth);
        if (all.Pola.Count <= 8 && all.Tabela != null)
        {
            result.Add(all.Tabela);
            return result;
        }
        result.AddRange(JesliJest(TabelaDanych(main.Prepend(lp), rows, "*").Tabela));
        var second = TabelaDanych(extra.Prepend(lp), rows, "*");
        if (second.Tabela != null && second.Pola.Count > 1)
        {
            if (separator) result.Add(T("\n"));
            result.Add(second.Tabela);
        }
        return result;
    }

    static List<Pole> Klasyfikacje(string suffix, string procedure) =>
    [
        new("GTIN" + suffix, "GTIN", "Default", "auto"),
        new("PKWiU" + suffix, "PKWiU", "Default", "auto"),
        new("CN" + suffix, "CN", "Default", "auto"),
        new("PKOB" + suffix, "PKOB", "Default", "auto"),
        new("KwotaAkcyzy" + suffix, "Kwota podatku akcyzowego", "Currency", "auto"),
        new("GTU" + suffix, "GTU", "Default", "auto"),
        new(procedure, "Procedura", "Default", "*")
    ];

    static Stos? Pozycje(XElement? fa)
    {
        var kind = fa.V("RodzajFaktury");
        bool margin = fa.E("Adnotacje").E("PMarzy").V("P_PMarzy") == "1";
        var rows = fa.L("FaWiersz").Wiersze();
        foreach (var row in rows)
        {
            if (margin && kind is "VAT" or "KOR" or "ROZ" or "KOR_ROZ" && !row.ContainsKey("P_12") && !row.ContainsKey("P_12_XII"))
                row["P_12"] = "marża";
            else if (row.TryGetValue("P_12", out var rate))
                row["P_12"] = Stale.Stawki.GetValueOrDefault(rate, rate);
        }

        var main = new List<Pole>
        {
            new("P_7", "Nazwa towaru lub usługi", "Default", "*"),
            new("P_9A", "Cena jedn. netto", "Currency", "auto"),
            new("P_9B", "Cena jedn. brutto", "Currency", "auto"),
            new("P_8B", "Ilość", "Number", "auto"),
            new("P_8A", "Miara", "Default", "auto"),
            new("P_10", "Rabat", "Currency", "auto"),
            new("P_12", "Stawka podatku", "Default", "auto"),
            new("P_12_XII", "Stawka podatku OSS", "Percentage", "auto"),
            new("P_12_Zal_15", "Znacznik dla towaru lub usługi z zał. nr 15 do ustawy", "Default", "auto"),
            new("P_11", "Wartość sprzedaży netto", "Currency", "auto"),
            new("P_11A", "Wartość sprzedaży brutto", "Currency", "auto"),
            new("P_11Vat", "Wartość sprzedaży vat", "Currency", "auto"),
            new("UU_ID", "UU_ID", "Default", "auto")
        };
        if (rows.Select(r => r.GetValueOrDefault("KursWaluty")).Where(v => v != null).Distinct().Count() != 1)
            main.Add(new("KursWaluty", "Kurs waluty", "Currency6", "auto"));
        main.Add(new("StanPrzed", "Stan przed", "Boolean", "auto"));
        var extra = Klasyfikacje("", "Procedura");
        extra.Add(new("P_6A", "Data dostawy / wykonania", "Date", "auto"));
        extra.Add(new("Indeks", "Indeks", "Default", "auto"));

        var table = TabelaPozycji(new("NrWierszaFa", "Lp.", "Default", "auto"), main, extra, rows, "auto", true);
        var currency = fa.V("KodWaluty");
        var total = fa.V("P_15");
        Wezel summary = kind switch
        {
            "ROZ" => DoZaplatyPozycji("Kwota pozostała do zapłaty: ", total, currency, false),
            "KOR" => DoZaplatyPozycji("Korekta kwoty należności ogółem: ", total, currency),
            "KOR_ROZ" => DoZaplatyPozycji("Korekta kwoty pozostałej do zapłaty: ", total, currency),
            "VAT" or "UPR" => DoZaplatyPozycji("Kwota należności ogółem: ", total, currency),
            _ => T("")
        };
        if (table.Count > 0)
        {
            var content = new List<Wezel> { Naglowek("Pozycje"), F("Faktura wystawiona w walucie " + currency, ["Label", "MarginBottom8"]) };
            content.AddRange(table);
            content.Add(summary);
            return Sekcja(content, true);
        }
        return total != null ? Sekcja([summary], true) : null;
    }

    static Stos Rabat(XElement? fa)
    {
        var rows = fa.L("FaWiersz").Wiersze();
        var lp = new Pole("NrWierszaFa", "Lp.", "Default", "auto");
        List<Pole> main =
        [
            new("P_7", "Nazwa towaru lub usługi", "Default", "*"),
            new("P_9A", "Cena jedn. netto", "Currency", "auto"),
            new("P_9B", "Cena jedn. brutto", "Currency", "auto"),
            new("P_8B", "Ilość", "Number", "auto"),
            new("P_8A", "Miara", "Default", "auto"),
            new("P_10", "Rabat", "Currency", "auto"),
            new("P_12", "Stawka podatku", "Default", "auto"),
            new("P_12_XII", "Stawka podatku OSS", "Percentage", "auto"),
            new("P_12_Zal_15", "Znacznik dla towaru lub usługi z zał. nr 15 do ustawy", "Default", "auto"),
            new("P_11", "Wartość sprzedaży netto", "Currency", "auto"),
            new("P_11A", "Wartość sprzedaży brutto", "Currency", "auto"),
            new("KursWaluty", "Kurs waluty", "Currency6", "auto")
        ];
        var extra = Klasyfikacje("", "Procedura");
        extra.Add(new("P_6A", "Data dostawy / wykonania", "Date", "auto"));
        extra.Add(new("Indeks", "Indeks", "Default", "auto"));
        extra.Add(new("UU_ID", "UU_ID", "Default", "auto"));

        var table = TabelaPozycji(lp, main, extra, rows, "auto", true);
        var scope = rows.Any(r => r.ContainsKey("NrWierszaFa"))
            ? "Rabat nie dotyczy wszystkich dostaw towarów i wykonanych usług na rzecz tego nabywcy w danym okresie."
            : "Rabat dotyczy wszystkich dostaw towarów i wykonanych usług na rzecz tego nabywcy w danym okresie.";
        var total = Et("Wartość rabatu ogółem: ", fa.V("P_15"), "Currency", new Styl(Wyrownaj: Wyrownanie.Prawo));
        var result = new List<Wezel> { Naglowek("Rabat"), total, DwieKolumny(F(scope, "Default"), T("")) };
        result.AddRange(table);
        return Sekcja(result, true);
    }

    static Stos? Zamowienie(XElement? fa)
    {
        var order = fa.E("Zamowienie");
        if (order == null) return null;
        var kind = fa.V("RodzajFaktury");
        var currency = fa.V("KodWaluty") ?? "";
        bool margin = fa.E("Adnotacje").E("PMarzy").V("P_PMarzy") == "1";
        var rows = order.L("ZamowienieWiersz").Wiersze();
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (!row.ContainsKey("NrWierszaZam")) row["NrWierszaZam"] = (i + 1).ToString();
            if (row.TryGetValue("P_12Z", out var rate)) row["P_12Z"] = Stale.Stawki.GetValueOrDefault(rate, rate);
            else if (margin) row["P_12Z"] = "marża";
        }
        List<Pole> main =
        [
            new("P_7Z", "Nazwa towaru lub usługi", "Default", "*"),
            new("P_9AZ", "Cena jedn. netto", "Currency", "auto"),
            new("P_8BZ", "Ilość", "Number", "auto"),
            new("P_8AZ", "Miara", "Default", "auto"),
            new("P_12Z", "Stawka podatku", "Default", "auto"),
            new("P_12Z_XII", "Stawka podatku OSS", "Percentage", "auto"),
            new("P_12Z_Zal_15", "Znacznik dla towaru lub usługi z zał. nr 15 do ustawy", "Default", "auto"),
            new("P_11NettoZ", "Wartość sprzedaży netto", "Currency", "auto"),
            new("P_11VatZ", "Kwota podatku", "Currency", "auto"),
            new("UU_ID", "UU_ID", "Default", "auto")
        ];
        var extra = Klasyfikacje("Z", "ProceduraZ");
        extra.Add(new("IndeksZ", "Indeks", "Default", "auto"));
        extra.Add(new("StanPrzedZ", "Stan przed", "Boolean", "auto"));
        extra.Add(new("UU_IDZ", "UU_IDZ", "Default", "auto"));

        var value = T(T("Wartość zamówienia lub umowy z uwzględnieniem kwoty podatku: "), F(order.V("WartoscZamowienia"), "Currency"))
            .Margines(0, 0, 0, 4);
        var result = new List<Wezel> { Naglowek("Zamówienie"), T("Faktura wystawiona w walucie " + currency), value };
        result.AddRange(TabelaPozycji(new("NrWierszaZam", "Lp.", "Default", "auto"), main, extra, rows, "*", false));
        result.Add(kind switch
        {
            "ZAL" => DoZaplatyPozycji("Kwota zapłaty (zaliczki) dokumentowana fakturą: ", fa.V("P_15"), currency),
            "KOR_ZAL" => DoZaplatyPozycji("Korekta kwoty zapłaty (zaliczki) dokumentowana fakturą: ", fa.V("P_15"), currency),
            _ => T("")
        });
        return S(result);
    }

    // ---------------- podsumowanie stawek ----------------

    static Stos? PodsumowanieStawek(XElement? fa)
    {
        bool Any(string name) => fa.V(name) != null;
        bool anyP13Rates = new[] { "P_13_1", "P_13_2", "P_13_3", "P_13_4", "P_13_6_1", "P_13_6_2", "P_13_6_3", "P_13_7", "P_13_8", "P_13_9", "P_13_10", "P_13_11" }.Any(Any);
        bool anyP13P14 = anyP13Rates || Any("P_13_5") && !Any("P_14_5");
        bool anyP13 = anyP13Rates || Any("P_13_5");
        bool anyPln = Any("P_14_1W") || Any("P_14_2W") || Any("P_14_3W") || Any("P_14_4W");
        bool tax = anyP13P14 || Any("P_14_5");

        var rows = new List<(string Net, string Gross, string Tax, string Pln, string Rate)>();
        void Vat(int i, string name)
        {
            if (!Any($"P_13_{i}") && !Any($"P_14_{i}") && !Any($"P_14_{i}W")) return;
            decimal net = Grosze(fa.V($"P_13_{i}")), vat = Grosze(fa.V($"P_14_{i}"));
            rows.Add((Dwa(net), Dwa(net + vat), Dwa(vat), Dwa(Grosze(fa.V($"P_14_{i}W"))), name));
        }
        void Zero(string field, string name)
        {
            if (!Any(field)) return;
            var net = Dwa(Grosze(fa.V(field)));
            rows.Add((net, net, "0.00", "", name));
        }
        Vat(1, "23% lub 22%");
        Vat(2, "8% lub 7%");
        Vat(3, "5%");
        Vat(4, "4% lub 3%");
        if (Any("P_13_5") || Any("P_14_5"))
        {
            decimal net = Grosze(fa.V("P_13_5")), vat = Grosze(fa.V("P_14_5"));
            rows.Add((Dwa(net), Dwa(net + vat), Dwa(vat), "", fa.V("P_14_5") is { } v && Grosze(v) == 0 ? "" : "OSS"));
        }
        Zero("P_13_6_1", "0% w przypadku sprzedaży towarów i świadczenia usług na terytorium kraju (z wyłączeniem WDT i eksportu)");
        Zero("P_13_6_2", "0% w przypadku wewnątrzwspólnotowej dostawy towarów (WDT)");
        Zero("P_13_6_3", "0% w przypadku eksportu towarów");
        Zero("P_13_7", "zwolnione od podatku");
        Zero("P_13_8", "np z wyłączeniem art. 100 ust 1 pkt 4 ustawy");
        Zero("P_13_9", "np na podstawie art. 100 ust. 1 pkt 4 ustawy");
        Zero("P_13_10", "odwrotne obciążenie");
        Zero("P_13_11", "marża");
        if (rows.Count == 0) return null;

        var table = new Tabela { Naglowkowe = 1 };
        Wezel H(string title) => F(title, "GrayBoldTitle");
        var header = new List<Wezel> { H("Lp.") };
        table.Szerokosci.Add("auto");
        void Column(bool show, string title)
        {
            if (!show) return;
            header.Add(H(title));
            table.Szerokosci.Add("*");
        }
        Column(tax, "Stawka podatku");
        Column(anyP13, "Kwota netto");
        Column(tax, "Kwota podatku");
        Column(anyP13, "Kwota brutto");
        Column(anyPln, "Kwota podatku PLN");
        table.Wiersze.Add(header.ToArray());

        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            var cells = new List<Wezel> { T((i + 1).ToString()) };
            if (anyP13P14) cells.Add(T(r.Rate.Length > 0 ? r.Rate : Any("P_13_5") ? "OSS" : ""));
            else if (Any("P_14_5")) cells.Add(T("OSS"));
            if (anyP13) cells.Add(F(r.Net, "Currency"));
            if (anyP13P14) cells.Add(F(r.Tax, "Currency"));
            else if (Any("P_14_5")) cells.Add(F(fa.V("P_14_5"), "Currency"));
            if (anyP13) cells.Add(F(r.Gross, "Currency"));
            if (anyPln) cells.Add(F(r.Pln, "Currency"));
            table.Wiersze.Add(cells.ToArray());
        }
        return Sekcja([Naglowek("Podsumowanie stawek podatku", 0, 8), table], false);
    }
}
