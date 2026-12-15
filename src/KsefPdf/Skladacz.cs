using System.Globalization;
using QRCoder;

namespace KsefPdf;

internal abstract record Rysunek(int Warstwa)
{
    public abstract Rysunek Przesun(double dy);
}
internal sealed record Napis(string Tekst, double X, double Y, Slowo Styl, double Szerokosc) : Rysunek(1)
{
    public override Rysunek Przesun(double dy) => this with { Y = Y + dy };
}
internal sealed record Linia(double X1, double Y1, double X2, double Y2, double Grubosc, string Kolor) : Rysunek(1)
{
    public override Rysunek Przesun(double dy) => this with { Y1 = Y1 + dy, Y2 = Y2 + dy };
}
internal sealed record Prostokat(double X, double Y, double W, double H, string Kolor, int Poziom) : Rysunek(Poziom)
{
    public override Rysunek Przesun(double dy) => this with { Y = Y + dy };
}

internal record struct Punkt(int Strona, double Y)
{
    public static Punkt Dalszy(Punkt a, Punkt b) => a.Strona > b.Strona || a.Strona == b.Strona && a.Y > b.Y ? a : b;
}

/// <summary>Układ strony według reguł pdfmake 0.3 (tylko to, czego używa generator FA(3)). Jednostki: punkty.</summary>
internal sealed class Skladacz
{
    public const double Szer = 595.28, Wys = 841.89, Brzeg = 40;

    public readonly List<List<Rysunek>> Strony = new();
    readonly List<double> poczatki = new();
    readonly List<(List<Rysunek> Rysunki, double Wysokosc, double Odstep)> powtarzane = new();
    readonly Dictionary<int, double> maxY = new();
    readonly double gora;
    double dol;

    // Dziwactwo pdfmake (TableProcessor.endRow): po wierszu rozciętym między strony każda dorysowana linia
    // pozioma zabiera miejsce na nowej stronie i go nie oddaje. Bez tego łamanie stron różni się o wiersz.
    readonly Dictionary<int, double> ubytek = new();
    double Dol(int strona) => dol - ubytek.GetValueOrDefault(strona);

    public Skladacz(double gora = Brzeg, double dol = Wys - Brzeg)
    {
        this.gora = gora;
        this.dol = dol;
        Strona(0);
    }

    static readonly Dictionary<string, Styl> Style = new()
    {
        ["GrayBoldTitle"] = new(Tlo: "#F6F7FA", Gruby: true),
        ["Label"] = new(Kolor: "#343A40", Gruby: true),
        ["LabelMargin"] = new(MarginesL: 0, MarginesG: 12, MarginesP: 0, MarginesD: 1.3),
        ["LabelSmallMargin"] = new(MarginesL: 0, MarginesG: 6, MarginesP: 0, MarginesD: 1.3),
        ["LabelMedium"] = new(Kolor: "#343A40", Gruby: true, Rozmiar: 9),
        ["LabelGreater"] = new(Kolor: "#343A40", Gruby: true, Rozmiar: 10),
        ["Value"] = new(Kolor: "#343A40"),
        ["ValueMedium"] = new(Kolor: "#343A40", Rozmiar: 9),
        ["Bold"] = new(Rozmiar: 9, Gruby: true),
        ["Description"] = new(Kolor: "blue", Gruby: false),
        ["HeaderPosition"] = new(Rozmiar: 16, Gruby: true),
        ["HeaderContent"] = new(Rozmiar: 10, Gruby: true, Kolor: "#343A40"),
        ["SubHeaderContent"] = new(Rozmiar: 7, Gruby: true, Kolor: "#343A40"),
        ["Link"] = new(Kolor: "blue"),
        ["MarginBottom4"] = new(MarginesD: 4),
        ["MarginBottom8"] = new(MarginesD: 8),
        ["MarginTop4"] = new(MarginesG: 4),
    };

    static Styl Efektywny(Wezel w, Styl rodzic)
    {
        var s = rodzic with { MarginesL = null, MarginesG = null, MarginesP = null, MarginesD = null };
        foreach (var name in w.Style)
            if (Style.TryGetValue(name, out var named)) s = s.Na(named);
        return s.Na(w.Wlasny);
    }

