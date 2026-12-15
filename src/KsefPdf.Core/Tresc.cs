using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace KsefPdf;

/// <summary>Kolumna tabeli danych: nazwa elementu XML ("" = tekst samego elementu), tytuł, format, szerokość.</summary>
internal sealed record Pole(string Nazwa, string Tytul, string Format = "Default", string? Szerokosc = null);

/// <summary>Odczyt XML jak w xml-js (bez przestrzeni nazw, tekst przycięty).</summary>
internal static class Xml
{
    public static XElement? E(this XElement? x, string name) => x?.Elements().FirstOrDefault(e => e.Name.LocalName == name);
    public static List<XElement> L(this XElement? x, string name) => x?.Elements().Where(e => e.Name.LocalName == name).ToList() ?? [];

    /// <summary>Własny tekst elementu; null, gdy brak elementu albo pusty.</summary>
    public static string? T(this XElement? x)
    {
        if (x == null) return null;
        var text = string.Concat(x.Nodes().OfType<XText>().Select(n => n.Value)).Trim();
        return text.Length == 0 ? null : text;
    }

    public static string? V(this XElement? x, string name) => x.E(name).T();

    public static Dictionary<string, string> Wiersz(this XElement x)
    {
        var row = new Dictionary<string, string>();
        foreach (var g in x.Elements().GroupBy(e => e.Name.LocalName))
            if (g.Count() == 1 && g.First().T() is { } value) row[g.Key] = value;
        if (x.T() is { } own) row[""] = own;
        return row;
    }

    public static List<Dictionary<string, string>> Wiersze(this IEnumerable<XElement> list) => list.Select(Wiersz).ToList();
}

