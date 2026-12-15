namespace KsefPdf;

internal enum Wyrownanie { Lewo, Srodek, Prawo }

/// <summary>Dziedziczone są: rozmiar, grubość, kolor, wyrównanie, tło i link. Marginesy nie.</summary>
internal sealed record Styl(double? Rozmiar = null, bool? Gruby = null, string? Kolor = null, Wyrownanie? Wyrownaj = null,
    string? Tlo = null, string? Link = null, double? MarginesL = null, double? MarginesG = null, double? MarginesP = null, double? MarginesD = null)
{
    public Styl Na(Styl s) => new(s.Rozmiar ?? Rozmiar, s.Gruby ?? Gruby, s.Kolor ?? Kolor, s.Wyrownaj ?? Wyrownaj,
        s.Tlo ?? Tlo, s.Link ?? Link, s.MarginesL ?? MarginesL, s.MarginesG ?? MarginesG, s.MarginesP ?? MarginesP, s.MarginesD ?? MarginesD);
}

/// <summary>Węzeł dokumentu, odpowiednik Content z pdfmake.</summary>
internal abstract class Wezel
{
    public List<string> Style = new();
    public Styl Wlasny = new();
    public bool Nierozdzielny;

    // wynik pomiaru
    public double Min, Max;
}

/// <summary>Tekst: albo napis, albo lista fragmentów (każdy z własnym stylem).</summary>
internal sealed class Tekst : Wezel
{
    public string Napis = "";
    public List<Tekst>? Czesci;
    internal List<Slowo>? Slowa;
}

internal sealed class Stos : Wezel
{
    public List<Wezel> Elementy = new();
}

internal sealed class Kolumna
{
    public required Wezel Tresc;
    public string Szerokosc = "*";
}

internal sealed class Kolumny : Wezel
{
    public List<Kolumna> Lista = new();
    public double Odstep;
}

internal sealed class Uklad
{
    public Func<int, double> Pozioma = _ => 1;
    public double Pionowa = 1;
    public double Lewo = 4, Prawo = 4, Gora = 2, Dol = 2;
    public string Kolor = "#BABABA";
}

internal sealed class Tabela : Wezel
{
    public List<Wezel[]> Wiersze = new();
    public List<string> Szerokosci = new();
    public int Naglowkowe;
    public int ZNaglowkiem;
    public Uklad Uklad = new();
    internal double[] Obliczone = [];
}

internal sealed class Qr : Wezel
{
    public required string Dane;
    public double Dopasuj = 150;
    internal bool[,]? Matryca;
    internal double Modul;
}