    // ---------------- pomiar ----------------

    public static void Zmierz(Wezel w, Styl rodzic)
    {
        var s = Efektywny(w, rodzic);
        switch (w)
        {
            case Tekst t:
                t.Slowa = Zbierz(t, rodzic);
                double min = 0, max = 0, line = 0, lead = 0;
                bool open = false;
                foreach (var x in t.Slowa)
                {
                    min = Math.Max(min, Math.Max(0, x.Szerokosc - x.ObcieteZPrzodu - x.ObcieteZTylu));
                    if (!open) { line = 0; lead = x.ObcieteZPrzodu; open = true; }
                    line += x.Szerokosc;
                    max = Math.Max(max, Math.Max(0, line - lead - x.ObcieteZTylu));
                    if (x.KoniecWiersza) open = false;
                }
                t.Min = min; t.Max = max;
                break;
            case Stos st:
                st.Min = st.Max = 0;
                foreach (var e in st.Elementy)
                {
                    Zmierz(e, s);
                    st.Min = Math.Max(st.Min, e.Min);
                    st.Max = Math.Max(st.Max, e.Max);
                }
                break;
            case Kolumny k:
                foreach (var c in k.Lista) Zmierz(c.Tresc, s);
                double rmin = 0, rmax = 0, smin = 0, smax = 0;
                int stars = 0;
                foreach (var c in k.Lista)
                {
                    if (c.Szerokosc == "*") { smin = Math.Max(smin, c.Tresc.Min); smax = Math.Max(smax, c.Tresc.Max); stars++; }
                    else if (Liczba(c.Szerokosc) is { } fixedWidth) { rmin += fixedWidth; rmax += fixedWidth; }
                    else { rmin += c.Tresc.Min; rmax += c.Tresc.Max; }
                }
                double gaps = k.Odstep * Math.Max(0, k.Lista.Count - 1);
                k.Min = rmin + stars * smin + gaps;
                k.Max = rmax + stars * smax + gaps;
                break;
            case Tabela tab:
                int n = tab.Szerokosci.Count;
                var mins = new double[n];
                var maxs = new double[n];
                foreach (var row in tab.Wiersze)
                    for (int i = 0; i < n; i++)
                    {
                        Zmierz(row[i], s);
                        mins[i] = Math.Max(mins[i], row[i].Min);
                        maxs[i] = Math.Max(maxs[i], row[i].Max);
                    }
                double tmin = 0, tmax = 0, sm = 0, sx = 0;
                int sc = 0;
                for (int i = 0; i < n; i++)
                {
                    if (tab.Szerokosci[i] == "*") { sm = Math.Max(sm, mins[i]); sx = Math.Max(sx, maxs[i]); sc++; }
                    else if (Liczba(tab.Szerokosci[i]) is { } fw) { tmin += fw; tmax += fw; }
                    else { tmin += mins[i]; tmax += maxs[i]; }
                }
                tab.Min = tmin + sc * sm + Obramowanie(tab);
                tab.Max = tmax + sc * sx + Obramowanie(tab);
                break;
            case Qr q:
                using (var gen = new QRCodeGenerator())
                using (var data = gen.CreateQrCode(q.Dane, QRCodeGenerator.ECCLevel.M))
                {
                    int size = data.ModuleMatrix.Count - 8; // bez marginesu 4 modułów
                    q.Matryca = new bool[size, size];
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++) q.Matryca[y, x] = data.ModuleMatrix[y + 4][x + 4];
                    q.Modul = Math.Floor(q.Dopasuj / size);
                    q.Min = q.Max = q.Modul * size;
                }
                break;
        }
        var margins = (s.MarginesL ?? 0) + (s.MarginesP ?? 0);
        w.Min += margins;
        w.Max += margins;
    }

    static double? Liczba(string width) => double.TryParse(width, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;

    static double Obramowanie(Tabela t) => t.Szerokosci.Count * (t.Uklad.Lewo + t.Uklad.Prawo + t.Uklad.Pionowa) + t.Uklad.Pionowa;

    static List<Slowo> Zbierz(Tekst t, Styl rodzic)
    {
        var runs = new List<(string Text, Styl Styl)>();
        void Walk(Tekst x, Styl parent)
        {
            var s = Efektywny(x, parent);
            if (x.Czesci == null) runs.Add((x.Napis.Replace("\t", "    "), s)); // jak pdfmake
            else foreach (var c in x.Czesci) Walk(c, s);
        }
        Walk(t, rodzic);

        var result = new List<Slowo>();
        string? last = null;
        foreach (var (text, s) in runs)
        {
            var words = Lamanie.Slowa(text);
            if (last != null && words.Count > 0 && Lamanie.Slowa(last + words[0].Tekst).Count == 1) result[^1].BezNowegoWiersza = true;
            foreach (var (word, end) in words)
            {
                var slowo = new Slowo
                {
                    Tekst = word, KoniecWiersza = end,
                    Font = s.Gruby == true ? Font.Gruby : Font.Zwykly,
                    Rozmiar = s.Rozmiar ?? 7, Kolor = s.Kolor ?? "black", Link = s.Link,
                    Wyrownaj = s.Wyrownaj ?? Wyrownanie.Lewo
                };
                slowo.Zmierz();
                result.Add(slowo);
            }
            last = words.Count == 0 || words[^1].Koniec ? null : words[^1].Tekst;
        }
        return result;
    }

    // ---------------- układ ----------------

    void Strona(int p)
    {
        while (Strony.Count <= p)
        {
            var page = new List<Rysunek>();
            Strony.Add(page);
            double y = gora;
            foreach (var (drawings, height, _) in powtarzane)
            {
                double offset = y;
                page.AddRange(drawings.Select(r => r.Przesun(offset)));
                y += height;
            }
            poczatki.Add(y);
        }
    }

    Punkt Nastepna(Punkt p)
    {
        Strona(p.Strona + 1);
        // po powtórzonym nagłówku tabeli pdfmake zachowuje górny margines komórki
        return new Punkt(p.Strona + 1, poczatki[p.Strona + 1] + powtarzane.Sum(x => x.Odstep));
    }

    void Slad(Punkt p)
    {
        if (!maxY.TryGetValue(p.Strona, out var y) || p.Y > y) maxY[p.Strona] = p.Y;
    }

    public Punkt Uloz(Wezel w, Styl rodzic, double x, double width, Punkt p)
    {
        var s = Efektywny(w, rodzic);
        double top = s.MarginesG ?? 0, bottom = s.MarginesD ?? 0, left = s.MarginesL ?? 0, right = s.MarginesP ?? 0;
        if (Dol(p.Strona) - p.Y - top < 0) p = Nastepna(p);
        else p.Y += top;
        x += left;
        width -= left + right;

        p = w.Nierozdzielny ? WCalosci((sk, start) => sk.Tresc(w, s, x, width, start), p) : Tresc(w, s, x, width, p);

        if (Dol(p.Strona) - p.Y - bottom < 0) p = Nastepna(p);
        else p.Y += bottom;
        Slad(p);
        return p;
    }

    /// <summary>Blok nierozdzielny: najpierw na brudno, potem w całości tam, gdzie się mieści.</summary>
    Punkt WCalosci(Func<Skladacz, Punkt, Punkt> layout, Punkt p)
    {
        var trial = new Skladacz(0, double.MaxValue);
        var end = layout(trial, new Punkt(0, 0));
        if (end.Y > Wys - 2 * Brzeg) return layout(this, p); // wyższy niż strona: łamiemy normalnie
        if (end.Y > Dol(p.Strona) - p.Y && p.Y > poczatki[p.Strona]) p = Nastepna(p);
        Strony[p.Strona].AddRange(trial.Strony[0].Select(r => r.Przesun(p.Y)));
        p.Y += end.Y;
        Slad(p);
        return p;
    }

    Punkt Tresc(Wezel w, Styl s, double x, double width, Punkt p)
    {
        switch (w)
        {
            case Tekst t: return Akapit(t, x, width, p);
            case Stos st:
                foreach (var e in st.Elementy) p = Uloz(e, s, x, width, p);
                return p;
            case Kolumny k:
                {
                    var widths = Szerokosci(k.Lista.Select(c => c.Szerokosc).ToList(), k.Lista.Select(c => c.Tresc.Min).ToList(),
                        k.Lista.Select(c => c.Tresc.Max).ToList(), width - k.Odstep * (k.Lista.Count - 1), 0);
                    var end = p;
                    double cx = x;
                    for (int i = 0; i < k.Lista.Count; i++)
                    {
                        end = Punkt.Dalszy(end, Uloz(k.Lista[i].Tresc, s, cx, widths[i], p));
                        cx += widths[i] + k.Odstep;
                    }
                    return end;
                }
            case Tabela t: return UlozTabele(t, s, x, width, p);
            case Qr q:
                {
                    double size = q.Min;
                    if (size > Dol(p.Strona) - p.Y && p.Y > poczatki[p.Strona]) p = Nastepna(p);
                    double qx = x + (s.Wyrownaj == Wyrownanie.Srodek ? (width - size) / 2 : s.Wyrownaj == Wyrownanie.Prawo ? width - size : 0);
                    var page = Strony[p.Strona];
                    page.Add(new Prostokat(qx, p.Y, size, size, "white", 1));
                    for (int row = 0; row < q.Matryca!.GetLength(0); row++)
                        for (int col = 0; col < q.Matryca.GetLength(1); col++)
                            if (q.Matryca[row, col]) page.Add(new Prostokat(qx + col * q.Modul, p.Y + row * q.Modul, q.Modul, q.Modul, "black", 1));
                    p.Y += size;
                    Slad(p);
                    return p;
                }
            default: throw new InvalidOperationException(w.GetType().Name);
        }
    }

    Punkt Akapit(Tekst t, double x, double width, Punkt p)
    {
        var queue = new LinkedList<Slowo>(t.Slowa!);
        while (queue.Count > 0)
        {
            var line = new List<Slowo>();
            double sum = 0, lead = 0, trail = 0;
            bool forced = false, continuation = false;
            while (queue.First != null)
            {
                var next = queue.First.Value;
                if (!continuation && line.Count > 0)
                {
                    if (forced) break;
                    double w = next.Szerokosc, tc = next.ObcieteZTylu;
                    if (next.BezNowegoWiersza)
                        for (var node = queue.First.Next; node != null; node = node.Next)
                        {
                            w += node.Value.Szerokosc;
                            tc += node.Value.ObcieteZTylu;
                            if (!node.Value.BezNowegoWiersza) break;
                        }
                    if (sum + w - lead - tc > width) break;
                }
                queue.RemoveFirst();
                continuation = false;
                double available = width - (line.Count == 0 ? 0 : sum - lead - trail);
                if (next.Tekst.Length > 1 && next.Szerokosc > available)
                {
                    // za długie słowo łamiemy po znakach
                    int lo = 1, hi = next.Tekst.Length, fit = 1;
                    while (lo <= hi)
                    {
                        int mid = (lo + hi) / 2;
                        if (next.Font.Width(next.Tekst[..mid], next.Rozmiar) <= available) { fit = mid; lo = mid + 1; }
                        else hi = mid - 1;
                    }
                    if (fit < next.Tekst.Length)
                    {
                        var rest = next.Kopia();
                        rest.Tekst = next.Tekst[fit..];
                        var head = next.Kopia();
                        head.Tekst = next.Tekst[..fit];
                        head.KoniecWiersza = false;
                        rest.Zmierz();
                        head.Zmierz();
                        queue.AddFirst(rest);
                        next = head;
                    }
                }
                else next = next.Kopia();
                if (line.Count == 0) lead = next.ObcieteZPrzodu;
                trail = next.ObcieteZTylu;
                next.X = sum - lead;
                sum += next.Szerokosc;
                line.Add(next);
                if (next.KoniecWiersza) forced = true;
                if (next.BezNowegoWiersza) continuation = true;
            }

            double height = line.Max(l => l.Wysokosc), ascender = line.Max(l => l.Wznios);
            if (height > Dol(p.Strona) - p.Y && p.Y > gora) p = Nastepna(p);
            double lineWidth = sum - lead - trail;
            double offset = line[0].Wyrownaj switch { Wyrownanie.Prawo => width - lineWidth, Wyrownanie.Srodek => (width - lineWidth) / 2, _ => 0 };

            // sąsiednie słowa o tym samym wyglądzie rysujemy jednym napisem
            for (int i = 0; i < line.Count;)
            {
                var first = line[i];
                var text = first.Tekst;
                double w = first.Szerokosc;
                int j = i + 1;
                while (j < line.Count && line[j].Font == first.Font && line[j].Rozmiar == first.Rozmiar && line[j].Kolor == first.Kolor && line[j].Link == first.Link)
                {
                    text += line[j].Tekst;
                    w += line[j].Szerokosc;
                    j++;
                }
                var visible = text.TrimStart(Lamanie.Spacje);
                double skipped = visible.Length == text.Length ? 0 : first.Font.Width(text[..^visible.Length], first.Rozmiar);
                visible = visible.TrimEnd(Lamanie.Spacje).Replace("​", "");
                if (visible.Length > 0)
                    Strony[p.Strona].Add(new Napis(visible, x + offset + first.X + skipped, p.Y + ascender - first.Wznios, first, w - skipped));
                i = j;
            }
            p.Y += height;
            Slad(p);
        }
        return p;
    }

    /// <summary>Szerokości kolumn: stałe i procentowe, potem "auto", reszta dla "*".</summary>
    static double[] Szerokosci(IReadOnlyList<string> widths, IReadOnlyList<double> mins, IReadOnlyList<double> maxs, double available, double offsets)
    {
        int n = widths.Count;
        var result = new double[n];
        double autoMin = 0, autoMax = 0, starMin = 0, starMax = 0, total = available + offsets;
        int stars = 0;
        for (int i = 0; i < n; i++)
        {
            if (widths[i] == "auto") { autoMin += mins[i]; autoMax += maxs[i]; }
            else if (widths[i] == "*") { stars++; starMin = Math.Max(starMin, mins[i]); starMax = Math.Max(starMax, maxs[i]); }
        }
        for (int i = 0; i < n; i++)
        {
            if (widths[i] is "auto" or "*") continue;
            result[i] = widths[i].EndsWith('%')
                ? double.Parse(widths[i][..^1], CultureInfo.InvariantCulture) * total / 100
                : Liczba(widths[i])!.Value;
            available -= result[i];
        }
        double minW = autoMin + starMin * stars, maxW = autoMax + starMax * stars;
        if (minW >= available)
        {
            for (int i = 0; i < n; i++)
                if (widths[i] == "auto") result[i] = mins[i];
                else if (widths[i] == "*") result[i] = starMin;
            return result;
        }
        if (maxW < available)
        {
            for (int i = 0; i < n; i++)
                if (widths[i] == "auto") { result[i] = maxs[i]; available -= result[i]; }
        }
        else
        {
            double free = available - minW, range = maxW - minW;
            for (int i = 0; i < n; i++)
                if (widths[i] == "auto") { result[i] = mins[i] + (maxs[i] - mins[i]) * free / range; available -= result[i]; }
        }
        for (int i = 0; i < n; i++)
            if (widths[i] == "*") result[i] = available / stars;
        return result;
    }

    Punkt UlozTabele(Tabela t, Styl s, double x, double width, Punkt p)
    {
        int n = t.Szerokosci.Count;
        var mins = new double[n];
        var maxs = new double[n];
        foreach (var row in t.Wiersze)
            for (int i = 0; i < n; i++)
            {
                mins[i] = Math.Max(mins[i], row[i].Min);
                maxs[i] = Math.Max(maxs[i], row[i].Max);
            }
        double offsets = Obramowanie(t);
        t.Obliczone = Szerokosci(t.Szerokosci, mins, maxs, width - offsets, offsets);

        int rows = t.Wiersze.Count;
        int keep = t.Naglowkowe > 0 ? Math.Min(rows, t.Naglowkowe + t.ZNaglowkiem) : 0;
        if (keep == 0) return WierszeTabeli(t, s, x, p, 0, rows);

        p = WCalosci((sk, start) => sk.WierszeTabeli(t, s, x, start, 0, keep), p);
        if (keep >= rows) return p;
        var header = new Skladacz(0, double.MaxValue);
        var headerEnd = header.WierszeTabeli(t, s, x, new Punkt(0, 0), 0, t.Naglowkowe);
        powtarzane.Add((header.Strony[0].ToList(), headerEnd.Y, t.Uklad.Gora));
        p = WierszeTabeli(t, s, x, p, keep, rows);
        powtarzane.RemoveAt(powtarzane.Count - 1);
        return p;
    }

    Punkt WierszeTabeli(Tabela t, Styl s, double x, Punkt p, int from, int to)
    {
        var u = t.Uklad;
        int n = t.Szerokosci.Count;
        var left = new double[n + 1];
        left[0] = x;
        for (int i = 0; i < n; i++) left[i + 1] = left[i] + u.Pionowa + u.Lewo + t.Obliczone[i] + u.Prawo;
        double total = left[n] + u.Pionowa - x;

        void Pozioma(int page, int line, double y)
        {
            double lw = u.Pozioma(line);
            if (lw > 0) Strony[page].Add(new Linia(x, y + lw / 2, x + total, y + lw / 2, lw, u.Kolor));
        }

        if (from == 0 && to > 0)
        {
            Pozioma(p.Strona, 0, p.Y);
            p.Y += u.Pozioma(0);
        }

        for (int r = from; r < to; r++)
        {
            double top = u.Pozioma(r), bottom = u.Pozioma(r + 1);
            var rowTop = p;
            var outer = new Dictionary<int, double>(maxY);
            maxY.Clear();
            double reserved = bottom + u.Dol;
            dol -= reserved;
            var start = new Punkt(p.Strona, p.Y + u.Gora);
            var end = start;
            var row = t.Wiersze[r];
            for (int i = 0; i < n; i++)
                end = Punkt.Dalszy(end, Uloz(row[i], s, left[i] + u.Pionowa + u.Lewo, t.Obliczone[i], start));
            dol += reserved;
            end.Y += u.Dol;
            var rowMax = new Dictionary<int, double>(maxY);
            maxY.Clear();
            foreach (var kv in outer) maxY[kv.Key] = kv.Value;

            for (int page = rowTop.Strona; page <= end.Strona; page++)
            {
                bool first = page == rowTop.Strona, last = page == end.Strona;
                double y0 = first ? rowTop.Y : poczatki[page];
                double y1 = last ? end.Y : rowMax.GetValueOrDefault(page, y0);
                if (first && !last && y1 - y0 <= u.Gora + 0.01) continue;
                if (!last) y1 += u.Dol;
                bool continued = !first && t.Naglowkowe == 0;
                double above = continued ? 0 : top;
                if (!last) { Pozioma(page, r + 1, y1); ubytek[end.Strona] = ubytek.GetValueOrDefault(end.Strona) + u.Pozioma(r + 1); }
                if (continued) { Pozioma(page, r, y0); ubytek[end.Strona] = ubytek.GetValueOrDefault(end.Strona) + u.Pozioma(r); }

                for (int i = 0; i < n; i++)
                {
                    var fill = Efektywny(row[i], s).Tlo;
                    if (fill != null)
                        Strony[page].Add(new Prostokat(left[i] + u.Pionowa / 2, y0 - above / 2,
                            left[i + 1] - left[i], y1 + bottom / 2 - (y0 - above / 2), fill, 0));
                }
                if (u.Pionowa > 0)
                    for (int i = 0; i <= n; i++)
                        Strony[page].Add(new Linia(left[i] + u.Pionowa / 2, y0 - above, left[i] + u.Pionowa / 2, y1 + bottom, u.Pionowa, u.Kolor));
            }

            p = end;
            Pozioma(p.Strona, r + 1, p.Y);
            p.Y += bottom;
            Slad(p);
        }
        return p;
    }
}