/// <summary>Odpowiednik shared/PDF-functions.ts.</summary>
internal static partial class Tresc
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    static readonly TimeZoneInfo Warszawa = StrefaWarszawy();

    /// <summary>Windows zna strefę jako "Central European Standard Time", Linux jako "Europe/Warsaw".</summary>
    static TimeZoneInfo StrefaWarszawy()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw"); }
    }

    // ---------------- węzły ----------------

    public static Tekst T(string text) => new() { Napis = text };
    public static Tekst T(params Tekst[] parts) => new() { Czesci = parts.ToList() };
    public static Stos S(params Wezel[] items) => new() { Elementy = items.ToList() };
    public static Stos S(IEnumerable<Wezel> items) => new() { Elementy = items.ToList() };

    public static TW Margines<TW>(this TW w, double l, double g, double p, double d) where TW : Wezel
    {
        w.Wlasny = w.Wlasny with { MarginesL = l, MarginesG = g, MarginesP = p, MarginesD = d };
        return w;
    }

    public static TW MarginesGorny<TW>(this TW w, double g) where TW : Wezel
    {
        w.Wlasny = w.Wlasny with { MarginesG = g };
        return w;
    }

    public static TW Wyrownaj<TW>(this TW w, Wyrownanie a) where TW : Wezel
    {
        w.Wlasny = w.Wlasny with { Wyrownaj = a };
        return w;
    }

    public static Tekst F(string? value, string format = "", string currency = "") => F(value, [format], currency);

    /// <summary>formatText: pusta wartość daje pusty napis bez stylu (w pdfmake to nadal jeden pusty wiersz).</summary>
    public static Tekst F(string? value, string[] formats, string currency = "")
    {
        if (string.IsNullOrEmpty(value)) return T("");
        var result = new Tekst { Napis = value, Style = formats.ToList() };
        foreach (var format in formats)
            switch (format)
            {
                case "Currency":
                    result.Napis = IsNumber(value, out _) ? $"{Kwota(value)} {currency}" : value;
                    result.Wyrownaj(Wyrownanie.Prawo);
                    break;
                case "CurrencyAbs":
                    result.Napis = IsNumber(value, out var abs) ? $"{Math.Abs(abs).ToString("F2", Inv).Replace('.', ',')} {currency}" : value;
                    result.Wyrownaj(Wyrownanie.Prawo);
                    break;
                case "CurrencyGreaterWithSeparator":
                    result.Napis = IsNumber(value, out _) ? $"{Kwota(value)} {currency}" : value;
                    result.Wlasny = result.Wlasny with { Rozmiar = 10 };
                    break;
                case "Currency6":
                    result.Napis = IsNumber(value, out var six) ? $"{six.ToString("F6", Inv).Replace('.', ',')} {currency}" : value;
                    result.Wyrownaj(Wyrownanie.Prawo);
                    break;
                case "Number":
                    result.Napis = Przecinek(value);
                    result.Wyrownaj(Wyrownanie.Prawo);
                    break;
                case "Date": result.Napis = Data(value); break;
                case "DateTime": result.Napis = Data(value, "dd.MM.yyyy HH:mm:ss"); break;
                case "Time": result.Napis = Data(value, "HH:mm:ss"); break;
                case "FormOfPayment": result.Napis = Mapa(value, Stale.FormaPlatnosci); break;
                case "Boolean": result.Napis = value.Trim() == "1" ? "Tak" : "Nie"; break;
                case "Percentage": result.Napis = Przecinek(value) + "%"; break;
                case "AccountNumber": result.Napis = NrRachunku(value); break;
            }
        return result;
    }

    /// <summary>createLabelText: etykieta i wartość; bez wartości nic.</summary>
    public static Stos Et(string label, string? value, string format = "Value", Styl? style = null)
    {
        if (string.IsNullOrEmpty(value)) return S();
        var text = T(F(label, "Label"), F(value, format));
        if (style != null) text.Wlasny = style;
        return S(text);
    }

    /// <summary>createLabelTextArray: kilka fragmentów w jednym akapicie.</summary>
    public static Stos Fragmenty(params (string? Value, string Format, string Currency)[] parts) =>
        S(T(parts.Select(p => F(p.Value ?? "", p.Format, p.Currency)).ToArray()));

    public static Stos Naglowek(string text, double g = 8, double d = 8) => S(F(text, "HeaderContent")).Margines(0, g, 0, d);
    public static Stos Podnaglowek(string text, double g = 4, double d = 4) => S(F(text, "SubHeaderContent")).Margines(0, g, 0, d);

    public static Stos Sekcja(IReadOnlyCollection<Wezel> content, bool lineOnTop, double bottom = 8)
    {
        var result = S();
        if (content.Count > 0)
        {
            if (lineOnTop) result.Elementy.Add(S(Kreska()).Margines(0, 8, 0, 0));
            result.Elementy.Add(S(content));
        }
        return result.Margines(0, 0, 0, bottom);
    }

    public static Kolumny DwieKolumny(Wezel left, Wezel right, bool unbreakable = true) => new()
    {
        Lista = [new Kolumna { Tresc = S(left), Szerokosc = "50%" }, new Kolumna { Tresc = S(right), Szerokosc = "50%" }],
        Odstep = 20,
        Nierozdzielny = unbreakable
    };

    public static Kolumny Rowne(params IReadOnlyCollection<Wezel>[] contents)
    {
        var width = Math.Round(100.0 / contents.Length, MidpointRounding.AwayFromZero).ToString(Inv) + "%";
        return new Kolumny { Lista = contents.Select(c => new Kolumna { Tresc = S(c), Szerokosc = width }).ToList(), Odstep = 20 };
    }

    public static Tabela Kreska() => new()
    {
        Szerokosci = ["*"],
        Wiersze = [[new Tekst { Napis = " ", Wlasny = new Styl(Rozmiar: 1) }]],
        Uklad = new Uklad { Pozioma = i => i == 0 ? 1 : 0, Pionowa = 0, Gora = 0, Dol = 0, Kolor = "#C0BFC1" }
    };

    public static Tekst Odstep(double size) => new() { Napis = "\n", Wlasny = new Styl(Rozmiar: size) };

    /// <summary>getContentTable: tylko kolumny, które mają gdziekolwiek wartość.</summary>
    public static (Tabela? Tabela, List<string> Pola) TabelaDanych(IEnumerable<Pole> columns,
        IReadOnlyList<Dictionary<string, string>> rows, string defaultWidth, int wordBreak = 40)
    {
        var used = columns.Where(c => rows.Any(r => r.ContainsKey(c.Nazwa))).ToList();
        if (used.Count == 0) return (null, []);
        var table = new Tabela { Naglowkowe = 1, ZNaglowkiem = 1 };
        table.Margines(0, 0, 0, 8);
        table.Szerokosci = used.Select(c => c.Szerokosc ?? defaultWidth).ToList();
        table.Wiersze.Add(used.Select(c => (Wezel)F(c.Tytul, "GrayBoldTitle")).ToArray());
        foreach (var row in rows)
            table.Wiersze.Add(used.Select(c => (Wezel)F(Lamliwy(row.GetValueOrDefault(c.Nazwa, ""), wordBreak), c.Format)).ToArray());
        return (table, used.Select(c => c.Nazwa).ToList());
    }

    public static List<Wezel> JesliJest(Tabela? table) => table == null ? [] : [table];

    // ---------------- wartości ----------------

    public static string Lamliwy(string value, int every = 40) => Regex.Replace(value, $"(.{{{every}}})", "$1\u200B");

    public static bool IsNumber(string value, out double number) => double.TryParse(value.Trim(), NumberStyles.Float, Inv, out number);

    public static string Przecinek(string value)
    {
        int dot = value.IndexOf('.');
        return dot < 0 ? value : value[..dot] + "," + value[(dot + 1)..];
    }

    /// <summary>normalizeCurrencySeparator: przecinek, min. 2 miejsca, spacja nierozdzielająca co 3 cyfry.</summary>
    public static string Kwota(string value)
    {
        var text = Przecinek(value);
        if (text == "0") return text;
        if (!text.Contains(',')) text += ",00";
        var parts = text.Split(',');
        if (parts[1].Length <= 1) parts[1] += "0";
        return Regex.Replace(parts[0], @"\B(?=(\d{3})+(?!\d))", "\u00A0") + "," + parts[1];
    }

    public static string Data(string? value, string format = "dd.MM.yyyy")
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (!Regex.IsMatch(value, @"^\d{4}-\d\d-\d\d")) return value;
        if (Regex.IsMatch(value, @"(Z|[+-]\d\d:\d\d)$") && DateTimeOffset.TryParse(value, Inv, DateTimeStyles.None, out var offset))
            return TimeZoneInfo.ConvertTime(offset, Warszawa).ToString(format, Inv);
        return DateTime.TryParse(value, Inv, DateTimeStyles.None, out var date) ? date.ToString(format, Inv) : value;
    }

    public static string Mapa(string? code, IReadOnlyDictionary<string, string> map) =>
        code != null && map.TryGetValue(code.Trim(), out var name) ? name : "";

    public static string Kraj(string? code) => code == null ? "" : Stale.Kraje.GetValueOrDefault(code, code);

    static string NrRachunku(string number)
    {
        if (number.Length <= 12) return number;
        if (number.Trim().Any(char.IsWhiteSpace)) return number.Trim();
        static string Czworki(string s) => string.Join(" ", s.Chunk(4).Select(c => new string(c)));
        return Regex.IsMatch(number, @"^[a-z!-/:-@\[-`{-~]", RegexOptions.IgnoreCase)
            ? Czworki(number)
            : number[..2] + " " + Czworki(number[2..]);
    }

    /// <summary>toBigInt z oryginału: grosze, dalsze miejsca ucięte.</summary>
    public static decimal Grosze(string? value) =>
        value != null && decimal.TryParse(value.Replace(',', '.'), NumberStyles.Float, Inv, out var d) ? Math.Truncate(d * 100) / 100 : 0;

    public static string Dwa(decimal value) => value.ToString("0.00", Inv);
}
