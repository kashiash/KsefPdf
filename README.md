# KsefPdf

[![Licencja: MIT](https://img.shields.io/badge/licencja-MIT-green.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4.svg)](https://dotnet.microsoft.com/)

**KsefPdf zamienia XML faktury ustrukturyzowanej FA(3) z KSeF na PDF-wizualizację. Działa bez Node.js i bez zewnętrznych usług.**

To port na C# (niezależna reimplementacja) wizualizacji z oficjalnej biblioteki [CIRFMF/ksef-pdf-generator](https://github.com/CIRFMF/ksef-pdf-generator) (Node.js/TypeScript, wersja 1.1.48, licencja MIT), zrobiony specjalnie pod C#/.NET. To nie jest fork gitowy: kod napisano od nowa w C#, a układ wizualizacji odwzorowano. Node.js nie jest potrzebny.

> **Ważne: licencja DevExpress.**
> PDF jest rysowany przez `PdfDocumentProcessor` z komercyjnego pakietu NuGet `DevExpress.Document.Processor` (testowana wersja 26.1.7).
> Żeby używać tej biblioteki, musisz mieć własną, komercyjną licencję DevExpress.
> To repozytorium nie zawiera binariów, licencji ani kluczy DevExpress.

## Dla kogo

- Dla programistów .NET, którzy pobierają faktury z KSeF i chcą dać użytkownikom czytelny PDF.
- Dla firm, które mają już licencję DevExpress i nie chcą stawiać dodatkowych usług (Node.js, przeglądarka bez głowy, serwis w chmurze).

## Instalacja

Na razie bibliotekę dodajesz ze źródeł.

1. Sklonuj repozytorium: `git clone https://github.com/kashiash/KsefPdf.git`
2. Dodaj referencję do projektu:

```
dotnet add reference ścieżka/do/KsefPdf/src/KsefPdf/KsefPdf.csproj
```

Pakiet NuGet: przygotowany, jeszcze nie opublikowany (patrz "Publikacja NuGet" niżej).

Projekt celuje w `net10.0`. Zależności: `DevExpress.Document.Processor` (komercyjna) i `QRCoder` (MIT).

## Publikacja NuGet

Stan: paczka jest przygotowana, jeszcze **nie opublikowana** na nuget.org. Instalacja z NuGet (`dotnet add package KsefPdf`) będzie możliwa po pierwszej publikacji. Paczka nie zawiera DevExpress. `DevExpress.Document.Processor` jest zwykłą zależnością NuGet, a licencję DevExpress masz mieć sam.

Jak wydać wersję:

1. W repozytorium: Settings → Secrets and variables → Actions → New repository secret. Nazwa: `NUGET_API_KEY`, wartość: klucz API z nuget.org (zakres: push, pakiet `KsefPdf`).
2. Utwórz i wypchnij tag: `git tag v0.1.0 && git push --tag`.
3. Workflow `.github/workflows/nuget.yml` zbuduje paczkę z wersją z tagu, wgra artefakt i wypchnie go na nuget.org tylko wtedy, gdy sekret istnieje.

Ręczne uruchomienie workflow (workflow_dispatch) działa w trybie suchym: buduje i pakuje, ale niczego nie publikuje.

Lokalnie: `dotnet pack src/KsefPdf/KsefPdf.csproj -c Release -o <katalog>`.

## Przykład użycia

```csharp
using KsefPdf;

byte[] xml = File.ReadAllBytes("faktura.xml");           // oryginalne bajty XML z KSeF
string link = KsefPdfGenerator.LinkWeryfikacyjny(xml);    // link weryfikacyjny (KOD I)
byte[] pdf = KsefPdfGenerator.Generuj(xml, "numer-ksef", link);
File.WriteAllBytes("faktura.pdf", pdf);
```

Dwie metody publiczne w klasie `KsefPdfGenerator`:

| Metoda | Co robi |
|---|---|
| `byte[] Generuj(byte[] xml, string? numerKsef, string? linkWeryfikacyjny)` | Zwraca bajty PDF. Gdy `linkWeryfikacyjny` jest `null`, kod QR jest pomijany. |
| `string LinkWeryfikacyjny(byte[] xml, string adres = "https://qr.ksef.mf.gov.pl")` | Buduje link z NIP sprzedawcy, daty wystawienia i skrótu SHA-256 pliku XML. |

Przekaż **oryginalne bajty** XML z KSeF. Skrót w linku liczy się z dokładnie tych bajtów.
Dla innej wersji schemy niż FA(3) metoda `Generuj` rzuca `NotSupportedException`.

## Jak wygląda wynik

Strona 1 PDF wygenerowanego z fikcyjnej faktury testowej (NIP 1111111111 i 2222222222, dane wymyślone):

![Strona 1 przykładowego PDF](docs/przyklad-strona1.png)

## Co jest w PDF

| Element | Zawartość |
|---|---|
| Nagłówek | Logo tekstowe, numer faktury, rodzaj faktury, numer KSeF |
| Sprzedawca i Nabywca | NIP, nazwa, adres, dane kontaktowe, oznaczenia JST i GV |
| Szczegóły | Data wystawienia, kod waluty, dane faktur korygowanych |
| Pozycje | Tabela wierszy: nazwa, cena, ilość, miara, stawka, wartość |
| Podsumowanie VAT | Netto, podatek i brutto w podziale na stawki |
| Płatność | Informacja o płatności, data zapłaty, forma płatności |
| Kod QR | Kod z linkiem weryfikacyjnym i numerem KSeF pod spodem |
| Stopka | Informacje ze stopki faktury i numeracja stron ("1 z 2") |

Faktura może zająć kilka stron. Numer strony jest w dolnym marginesie.

## Ograniczenia

- Obsługiwany jest tylko schemat **FA(3)**. Starsze schematy nie działają.
- To **nie jest oficjalna wizualizacja Ministerstwa Finansów**. Nie ma jej wsparcia.
- Nie ma gwarancji, że PDF jest zgodny 1:1 z wizualizacją MF. **Źródłem prawdy jest XML faktury**, nie PDF.
- Kod QR **nie był sprawdzony skanowaniem telefonem**. Traktuj go jako niezweryfikowany. Link pod kodem możesz otworzyć ręcznie.
- Zależność od DevExpress jest jedynym komercyjnym elementem. Zamiana silnika PDF (`src/KsefPdf/Rysowanie.cs`) na darmowy jest możliwa, ale jeszcze nie zrobiona.

## Testy i budowanie

```
dotnet build -c Release
dotnet test -c Release
```

Testy używają wyłącznie syntetycznej, fikcyjnej faktury (`tests/KsefPdf.Tests/FakturaSyntetyczna.cs`). Do uruchomienia potrzebna jest licencja DevExpress.

## Pochodzenie i atrybucja

- Układ i treść wizualizacji to port do C# projektu [CIRFMF/ksef-pdf-generator](https://github.com/CIRFMF/ksef-pdf-generator) (licencja MIT, wersja 1.1.48, commit d766b7b). To niezależny port, nie oficjalny produkt CIRF ani MF.
- Czcionki Roboto Regular i Roboto Medium: Google LLC, Apache License 2.0.
- Kod QR: [QRCoder](https://github.com/codebude/QRCoder) 1.8.0, licencja MIT.

Pełne teksty licencji: [`THIRD-PARTY-NOTICES.txt`](THIRD-PARTY-NOTICES.txt).

## Licencja

Kod tego repozytorium: **MIT**, patrz [`LICENSE`](LICENSE). Licencja MIT dotyczy tylko tego kodu. DevExpress ma osobną, komercyjną licencję.

---

## English

**KsefPdf turns a KSeF structured invoice (FA(3) XML) into a PDF visualization. No Node.js, no external services.**

A C# port (independent reimplementation) of the visualization from the official [CIRFMF/ksef-pdf-generator](https://github.com/CIRFMF/ksef-pdf-generator) library (Node.js/TypeScript, version 1.1.48, MIT), built specifically for C#/.NET. Not a git fork: the code is written from scratch in C# and the visualization layout is reproduced. No Node.js needed.

> **Important: DevExpress license required.** The PDF is rendered with `PdfDocumentProcessor` from the commercial NuGet package `DevExpress.Document.Processor` (tested with 26.1.7). You need your own DevExpress license. The repository ships no DevExpress binaries, licenses or keys.

Install: from source for now (`dotnet add reference .../src/KsefPdf/KsefPdf.csproj`). The NuGet package is prepared but not yet published.

```csharp
using KsefPdf;

byte[] xml = File.ReadAllBytes("invoice.xml");           // original XML bytes from KSeF
string link = KsefPdfGenerator.LinkWeryfikacyjny(xml);    // verification link ("KOD I")
byte[] pdf = KsefPdfGenerator.Generuj(xml, "ksef-number", link);
File.WriteAllBytes("invoice.pdf", pdf);
```

- `Generuj(byte[] xml, string? numerKsef, string? linkWeryfikacyjny)` returns the PDF bytes. A `null` link omits the QR code.
- `LinkWeryfikacyjny(byte[] xml, string adres = "https://qr.ksef.mf.gov.pl")` builds the link from the seller's tax ID, issue date and the file's SHA-256.
- Any schema other than FA(3) throws `NotSupportedException`.

Limitations: FA(3) only. Not the official Ministry of Finance visualization, and no 1:1 guarantee; the invoice XML is the source of truth. The QR code has not been verified by scanning with a phone.

Tests: `dotnet test -c Release` (synthetic, fictitious invoice only; a DevExpress license is needed).

Attribution: layout ported from [CIRFMF/ksef-pdf-generator](https://github.com/CIRFMF/ksef-pdf-generator) (MIT); Roboto fonts (Apache 2.0); QRCoder (MIT). See `THIRD-PARTY-NOTICES.txt`. This repository's code is MIT-licensed (see `LICENSE`).
