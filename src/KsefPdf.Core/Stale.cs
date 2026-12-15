namespace KsefPdf;

/// <summary>Słowniki z FA.const.ts i pl.ts.</summary>
internal static class Stale
{
    public static readonly IReadOnlyDictionary<string, string> Kraje = WczytajKraje();

    static Dictionary<string, string> WczytajKraje()
    {
        using var reader = new StreamReader(typeof(Stale).Assembly.GetManifestResourceStream("kraje.txt")!);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimEnd('\r').Split('\t')).ToDictionary(p => p[0], p => p[1]);
    }

    public static readonly Dictionary<string, string> FormaPlatnosci = new()
    {
        ["1"] = "Gotówka", ["2"] = "Karta", ["3"] = "Bon", ["4"] = "Czek", ["5"] = "Kredyt", ["6"] = "Przelew", ["7"] = "Mobilna"
    };

    public static readonly Dictionary<string, string> Stawki = new()
    {
        ["23"] = "23%", ["22"] = "22%", ["8"] = "8%", ["7"] = "7%", ["5"] = "5%", ["4"] = "4%", ["3"] = "3%",
        ["0 KR"] = "0% - KR", ["0 WDT"] = "0% - WDT", ["0 EX"] = "0% - EX", ["zw"] = "zw", ["oo"] = "oo",
        ["np I"] = "np I", ["np II"] = "np II"
    };

    public static readonly Dictionary<string, string> TypKorekty = new()
    {
        ["1"] = "Korekta skutkująca w dacie ujęcia faktury pierwotnej",
        ["2"] = "Korekta skutkująca w dacie wystawienia faktury korygującej",
        ["3"] = "Korekta skutkująca w dacie innej, w tym gdy dla różnych pozycji faktury korygującej daty te są różne"
    };

    public static readonly Dictionary<string, string> RolaPodmiotu3 = new()
    {
        ["1"] = "Faktor - w przypadku, gdy na fakturze występują dane faktora",
        ["2"] = "Odbiorca - w przypadku, gdy na fakturze występują dane jednostek wewnętrznych, oddziałów, wyodrębnionych w ramach nabywcy, które same nie stanowią nabywcy w rozumieniu ustawy",
        ["3"] = "Podmiot pierwotny - w przypadku, gdy na fakturze występują dane podmiotu będącego w stosunku do podatnika podmiotem przejętym lub przekształconym, który dokonywał dostawy lub świadczył usługę. Z wyłączeniem przypadków, o których mowa w art. 106j ust.2 pkt 3 ustawy, gdy dane te wykazywane są w części Podmiot1K",
        ["4"] = "Dodatkowy nabywca - w przypadku, gdy na fakturze występują dane kolejnych (innych niż wymieniony w części Podmiot2) nabywców",
        ["5"] = "Wystawca faktury - w przypadku, gdy na fakturze występują dane podmiotu wystawiającego fakturę w imieniu podatnika. Nie dotyczy przypadku, gdy wystawcą faktury jest nabywca",
        ["6"] = "Dokonujący płatności - w przypadku, gdy na fakturze występują dane podmiotu regulującego zobowiązanie w miejsce nabywcy",
        ["7"] = "Jednostka samorządu terytorialnego - wystawca",
        ["8"] = "Jednostka samorządu terytorialnego - odbiorca",
        ["9"] = "Członek grupy VAT - wystawca",
        ["10"] = "Członek grupy VAT - odbiorca",
        ["11"] = "Pracownik"
    };

    public static readonly Dictionary<string, string> RolaUpowaznionego = new()
    {
        ["1"] = "Organ egzekucyjny", ["2"] = "Komornik sądowy", ["3"] = "Przedstawiciel podatkowy"
    };

    public static readonly Dictionary<string, string> Transport = new()
    {
        ["1"] = "Transport morski", ["2"] = "Transport kolejowy", ["3"] = "Transport drogowy", ["4"] = "Transport lotniczy",
        ["5"] = "Przesyłka pocztowa", ["7"] = "Stałe instalacje przesyłowe", ["8"] = "Żegluga śródlądowa"
    };

    public static readonly Dictionary<string, string> Ladunek = new()
    {
        ["1"] = "Bańka", ["2"] = "Beczka", ["3"] = "Butla", ["4"] = "Karton", ["5"] = "Kanister", ["6"] = "Klatka",
        ["7"] = "Kontener", ["8"] = "Kosz/koszyk", ["9"] = "Łubianka", ["10"] = "Opakowanie zbiorcze", ["11"] = "Paczka",
        ["12"] = "Pakiet", ["13"] = "Paleta", ["14"] = "Pojemnik", ["15"] = "Pojemnik do ładunków masowych stałych",
        ["16"] = "Pojemnik do ładunków masowych w postaci płynnej", ["17"] = "Pudełko", ["18"] = "Puszka", ["19"] = "Skrzynia", ["20"] = "Worek"
    };

    public static readonly Dictionary<string, string> RachunekWlasny = new()
    {
        ["1"] = "Rachunek banku lub rachunek spółdzielczej kasy oszczędnościowo-kredytowej służący do dokonywania rozliczeń z tytułu nabywanych przez ten bank lub tę kasę wierzytelności pieniężnych",
        ["2"] = "Rachunek banku lub rachunek spółdzielczej kasy oszczędnościowo-kredytowej wykorzystywany przez ten bank lub tę kasę do pobrania należności od nabywcy towarów lub usług za dostawę towarów lub świadczenie usług, potwierdzone fakturą, i przekazania jej w całości albo części dostawcy towarów lub usługodawcy",
        ["3"] = "Rachunek banku lub rachunek spółdzielczej kasy oszczędnościowo-kredytowej prowadzony przez ten bank lub tę kasę w ramach gospodarki własnej, niebędący rachunkiem rozliczeniowym"
    };

    public static readonly Dictionary<string, string> StatusPodatnika = new()
    {
        ["1"] = "Stan likwidacji", ["2"] = "Postępowanie restrukturyzacyjne", ["3"] = "Stan upadłości", ["4"] = "Przedsiębiorstwo w spadku"
    };
}
