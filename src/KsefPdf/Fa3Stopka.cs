using System.Xml.Linq;
using static KsefPdf.Tresc;

namespace KsefPdf;

/// <summary>WZ, rejestry, stopka, załączniki, kod QR (Stopka.ts, Zalaczniki.ts).</summary>
internal static partial class Fa3
{
    static readonly Pole[] PolaRejestru =
    [
        new("PelnaNazwa", "Pełna nazwa"), new("KRS", "KRS"), new("REGON", "REGON"), new("BDO", "BDO")
    ];

    static Stos Stopka(XElement invoice, string? nrKsef, string? link)
    {
        var footer = invoice.E("Stopka");
        var result = new List<Wezel> { Odstep(1) };

        var wz = TabelaDanych([new("", "Numer WZ")], invoice.E("Fa").L("WZ").Wiersze(), "*").Tabela;
        if (wz != null)
        {
            result.Add(Kreska());
            result.Add(DwieKolumny(S(Podnaglowek("Numery dokumentów magazynowych WZ", 8, 4), wz), S(), false));
        }

        var registers = TabelaDanych(PolaRejestru, footer.L("Rejestry").Wiersze(), "*", 30).Tabela;
        var information = TabelaDanych([new("StopkaFaktury", "Stopka faktury")], footer.L("Informacje").Wiersze(), "*").Tabela;
        if (registers != null || information != null) result.Add(Kreska());
        if (registers != null) { result.Add(Naglowek("Rejestry")); result.Add(registers); }
        if (information != null) { result.Add(Naglowek("Pozostałe informacje")); result.Add(information); }

        result.AddRange(Zalaczniki(invoice.E("Zalacznik")));

        var qr = S(KodQr(nrKsef, link));
        qr.Nierozdzielny = true;
        result.Add(qr);
        // pusty blok drugiego kodu (offline) też jest w oryginale nierozdzielny i zajmuje 8 pkt
        var offline = S(Sekcja([], true));
        offline.Nierozdzielny = true;
        result.Add(offline);

        var application = invoice.E("Naglowek").V("SystemInfo") ?? "Aplikacja Podatnika KSeF";
        result.Add(Sekcja([S(Et("Wytworzona w: ", $"{application} (wizualizacja: KsefPdf, układ wg ksef-pdf-generator (MIT))")).Margines(0, 8, 0, 0)], false, 0));
        return Sekcja(result, false, 0);
    }

    static Stos KodQr(string? nrKsef, string? link)
    {
        var result = new List<Wezel>();
        if (!string.IsNullOrEmpty(link))
        {
            result.Add(Naglowek("Sprawdź, czy Twoja faktura znajduje się w KSeF!"));
            var code = S(new Qr { Dane = link }, T(nrKsef ?? "").Wyrownaj(Wyrownanie.Srodek).Margines(0, 8, 0, 0))
                .Wyrownaj(Wyrownanie.Srodek);
            var url = new Tekst { Czesci = [F(link, "Link")], Wlasny = new Styl(Link: link) }.Margines(0, 5, 0, 0);
            var description = S(F("Nie możesz zeskanować kodu z obrazka? Kliknij w link weryfikacyjny i przejdź do weryfikacji faktury!", "Label"), url)
                .Margines(0, 2, 0, 0);
            result.Add(new Kolumny
            {
                Lista = [new Kolumna { Tresc = code, Szerokosc = "auto" }, new Kolumna { Tresc = description, Szerokosc = "330" }],
                Odstep = 20
            });
        }
        return Sekcja(result, true);
    }

    // ---------------- załączniki ----------------

