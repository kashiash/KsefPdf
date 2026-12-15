# KsefPdf.PdfSharp

**DARMOWA wersja generatora PDF dla faktur KSeF FA(3). Bez DevExpress, bez Node.js, bez płatnych licencji.** Rysuje PDF przez [PDFsharp](https://docs.pdfsharp.net/) (licencja MIT), działa na Windows i Linuxie.

To odpowiednik pakietu `KsefPdf` (który wymaga komercyjnej licencji DevExpress). Układ i treść pochodzą z tego samego wspólnego rdzenia (`KsefPdf.Core`), więc na sprawdzonych 1452 prawdziwych fakturach oba pakiety dają tę samą liczbę stron i ten sam tekst. Jeśli masz licencję DevExpress i wolisz ten silnik, użyj pakietu [`KsefPdf`](https://github.com/kashiash/KsefPdf).

Port na C# (niezależna reimplementacja) wizualizacji z [CIRFMF/ksef-pdf-generator](https://github.com/CIRFMF/ksef-pdf-generator) (Node.js, wersja 1.1.48, MIT).

## Użycie

```csharp
using KsefPdf.PdfSharp;

byte[] xml = File.ReadAllBytes("faktura.xml");                         // oryginalne bajty XML z KSeF
string link = KsefPdfSharpGenerator.LinkWeryfikacyjny(xml);            // link weryfikacyjny (KOD I)
byte[] pdf = KsefPdfSharpGenerator.Generuj(xml, "numer-ksef", link);   // null w linku = bez kodu QR
File.WriteAllBytes("faktura.pdf", pdf);
```

Tylko schemat FA(3); inny rzuca `NotSupportedException`.

## Uwagi

- Zależność: PDFsharp przypięte do **6.2.4 (MIT)**. Wersje 6.5.x są na licencji AGPL-3.0, nie podnoś bez sprawdzenia licencji.
- Biblioteka ustawia globalny `GlobalFontSettings.FontResolver` (czcionki Roboto są osadzone), o ile aplikacja nie ustawiła własnego. Własny resolver musi wtedy znać rodziny "Roboto" i "Roboto Medium".
- To nie jest oficjalna wizualizacja MF. Źródłem prawdy jest XML faktury.

Repozytorium, ograniczenia i atrybucja: https://github.com/kashiash/KsefPdf

---

**English.** FREE edition of KsefPdf: renders a KSeF FA(3) invoice (XML) to PDF using PDFsharp (MIT). No DevExpress, no Node.js, runs on Windows and Linux. The commercial-engine edition is the `KsefPdf` package (needs a DevExpress license). On 1452 real invoices both editions produced the same page count and text. PDFsharp is pinned to 6.2.4 (MIT); 6.5.x is AGPL-3.0. Only FA(3) is supported. Usage: `KsefPdfSharpGenerator.Generuj(xml, ksefNumber, link)`.
