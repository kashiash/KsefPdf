using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Text;

namespace KsefPdf;

/// <summary>Metryki TrueType (cmap, hmtx, hhea, kerning z GPOS). Szerokości i łamanie liczymy sami, jak pdfmake.</summary>
internal sealed class Font
{
    public static readonly Font Zwykly = new("Roboto-Regular.ttf");
    public static readonly Font Gruby = new("Roboto-Medium.ttf");

    readonly byte[] d;
    readonly Dictionary<string, int> tables = new();
    readonly Dictionary<int, int> cmap = new();
    readonly ConcurrentDictionary<long, int> pairs = new();
    readonly int upm, hMetrics, hmtx;
    readonly List<int[]> kern = new();

    public byte[] Bytes => d;
    public double Ascender { get; }
    public double LineHeight { get; }

    Font(string resource)
    {
        using var s = typeof(Font).Assembly.GetManifestResourceStream(resource)!;
        var ms = new MemoryStream();
        s.CopyTo(ms);
        d = ms.ToArray();
        for (int i = 0, n = U16(4); i < n; i++)
            tables[Encoding.ASCII.GetString(d, 12 + i * 16, 4)] = (int)U32(12 + i * 16 + 8);
        upm = U16(tables["head"] + 18);
        int hhea = tables["hhea"];
        int asc = S16(hhea + 4), desc = S16(hhea + 6);
        hMetrics = U16(hhea + 34);
        hmtx = tables["hmtx"];
        Ascender = (double)asc / upm;
        LineHeight = (double)(asc - desc) / upm;
        ReadCmap();
        ReadKerning();
    }

    int U16(int o) => BinaryPrimitives.ReadUInt16BigEndian(d.AsSpan(o));
    int S16(int o) => BinaryPrimitives.ReadInt16BigEndian(d.AsSpan(o));
    uint U32(int o) => BinaryPrimitives.ReadUInt32BigEndian(d.AsSpan(o));

    void ReadCmap()
    {
        int c = tables["cmap"];
        for (int i = 0, n = U16(c + 2); i < n; i++)
        {
            int t = c + (int)U32(c + 4 + i * 8 + 4);
            if (U16(t) != 4) continue;
            int seg = U16(t + 6) / 2, ends = t + 14, starts = ends + seg * 2 + 2, deltas = starts + seg * 2, ranges = deltas + seg * 2;
            for (int k = 0; k < seg; k++)
                for (int ch = U16(starts + k * 2); ch <= U16(ends + k * 2) && ch != 0xFFFF; ch++)
                {
                    int ro = U16(ranges + k * 2);
                    int g = ro == 0 ? ch : U16(ranges + k * 2 + ro + (ch - U16(starts + k * 2)) * 2);
                    if (ro == 0 || g != 0) g = (g + U16(deltas + k * 2)) & 0xFFFF;
                    cmap[ch] = g;
                }
        }
    }

    void ReadKerning()
    {
        if (!tables.TryGetValue("GPOS", out int g)) return;
        int features = g + U16(g + 6), lookups = g + U16(g + 8);
        var used = new SortedSet<int>();
        for (int i = 0, n = U16(features); i < n; i++)
        {
            int rec = features + 2 + i * 6;
            if (Encoding.ASCII.GetString(d, rec, 4) != "kern") continue;
            int f = features + U16(rec + 4);
            for (int k = 0, m = U16(f + 2); k < m; k++) used.Add(U16(f + 4 + k * 2));
        }
        foreach (var index in used)
        {
            int l = lookups + U16(lookups + 2 + index * 2), type = U16(l);
            var subs = new List<int>();
            for (int k = 0, m = U16(l + 4); k < m; k++)
            {
                int sub = l + U16(l + 6 + k * 2);
                if (type == 9 && U16(sub + 2) == 2) subs.Add(sub + (int)U32(sub + 4));
                else if (type == 2) subs.Add(sub);
            }
            if (subs.Count > 0) kern.Add(subs.ToArray());
        }
    }

    int Coverage(int t, int glyph)
    {
        if (U16(t) == 1)
        {
            for (int i = 0, n = U16(t + 2); i < n; i++)
                if (U16(t + 4 + i * 2) == glyph) return i;
        }
        else
            for (int i = 0, n = U16(t + 2); i < n; i++)
            {
                int r = t + 4 + i * 6;
                if (glyph >= U16(r) && glyph <= U16(r + 2)) return U16(r + 4) + glyph - U16(r);
            }
        return -1;
    }

    int ClassOf(int t, int glyph)
    {
        if (U16(t) == 1)
        {
            int start = U16(t + 2), count = U16(t + 4);
            return glyph >= start && glyph < start + count ? U16(t + 6 + (glyph - start) * 2) : 0;
        }
        for (int i = 0, n = U16(t + 2); i < n; i++)
        {
            int r = t + 4 + i * 6;
            if (glyph >= U16(r) && glyph <= U16(r + 2)) return U16(r + 4);
        }
        return 0;
    }

    int Kern(int left, int right)
    {
        int sum = 0;
        foreach (var subtables in kern)
            foreach (var t in subtables)
            {
                int ci = Coverage(t + U16(t + 2), left);
                if (ci < 0) continue;
                int vf1 = U16(t + 4), vf2 = U16(t + 6);
                int size1 = int.PopCount(vf1) * 2, size2 = int.PopCount(vf2) * 2, xAdv = int.PopCount(vf1 & 3) * 2;
                if (U16(t) == 1)
                {
                    int set = t + U16(t + 10 + ci * 2), rec = 2 + size1 + size2;
                    bool found = false;
                    for (int i = 0, n = U16(set); i < n && !found; i++)
                        if (U16(set + 2 + i * rec) == right)
                        {
                            if ((vf1 & 4) != 0) sum += S16(set + 2 + i * rec + 2 + xAdv);
                            found = true;
                        }
                    if (!found) continue;
                }
                else
                {
                    int c1 = ClassOf(t + U16(t + 8), left), c2 = ClassOf(t + U16(t + 10), right), n2 = U16(t + 14);
                    if ((vf1 & 4) != 0) sum += S16(t + 16 + (c1 * n2 + c2) * (size1 + size2) + xAdv);
                }
                break;
            }
        return sum;
    }

    public double Width(string text, double size)
    {
        long units = 0;
        int prev = -1;
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value is 0x200B or '\r' or '\n') continue;
            int glyph = cmap.GetValueOrDefault(rune.Value);
            units += U16(hmtx + Math.Min(glyph, hMetrics - 1) * 4);
            if (prev >= 0)
            {
                int left = prev;
                units += pairs.GetOrAdd(((long)left << 32) | (uint)glyph, _ => Kern(left, glyph));
            }
            prev = glyph;
        }
        return units * size / upm;
    }

    /// <summary>DevExpress rysuje bez kerningu, więc tekst dzielimy w miejscach par kerningowych i każdy kawałek stawiamy sami.</summary>
    public IEnumerable<(string Czesc, double X)> Odcinki(string text, double size)
    {
        int start = 0, i = 0, prev = -1;
        foreach (var rune in text.EnumerateRunes())
        {
            if (rune.Value is not (0x200B or '\r' or '\n'))
            {
                int glyph = cmap.GetValueOrDefault(rune.Value), left = prev;
                if (left >= 0 && pairs.GetOrAdd(((long)left << 32) | (uint)glyph, _ => Kern(left, glyph)) != 0)
                {
                    yield return (text[start..i], Width(text[..start], size));
                    start = i;
                }
                prev = glyph;
            }
            i += rune.Utf16SequenceLength;
        }
        yield return (text[start..], Width(text[..start], size));
    }
}
