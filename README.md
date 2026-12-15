# KsefPdf

> **UWAGA / WARNING — wymagana licencja komercyjna DevExpress.**
> Biblioteka rysuje PDF przez `PdfDocumentProcessor` z pakietu NuGet `DevExpress.Document.Processor` (testowana wersja 26.1.7). To pakiet komercyjny: do użycia potrzebujesz własnej licencji DevExpress. Repozytorium nie zawiera żadnych binariów, licencji ani kluczy DevExpress.
> This library renders PDF through `PdfDocumentProcessor` from the commercial NuGet package `DevExpress.Document.Processor` (tested with 26.1.7). You need your own DevExpress license. The repository ships no DevExpress binaries, licenses or keys.

## Po polsku

Biblioteka .NET (net10.0), która generuje PDF z faktury ustrukturyzowanej **KSeF w formacie FA(3)**. To niezależny port układu i treści wizualizacji z projektu [CIRFMF/ksef-pdf-generator](https://github.com/CIRFMF/ksef-pdf-generator) (MIT, wersja 1.1.48, commit d766b7b) do C#, bez Node.js i JavaScriptu. Obsługiwany jest wyłącznie FA(3).

### Użycie

```csharp
byte[] xml = File.ReadAllBytes("faktura.xml");               // oryginalne bajty XML z KSeF
string link = KsefPdfGenerator.LinkWeryfikacyjny(xml);        // link weryfikacyjny (KOD I)
byte[] pdf = KsefPdfGenerator.Generuj(xml, "numer-ksef", link);
File.WriteAllBytes("faktura.pdf", pdf);
```

- `Generuj(byte[] xml, string? numerKsef, string? linkWeryfikacyjny)` zwraca bajty PDF. `linkWeryfikacyjny = null` pomija kod QR.
- `LinkWeryfikacyjny(byte[] xml, string adres = "https://qr.ksef.mf.gov.pl")` buduje link z NIP sprzedawcy, daty wystawienia i skrótu SHA-256 pliku.
- Inna wersja schemy niż FA (3) kończy się `NotSupportedException`.

### Ograniczenia

- To niezależny port, nie oficjalna biblioteka Ministerstwa Finansów i nie ma jej wsparcia.
- Brak gwarancji zgodności z wizualizacją MF. Przy rozbieżnościach źródłem prawdy jest XML faktury, nie PDF.
- Kod QR nie został sprawdzony skanowaniem telefonem. Traktuj go jako niezweryfikowany.
- Tylko FA(3). Starsze schematy nie są obsługiwane.
- TODO: zależność od DevExpress jest jedynym komercyjnym elementem. Zamiana renderowania (`src/KsefPdf/Rysowanie.cs`) na darmowy silnik PDF jest możliwa, ale nie została zrobiona.

### Budowanie i testy

```
dotnet build -c Release
dotnet test -c Release
```

Testy używają wyłącznie syntetycznej, fikcyjnej faktury (`tests/KsefPdf.Tests/FakturaSyntetyczna.cs`).

### Licencje

MIT (kod tego repozytorium, patrz `LICENSE`). Składniki zewnętrzne i atrybucje: `THIRD-PARTY-NOTICES.txt` (ksef-pdf-generator MIT, Roboto Apache 2.0, QRCoder MIT).

## English

A .NET (net10.0) library that renders a PDF from a **KSeF structured invoice in FA(3)** format. It is an independent C# port of the visual layout and content of [CIRFMF/ksef-pdf-generator](https://github.com/CIRFMF/ksef-pdf-generator) (MIT, version 1.1.48, commit d766b7b), with no Node.js or JavaScript. Only FA(3) is supported.

### Usage

```csharp
byte[] xml = File.ReadAllBytes("invoice.xml");               // original XML bytes from KSeF
string link = KsefPdfGenerator.LinkWeryfikacyjny(xml);        // verification link ("KOD I")
byte[] pdf = KsefPdfGenerator.Generuj(xml, "ksef-number", link);
File.WriteAllBytes("invoice.pdf", pdf);
```

- `Generuj(byte[] xml, string? numerKsef, string? linkWeryfikacyjny)` returns the PDF bytes. A `null` link omits the QR code.
- `LinkWeryfikacyjny(byte[] xml, string adres = "https://qr.ksef.mf.gov.pl")` builds the link from the seller's tax ID, the issue date and the file's SHA-256.
- Any schema version other than FA (3) throws `NotSupportedException`.

### Limitations

- Independent port: not the official Ministry of Finance library and not supported by it.
- No guarantee of parity with the official visualization. If they differ, the invoice XML is the source of truth, not the PDF.
- The QR code has not been verified by scanning with a phone. Treat it as unverified.
- FA(3) only.
- TODO: DevExpress is the only commercial dependency. Replacing the renderer (`src/KsefPdf/Rysowanie.cs`) with a free PDF engine is possible but not done.

### Build and test

```
dotnet build -c Release
dotnet test -c Release
```

Tests use a synthetic, fictitious invoice only.

### License

MIT for this repository's code (see `LICENSE`). Third-party components and attributions: `THIRD-PARTY-NOTICES.txt` (ksef-pdf-generator MIT, Roboto Apache 2.0, QRCoder MIT).
