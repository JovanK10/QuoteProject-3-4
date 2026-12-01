# Predlog serverske arhitekture i domena

**Status:** predlog za pregled (softver arhitekta).
**Obuhvat:** samo unutrašnjost backenda. Sistemska arhitektura, baza, deployment i klijenti nisu deo ovog dokumenta.

## Ukratko

Backend je jedan ASP.NET Core 10 Web API projekat sa kontrolerima, podeljen po folderima. Pristup podacima ide preko interfejsa, a trenutno postoji implementacija u memoriji da bi API radio i pre nego što baza bude spremna. Autentifikacija koristi JWT.

Predlog je namerno jednostavan: desetak ruta ne opravdava više projekata ni servisni sloj, a oba mogu da se dodaju kasnije bez promene API-ja.

## Struktura

```text
HTTP zahtev
    |
    v
Controllers
    |-- Contracts       oblik zahteva i odgovora, validacija
    |-- Auth            JWT tokeni, čitanje korisnika iz tokena
    |-- Domain          Quote, AppUser, kategorije, pravila
    `-- Persistence     samo interfejsi: IQuoteRepository, IUserRepository
            ^
            | implementira
            |
        Persistence/InMemory    privremeno skladište

Program.cs bira koja implementacija se koristi.
Baza će biti nova implementacija istih interfejsa.
```

| Folder | Odgovornost | Ne sme da sadrži |
| --- | --- | --- |
| `Domain` | Entiteti i poslovna pravila | ASP.NET tipove, HTTP, skladištenje |
| `Contracts` | DTO klase i validacija ulaza | Poslovnu logiku |
| `Controllers` | Tok zahteva i mapiranje na status kodove | Poslovna pravila, pristup konkretnom skladištu |
| `Auth` | Podešavanja i izdavanje JWT tokena | Poslovna pravila o quotovima |
| `Persistence` | Interfejsi prema skladištu | Kod vezan za konkretnu bazu. On dobija svoj podfolder, pored `InMemory` |
| `Persistence/InMemory` | Privremeno skladište i probni podaci za razvoj | Bilo šta što ide u produkciju |

**Pravilo zavisnosti:** `Domain` ne zavisi ni od čega u projektu. `Persistence` i `Auth` zavise od `Domain`. `Contracts` koristi `Domain` za ograničenja, proveru kategorije i mapiranje. `Controllers` zavise od `Contracts`, `Auth`, `Domain` i interfejsa u `Persistence`, a nikad od `Persistence/InMemory`. Konkretnu implementaciju bira `Program.cs`. Ovo je dogovor koji se proverava na pregledu koda, jer u jednom projektu kompajler to ne može da nametne.

## Zašto baš ovako

| Razmatrana opcija | Odluka | Razlog |
| --- | --- | --- |
| Više projekata (Core, Persistence, Api) | Ne sada | Veća je složenost nego što traži desetak ruta. Prebacivanje `Domain` i interfejsa u posebnu biblioteku je kasnije mehanička izmena. |
| Servisni sloj | Ne sada | Tokovi imaju po nekoliko linija, pa bi servis samo prosleđivao pozive. Dodaje se ako logika poraste ili ako arhitekta to zatraži. |
| Minimal API | Ne | `[ApiController]` daje automatski 400 za validaciju i lako se objašnjava. |
| ASP.NET Core Identity u celini | Ne | Njegova uobičajena skladišta donose odluke o šemi baze, a to je posao administratora baze. Koristi se samo `PasswordHasher`. |
| Refresh tokeni | Ne sada | Rizičan kod koji zahteva dodatno skladište. Umesto toga, token traje 60 minuta. |
| Rate limiting | Ne sada | Zavisi od podešavanja okruženja. Obavezan je pre stvarne produkcije (vidi "Poznata ograničenja"). |

## Domen

### Quote

Nepromenljiva klasa: izmena pravi novu instancu, a promena postaje trajna tek kada se pozove repozitorijum.

| Polje | Tip | Pravilo |
| --- | --- | --- |
| `Id` | `Guid` | Generiše aplikacija (UUID v7) |
| `Text` | `string` | Obavezno, 1–500 znakova posle uklanjanja razmaka sa krajeva |
| `Author` | `string` | Obavezno, 1–100 znakova posle uklanjanja razmaka sa krajeva. Osoba kojoj se quote pripisuje, a ne korisnik aplikacije |
| `Category` | `QuoteCategory` | Tačno jedna kategorija |
| `CreatedByUserId` | `Guid` | Korisnik koji je dodao quote, uzima se isključivo iz tokena |
| `CreatedAt` | `DateTimeOffset` | Postavlja server, UTC |
| `UpdatedAt` | `DateTimeOffset?` | `null` do prve izmene |

Ponašanje: `Quote.Create(...)`, `quote.WithEdit(...)`, `quote.CanBeChangedBy(userId, isAdmin)`. `Quote.Restore(...)` služi repozitorijumu da vrati quote iz sačuvanih vrednosti.

### AppUser

Klasa se zove `AppUser`, a ne `User`, jer `ControllerBase` već ima svojstvo `User`.

| Polje | Tip | Pravilo |
| --- | --- | --- |
| `Id` | `Guid` | Generiše aplikacija (UUID v7) |
| `Email` | `string` | Obavezan, jedinstven, do 254 znaka, čuva se malim slovima bez razmaka sa krajeva |
| `PasswordHash` | `string` | Nikad ne izlazi sa servera |
| `Role` | `UserRole` | `User` ili `Admin` |
| `CreatedAt` | `DateTimeOffset` | Postavlja server, UTC |

Ponašanje: `AppUser.CreateRegular(...)`, `AppUser.CreateAdmin(...)`, `AppUser.NormalizeEmail(...)`, `user.SetPasswordHash(...)`. `AppUser.Restore(...)` služi repozitorijumu da vrati korisnika iz sačuvanih vrednosti.

### Kategorije

Kategorije su `enum` u kodu, a tekstovi stoje na jednom mestu, u `CategoryCatalog`.

| Enum | Slug (u API-ju) | Naziv (za prikaz) |
| --- | --- | --- |
| `Ljubav` | `ljubav` | Ljubav |
| `Zivot` | `zivot` | Život |
| `Sport` | `sport` | Sport |
| `Vera` | `vera` | Vera |

Način na koji se kategorije čuvaju u bazi je odluka administratora baze.

### Veze

Jedan `AppUser` ima više `Quote` objekata, preko `CreatedByUserId`. To je referenca po id-ju, bez navigacionog svojstva. Ne postoji ruta za brisanje korisnika, pa za sada nije potrebno pravilo kaskadnog brisanja.

### Pravila koja uvek važe

- Quote uvek ima tekst i autora koji nisu prazni i tačno jednu validnu kategoriju.
- `CreatedByUserId` i `CreatedAt` se ne menjaju posle kreiranja.
- `CreatedByUserId` nikad ne dolazi iz tela zahteva.
- Nova registracija je uvek uloga `User`. Zahtev nema polje za ulogu, pa klijent ne može da se proglasi za admina.
- Dva korisnika ne mogu da imaju isti email (poređenje ne razlikuje velika i mala slova).
- Quote menja ili briše samo korisnik koji ga je dodao ili admin.

### Gde koje pravilo živi

| Mesto | Pravila |
| --- | --- |
| Domen | Uklanjanje razmaka, dužine, normalizacija emaila, ko sme da menja quote, šta izmena sme da promeni |
| DTO klase | Validacija koja daje razumljiv 400, uključujući format emaila i proveru da tekst ima vidljiv znak. Bar je stroga koliko i domen, pa greška u domenu znači bag u kodu i postaje 500 |
| Repozitorijum | Atomska jedinstvenost emaila, stabilan redosled liste |
| Kontroleri | Tok zahteva i status kodovi |

## Granica prema bazi

Ovo je jedino što administrator baze dobija od backenda. Šema, tabele, migracije, indeksi i izbor baze ostaju posao te uloge. Liste polja iznad su zahtevi za podatke, a ne šema.

```csharp
public interface IQuoteRepository
{
    Task<(IReadOnlyList<Quote> Items, int TotalCount)> ListAsync(QuoteCategory? category, int page, int pageSize, CancellationToken ct);
    Task<Quote?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(Quote quote, CancellationToken ct);
    Task<bool> UpdateAsync(Quote quote, CancellationToken ct); // false ako ne postoji
    Task<bool> DeleteAsync(Guid id, CancellationToken ct);     // false ako ne postoji
}

