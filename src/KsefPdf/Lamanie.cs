namespace KsefPdf;

internal sealed class Slowo
{
    public string Tekst = "";
    public Font Font = Font.Zwykly;
    public double Rozmiar;
    public string Kolor = "black";
    public string? Link;
    public Wyrownanie Wyrownaj;
    public double Szerokosc, ObcieteZPrzodu, ObcieteZTylu, X;
    public bool KoniecWiersza, BezNowegoWiersza;

    public double Wysokosc => Font.LineHeight * Rozmiar * 1.2;
    public double Wznios => Font.Ascender * Rozmiar;

    public void Zmierz()
    {
        Szerokosc = Font.Width(Tekst, Rozmiar);
        var bezPrzodu = Tekst.TrimStart(Lamanie.Spacje);
        var bezTylu = Tekst.TrimEnd(Lamanie.Spacje);
        ObcieteZPrzodu = bezPrzodu.Length == Tekst.Length ? 0 : Font.Width(Tekst[..^bezPrzodu.Length], Rozmiar);
        ObcieteZTylu = bezTylu.Length == Tekst.Length ? 0 : Font.Width(Tekst[bezTylu.Length..], Rozmiar);
    }

    public Slowo Kopia() => (Slowo)MemberwiseClone();
}

/// <summary>Uproszczone UAX #14 (tyle, ile występuje na fakturach): po spacji, ZWSP, łączniku, ukośniku, ?, !, |.</summary>
internal static class Lamanie
{
    public static readonly char[] Spacje = [' ', '\t', '\n', '\r'];

    public static List<(string Tekst, bool Koniec)> Slowa(string text)
    {
        var words = new List<(string, bool)>();
        if (text.Length == 0) { words.Add(("", false)); return words; }
        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] == '\n')
            {
                words.Add((text[start..i].TrimEnd('\r'), true));
                start = i + 1;
            }
            else if (i + 1 < text.Length && Mozna(text, i))
            {
                words.Add((text[start..(i + 1)], false));
                start = i + 1;
            }
        }
        if (start < text.Length) words.Add((text[start..], false));
        return words;
    }

    static bool Mozna(string t, int i)
    {
        char a = t[i], b = t[i + 1];
        if (b is '\n' or '\r' or ' ' or '\t' or '​') return false;
        if (a == '\u200B') return true; // UAX14 LB8: po ZWSP łamiemy także przed interpunkcją
        if (b is '!' or '?' or ')' or ']' or '}' or ',' or '.' or ';' or ':' or '/') return false;
        if (a == ' ' || b == ' ') return false;
        if (a is ' ' or '\t')
        {
            int k = i;
            while (k >= 0 && t[k] is ' ' or '\t') k--;
            return k < 0 || t[k] is not ('(' or '[' or '{' or '„');
        }
        if (a == '-') return !char.IsDigit(b) && i > 0 && t[i - 1] != ' ' && t[i - 1] != '(';
        if (a == '/') return !char.IsDigit(b) && b != '-'; // UAX14 LB21: nie łamiemy przed łącznikiem
        if (a is '?' or '!' or '|' or '–' or '—' or '}') return char.IsLetterOrDigit(b);
        if (b is '(' or '[' or '{') return !char.IsLetterOrDigit(a) && a is not ('(' or '[' or '{' or '"' or '\'');
        return false;
    }
}