    static List<Wezel> Zalaczniki(XElement? attachment)
    {
        var blocks = attachment.L("BlokDanych");
        if (blocks.Count == 0) return [];
        var result = new List<Wezel> { Naglowek("Załącznik do Faktury VAT") };

        for (int i = 0; i < blocks.Count; i++)
        {
            var block = blocks[i];
            var title = block.V("ZNaglowek");
            result.Add(Podnaglowek($"Szczegółowe dane załącznika ({i + 1})"));
            if (block.E("ZNaglowek") != null)
                result.Add(Et("Nagłówek bloku danych: ", title, "Value", new Styl(MarginesD: 8)));
            result.AddRange(KluczWartosc(block.L("MetaDane"), "ZKlucz", "ZWartosc"));
            var paragraphs = block.E("Tekst").L("Akapit");
            if (paragraphs.Count > 0)
            {
                result.Add(Et("Opis: ", " "));
                result.AddRange(paragraphs.Where(a => a.T() != null).Select(a => (Wezel)F(a.T(), "Value")));
            }
            var tables = block.L("Tabela");
            for (int j = 0; j < tables.Count; j++)
            {
                var table = tables[j];
                if (title != null) result.Add(Podnaglowek($"{title} {j + 1}"));
                var meta = table.L("TMetaDane");
                if (meta.Count > 0) result.Add(S(KluczWartosc(meta, "TKlucz", "TWartosc")).Margines(0, 8, 0, 0));
                if (table.E("Opis") != null) result.Add(Et("Opis: ", table.V("Opis")));
                var columns = table.E("TNaglowek").L("Kol");
                if (columns.Count > 0)
                {
                    result.Add(F("Tabela", ["GrayBoldTitle", "LabelSmallMargin"]));
                    result.Add(S(TabelaZalacznika(columns, table.L("Wiersz"))));
                }
                var total = table.E("Suma").L("SKom").Wiersze();
                var totalTable = TabelaDanych([new("", "Podsumowanie tabeli")], total, "*").Tabela;
                if (totalTable != null)
                {
                    totalTable.Margines(0, 8, 0, 0);
                    result.Add(S(totalTable));
                }
            }
        }
        result.AddRange(JesliJest(TabelaDanych(PolaRejestru, blocks.Wiersze(), "*").Tabela));
        return [Sekcja(result, false)];
    }

    static List<Wezel> KluczWartosc(List<XElement> data, string key, string value)
    {
        var rows = data.Wiersze();
        return JesliJest(TabelaDanych([new(key, "Klucz"), new(value, "Wartość")], rows, "*").Tabela);
    }

    /// <summary>Szerokie tabele dzielimy na 2 lub 3 części; pierwsza kolumna powtarza się w każdej.</summary>
    static List<List<T>> Czesci<T>(List<T> columns)
    {
        int n = columns.Count;
        if (n <= 7) return [columns];
        if (n <= 14)
        {
            int half = (n + 1) / 2;
            return [columns.Take(half).ToList(), columns.Skip(half).Prepend(columns[0]).ToList()];
        }
        var result = new List<List<T>>();
        for (int i = 0, start = 0; i < 3; i++)
        {
            int size = n / 3 + (i < n % 3 ? 1 : 0);
            var part = columns.Skip(start).Take(size).ToList();
            if (i > 0) part.Insert(0, columns[0]);
            result.Add(part);
            start += size;
        }
        return result;
    }

    static List<Wezel> TabelaZalacznika(List<XElement> columns, List<XElement> rows)
    {
        var parts = Czesci(columns);
        var values = rows.Select(r =>
        {
            var cells = r.L("WKom").Select(c => c.T() ?? "").ToList();
            while (cells.Count < columns.Count) cells.Add("");
            return Czesci(cells);
        }).ToList();

        var result = new List<Wezel>();
        for (int k = 0; k < parts.Count; k++)
        {
            var part = parts[k];
            var table = new Tabela { Naglowkowe = 1, Szerokosci = part.Select((_, i) => i == 0 ? "*" : "auto").ToList() };
            table.Margines(0, 8, 0, 0);
            table.Wiersze.Add(part.Select(c => (Wezel)F(Lamliwy(c.V("NKom") ?? ""), "GrayBoldTitle")).ToArray());
            foreach (var row in values)
            {
                if (row.Count <= k) continue;
                table.Wiersze.Add(part.Select((column, i) =>
                {
                    var format = column.Attribute("Typ")?.Value switch
                    {
                        "dec" or "int" => "Currency",
                        "time" => "Time",
                        _ => "Value"
                    };
                    return (Wezel)F(Lamliwy(i < row[k].Count ? row[k][i] : ""), format);
                }).ToArray());
            }
            result.Add(table);
        }
        return result;
    }
}