public interface IUserRepository
{
    Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<AppUser?> GetByEmailAsync(string normalizedEmail, CancellationToken ct);
    Task<bool> TryAddAsync(AppUser user, CancellationToken ct); // false ako je email zauzet
}
```

Svaka implementacija mora da obezbedi sledeće:

- Provera i upis emaila su atomski.
- `ListAsync` sortira po `CreatedAt` pa po `Id`, oba opadajuće, a `TotalCount` važi za isti filter.
- Id-jeve daje aplikacija.
- `Quote` se čuva samo kada se pozove metoda repozitorijuma.
- Tekst ostaje neizmenjen, uključujući š, đ, č, ć, ž i ćirilicu, a vreme se vraća kao isti UTC trenutak.

Pri zameni implementacije kontroleri se ne menjaju, a u `Program.cs` se menjaju registracije repozitorijuma. Repozitorijum vraća entitete iz sačuvanih vrednosti preko `Quote.Restore(...)` i `AppUser.Restore(...)`. Probni podaci iz `DevDataSeeder` koriste samo interfejse, pa rade i posle zamene.

## Šta je čiji posao

| Uloga | Šta ovde nije urađeno | Šta dobija od backenda |
| --- | --- | --- |
| Administrator baze | Izbor baze, šema, SQL, migracije, indeksi, ORM mapiranja | Interfejse i spisak obaveza iznad, liste polja kao zahteve |
| Softver arhitekta | Sistemska arhitektura, klijenti, topologija, odluke između sistema | Ovaj predlog na pregled. Može da promeni strukturu, servisni sloj, prefiks `/api/v1` i izbor HS256 |
| DevOps | Dockerfile, CI/CD, deployment, produkcijske tajne, TLS | `dotnet publish`, `GET /health`, spisak konfiguracionih ključeva u README-u, odbijanje starta bez ključa |
| Frontend i UX/UI | Ekrani, klijentski kod, tokovi, tekstovi, čuvanje tokena | [API ugovor](02-api-ugovor-i-autentifikacija.md) i OpenAPI dokument u razvoju |
| Biznis analitičar | Konačan spisak funkcija i poslovna pravila | Pretpostavke i pitanja ispod |

## Pretpostavke

Ne postoji pisani zahtev za sledeće, pa je ovo pretpostavka dok biznis analitičar ne potvrdi:

- Svaki registrovani korisnik može da dodaje quotove, a menja ih i briše onaj ko ih je dodao ili admin.
- Svi mogu da čitaju quotove i kategorije bez prijave.
- Quote je javan odmah, bez odobravanja.
- Quote ima tačno jednu kategoriju, a četiri kategorije su fiksne.
- Autor je obavezan. Za nepoznatog autora klijent šalje vrednost kao što je "Nepoznat". Ograničenja su 500 znakova za tekst i 100 za autora.
- Tekst se čuva onako kako je unet, latinicom ili ćirilicom, bez preslovljavanja.
- Duplikati su dozvoljeni, a brisanje je trajno.
- Nalog ima samo email i lozinku (8–128 znakova), bez prikaznog imena, potvrde emaila, zaboravljene lozinke i brisanja naloga.
- Admin se pravi samo u razvojnom okruženju. Ne postoji ruta koja pravi admina ili menja ulogu.
- Nema dodatnih funkcija: omiljenih, nasumičnog quote-a, quote-a dana, pretrage, lajkova i komentara.

## Otvorena pitanja

**Biznis analitičar** (prvo pitanje može da promeni najviše koda):

1. Ko sme da dodaje quotove? Ako samo admini, otpadaju vlasništvo nad quotom i veći deo uloge `User`.
2. Da li quote mora da se odobri pre objavljivanja? Ako da, trebaju status i ruta za odobravanje.
3. Da li quote može da ima više kategorija? Ovo treba rešiti odmah, jer kasnija promena lomi ugovor.
4. Da li su četiri kategorije konačne ili admin treba da ih menja?
5. Da li je autor obavezan i da li su ograničenja dužine dobra?
6. Koje dodatne funkcije ulaze u obim? Svaka je nova ruta i ne lomi postojeće.
7. Da li quote prikazuje ko ga je dodao i da li korisniku treba prikazno ime? Obavezno ime kasnije menja registraciju.
8. Kakva su pravila za naloge: lozinka, potvrda emaila, zaboravljena lozinka, brisanje naloga?
9. Ko je admin i kako se postaje admin van razvojnog okruženja?

**Softver arhitekta:**

1. Da li su prihvatljivi jedan projekat, prefiks `/api/v1` i JWT koji izdaje backend, ili se planira spoljni servis za identitet?
2. Da li će neki drugi servis proveravati tokene? Ako hoće, HS256 treba zameniti asimetričnim algoritmom.
3. Da li će postojati klijent u browseru? Od toga zavisi CORS.
4. Da li se očekuje servisni sloj ili `Domain` u posebnoj biblioteci?

**Administrator baze:**

1. Da li interfejsi i nepromenljivi `Quote` odgovaraju izabranom alatu?
2. Da li su prihvatljivi UUID v7 koje generiše aplikacija i pravilo da poslednji upis pobeđuje na `UpdateAsync`?
3. Ko piše C# klase koje implementiraju interfejse nad bazom: administrator baze ili backend?

**DevOps:**

1. Da li se TLS završava ispred aplikacije? Od toga zavisi `UseHttpsRedirection`.
2. Ko obezbeđuje produkcijski ključ za potpisivanje i dozvoljene CORS adrese?
3. Gde se pre produkcije uvodi ograničenje broja pokušaja prijave: u aplikaciji ili u infrastrukturi ispred nje?

**Frontend:**

1. Koja je razvojna adresa klijenta za CORS?
2. Da li je prihvatljiva ponovna prijava posle 60 minuta i poseban poziv za prijavu posle registracije?
3. Da li se poruke grešaka iz API-ja prikazuju korisniku? Pretpostavka je da ne: klijent prikazuje svoj tekst na srpskom na osnovu status koda i ključa polja.

**Tim:**

1. Ko je zadužen za automatske testove? Oni nisu deo ova tri zadatka, pa je `Quotovi.Api.http` za sada ručni test.

## Poznata ograničenja

- **Podaci u memoriji:** gube se pri restartu i rade samo sa jednom instancom. Posle restarta stari token i dalje prolazi proveru dok ne istekne, pa `GET /auth/me` vraća 401, a `POST /quotes` i dalje uspeva sa `createdByUserId` korisnika koji više ne postoji. Ovo nestaje sa trajnim skladištem.
- **Token ne može da se opozove:** ukraden token važi do 60 minuta, a odjava samo briše token na klijentu.
- **Nema ograničenja broja pokušaja prijave:** moguće je pogađanje lozinke. Ovo mora da se reši pre stvarne produkcije.
- **Otkrivanje emaila:** 409 na registraciji otkriva da email postoji, a vreme odgovora na prijavu se razlikuje za nepoznat email. Prihvaćeno za ovaj obim.
- **Istovremene izmene:** `PUT` nema proveru konkurentnosti, pa poslednji upis pobeđuje. Paginacija po stranama može da preskoči ili ponovi quote ako se u međuvremenu doda novi.
- **Neobično formirani zahtevi:** `Content-Type: application/json; charset=` i `charset=utf-16` sa neispravnim bajtovima vraćaju 500 umesto 4xx. Isto važi za chunk čija veličina prelazi opseg. Zahtev se ipak odbija i podaci se ne menjaju, pa dodatni kod za ovo nije opravdan.
- **Bez automatskih testova:** regresije se vide samo ako neko ponovo pokrene `Quotovi.Api.http`.
- **Prikaz teksta:** API čuva i vraća običan tekst. Klijent mora da ga prikaže kao tekst, a nikad kao HTML.
