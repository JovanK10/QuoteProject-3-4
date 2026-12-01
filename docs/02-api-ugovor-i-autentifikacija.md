# API ugovor i autentifikacija

Ovaj dokument je merodavan ugovor između backenda i klijenata. Domen i pretpostavke su u [predlogu arhitekture](01-serverska-arhitektura-i-domen.md).

## Konvencije

- **Osnovna putanja:** `/api/v1`, osim `/health` i `/openapi/v1.json`.
- **Razvojna adresa:** `http://localhost:5229`.
- **Format:** JSON, camelCase, UTF-8.
- **Id-jevi:** UUID kao string.
- **Vreme:** ISO 8601 u UTC-u, na primer `2026-11-01T21:28:58.2830104+00:00`. Broj decimala nije fiksan, pa klijent vreme treba da parsira, a ne da ga poredi kao tekst.
- **Prazne opcione vrednosti:** eksplicitan `null`.
- **Javna ruta:** token nije potreban. Neispravan ili istekao token na javnoj ruti se ignoriše.
- **Zaštićena ruta:** zahteva zaglavlje `Authorization: Bearer <accessToken>`.
- **Redosled provera na zaštićenim rutama:** 401, zatim 400, zatim 404, zatim 403. Izuzetak je id koji nije UUID: ruta se tada ne poklapa, pa odgovor odmah bude 404.

## Pregled ruta

| # | Metoda i putanja | Pristup | Uspeh | Greške |
| --- | --- | --- | --- | --- |
| 1 | `GET /health` | Javno | 200 | |
| 2 | `POST /api/v1/auth/register` | Javno | 201 | 400, 409 |
| 3 | `POST /api/v1/auth/login` | Javno | 200 | 400, 401 |
| 4 | `GET /api/v1/auth/me` | Bilo koja uloga | 200 | 401 |
| 5 | `GET /api/v1/categories` | Javno | 200 | |
| 6 | `GET /api/v1/quotes` | Javno | 200 | 400 |
| 7 | `GET /api/v1/quotes/{id}` | Javno | 200 | 404 |
| 8 | `POST /api/v1/quotes` | Bilo koja uloga | 201 | 400, 401 |
| 9 | `PUT /api/v1/quotes/{id}` | Autor unosa ili admin | 200 | 400, 401, 403, 404 |
| 10 | `DELETE /api/v1/quotes/{id}` | Autor unosa ili admin | 204 | 401, 403, 404 |

Svaka ruta može da vrati i 500. Rute sa telom vraćaju 415 ako sadržaj nije JSON, a pogrešna metoda vraća 405.

## Oblici podataka

**UserResponse**

```json
{ "id": "uuid", "email": "ana@example.com", "role": "User" }
```

`role` je `User` ili `Admin`.

**AuthResponse**

```json
{
  "accessToken": "<jwt>",
  "tokenType": "Bearer",
  "expiresAt": "2026-11-01T22:28:58.2830104+00:00",
  "user": { "id": "uuid", "email": "ana@example.com", "role": "User" }
}
```

**CategoryResponse**

```json
{ "slug": "zivot", "name": "Život" }
```

**QuoteRequest** (isto telo za `POST` i `PUT`)

```json
{ "text": "Tekst", "author": "Ime Autora", "category": "zivot" }
```

| Polje | Pravilo |
| --- | --- |
| `text` | Obavezno, do 500 znakova, bar jedan vidljiv znak, bez NUL znaka. Razmaci sa krajeva se uklanjaju pri čuvanju |
| `author` | Obavezno, do 100 znakova, bar jedan vidljiv znak, bez NUL znaka. Razmaci sa krajeva se uklanjaju pri čuvanju |
| `category` | Obavezno, tačno `ljubav`, `zivot`, `sport` ili `vera`, malim slovima i bez dijakritika |

Ograničenje dužine se računa pre uklanjanja razmaka, u UTF-16 jedinicama, pa se emoji obično računa kao dva znaka.

**QuoteResponse**

```json
{
  "id": "uuid",
  "text": "Tekst",
  "author": "Ime Autora",
  "category": "zivot",
  "categoryName": "Život",
  "createdByUserId": "uuid",
  "createdAt": "2026-11-01T21:28:58.2830104+00:00",
  "updatedAt": null
}
```

**PagedResponse**

```json
{ "items": [ "QuoteResponse..." ], "page": 1, "pageSize": 20, "totalCount": 42 }
```

## Rute

### 1. `GET /health`

Vraća `200` i tekst `Healthy` (`text/plain`).

### 2. `POST /api/v1/auth/register`

```json
{ "email": "ana@example.com", "password": "lozinka123" }
```

| Polje | Pravilo |
| --- | --- |
| `email` | Obavezan, do 254 znaka. Tačno jedan `@`, tačka u domenu, bez razmaka, kontrolnih i nevidljivih znakova |
| `password` | Obavezna, 8–128 znakova. Lozinka samo od razmaka računa se kao da nedostaje |

- `201`: `UserResponse`, sa `Location` na `/api/v1/auth/me`. Token se ne vraća: klijent zatim poziva prijavu, pa se tokeni izdaju samo na jednom mestu.
- `400`: validacija.
- `409`: email je već registrovan, bez obzira na velika i mala slova.

Polje `role` u telu zahteva se ignoriše. Nova registracija je uvek `User`.

### 3. `POST /api/v1/auth/login`

```json
{ "email": "ana@example.com", "password": "lozinka123" }
```

Oba polja su obavezna. Email može da ima do 254 znaka, a lozinka do 128. Pravilo o minimalnoj dužini se ovde ne proverava, pa je kratka pogrešna lozinka `401`, a ne `400`. Lozinka samo od razmaka računa se kao da nedostaje i daje `400`.

- `200`: `AuthResponse`.
- `400`: validacija.
- `401`: pogrešan email ili lozinka. Odgovor je isti u oba slučaja, osim polja `traceId`.

### 4. `GET /api/v1/auth/me`

- `200`: `UserResponse`.
- `401`: token nedostaje, neispravan je ili je istekao, ili korisnik više ne postoji. Dok su podaci u memoriji, ovo je normalno posle restarta servera: klijent se samo ponovo prijavi.

### 5. `GET /api/v1/categories`

`200`:

```json
[
  { "slug": "ljubav", "name": "Ljubav" },
  { "slug": "zivot", "name": "Život" },
  { "slug": "sport", "name": "Sport" },
  { "slug": "vera", "name": "Vera" }
]
```

### 6. `GET /api/v1/quotes?category=zivot&page=1&pageSize=20`

| Parametar | Podrazumevano | Pravilo |
| --- | --- | --- |
| `category` | bez filtera | `ljubav`, `zivot`, `sport` ili `vera` |
| `page` | 1 | 1–100000 |
| `pageSize` | 20 | 1–100 |

- `200`: `PagedResponse`, najnoviji prvi. Strana iza kraja vraća `200` sa praznim `items` i stvarnim `totalCount`.
- `400`: neispravna vrednost. Vrednost van opsega se ne ispravlja sama.

Prazan `category`, ili `category` samo od razmaka, znači da nema filtera. Ako se parametar ponovi, koristi se prva vrednost.

### 7. `GET /api/v1/quotes/{id}`

- `200`: `QuoteResponse`.
- `404`: ne postoji, ili id nije UUID.

### 8. `POST /api/v1/quotes`

Telo: `QuoteRequest`.

- `201`: `QuoteResponse`, sa `Location` na `/api/v1/quotes/{id}`.
- `400`: validacija.
- `401`: nema važećeg tokena.

`createdByUserId` uvek dolazi iz tokena. Polja poput `id`, `createdAt` i `createdByUserId` u telu zahteva se ignorišu.

### 9. `PUT /api/v1/quotes/{id}`

Telo: `QuoteRequest`. Zamenjuju se sva tri polja koja mogu da se menjaju.

- `200`: `QuoteResponse`, sa popunjenim `updatedAt`.
- `400`: validacija.
- `401`: nema važećeg tokena.
- `403`: korisnik nije dodao taj quote i nije admin. Koristi se 403, a ne 404, jer su quotovi javni, pa skrivanje njihovog postojanja ništa ne štiti.
- `404`: ne postoji.

### 10. `DELETE /api/v1/quotes/{id}`

- `204`: obrisano, bez tela.
- `401`, `403`, `404`: isto kao kod `PUT`.

## Greške

Sve greške 4xx i 5xx koriste Problem Details (RFC 9457), sa tipom sadržaja `application/problem+json`. Klijent treba da pošalje `Accept: application/json` ili `*/*`, ili da izostavi zaglavlje.

**Validacija (400):**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "text": ["The Text field is required."],
    "category": ["Category must be one of: ljubav, zivot, sport, vera."]
  },
  "traceId": "00-..."
}
```

**Ostale greške (primer 409):**

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Email already registered",
  "status": 409,
  "traceId": "00-..."
}
```

Klijent odlučuje na osnovu status koda i ključeva u `errors`, jer svaki status na jednoj ruti ima jedno značenje. Poruke su na engleskom i namenjene su programerima. Klijent korisniku prikazuje svoj tekst.

Ključevi u `errors` su camelCase nazivi polja, uz ove izuzetke:

| Situacija | Ključ |
| --- | --- |
| Neispravan JSON ili pogrešan tip polja | JSON putanja, na primer `$` ili `$.email` |
| Prazno telo zahteva | Prazan string `""` |

Jedno polje može da ima više poruka. Na primer, izostavljena `password` na registraciji daje dve poruke pod istim ključem.

## Autentifikacija

### Tok

1. Klijent poziva `POST /auth/register`.
2. Klijent poziva `POST /auth/login` i dobija `accessToken`.
3. Klijent šalje `Authorization: Bearer <accessToken>` na zaštićene rute.
4. Posle isteka API vraća `401`, a klijent se ponovo prijavi.

Odjava je samo brisanje tokena na klijentu. Način čuvanja tokena je odluka frontenda.

### Token

| Stavka | Vrednost |
| --- | --- |
| Vrsta | JWT potpisan algoritmom HS256 |
| Trajanje | 60 minuta (`Jwt:AccessTokenMinutes`), bez refresh tokena |
| Claim-ovi | `sub` (id korisnika), `role`, `iss`, `aud`, `exp`, uz `iat` i `nbf` koje handler dodaje sam |
| Provera | Potpis, algoritam, izdavalac, publika, rok važenja, bez tolerancije na razliku u vremenu |

Email namerno nije u tokenu, jer sadržaj JWT-a može da pročita svako ko ima token. Tolerancija na razliku u vremenu nije potrebna, jer isti proces izdaje i proverava token.

### Lozinke

Koristi se ugrađeni `PasswordHasher<AppUser>` (PBKDF2 sa solju, parametri su deo heša). Lozinke se nikad ne čuvaju u izvornom obliku i ne vraćaju se u odgovorima.

### Uloge i dozvole

| Akcija | Anonimno | User | Admin |
| --- | --- | --- | --- |
| Čitanje kategorija i quotova | Da | Da | Da |
| Registracija i prijava | Da | Da | Da |
| `GET /auth/me` | Ne | Da | Da |
| Dodavanje quote-a | Ne | Da | Da |
| Izmena i brisanje svog quote-a | Ne | Da | Da |
| Izmena i brisanje tuđeg quote-a | Ne | Ne | Da |

Podrazumevano je sve zatvoreno: `MapControllers().RequireAuthorization()` štiti svaku akciju, a javne akcije to eksplicitno otvaraju sa `[AllowAnonymous]`. Zaboravljen atribut zato zaključava rutu, umesto da je ostavi otvorenu.

Tačno pet akcija je javno: registracija, prijava, lista kategorija, lista quotova i quote po id-ju. `/health` i `/openapi/v1.json` nisu kontroleri, pa ovo pravilo za njih ne važi.

### Tajne

`Jwt:SigningKey` i `Seed:AdminPassword` nisu u repozitorijumu. U razvoju su u .NET user secrets, što nije šifrovano i služi samo za razvoj. Bez ključa, ili sa ključem kraćim od 32 bajta, aplikacija odbija da se pokrene. Ne postoji podrazumevani ključ.

### CORS

Dozvoljene adrese se čitaju iz `Cors:AllowedOrigins`. Podrazumevano je prazna lista, pa pristup iz browsera sa druge adrese nije dozvoljen. Vrednost `*` ne treba podešavati: aplikacija je ne odbija, a ona dozvoljava pristup sa svih adresa. Kolačići se ne koriste, pa ovaj dizajn nema CSRF površinu.

## Šta namerno nije ovde

| Funkcija | Razlog |
| --- | --- |
| Omiljeni, nasumičan quote, quote dana, pretraga, lajkovi, komentari | Čekaju odluku biznis analitičara. Svaka je nova ruta i ne lomi ovaj ugovor |
| Refresh tokeni, opoziv tokena, odjava na serveru | Van obima osnovnih ruta |
| Ograničenje broja pokušaja prijave, potvrda emaila, zaboravljena lozinka | Čekaju odluku. Ograničenje pokušaja je obavezno pre stvarne produkcije |
| Ruta za pravljenje admina ili promenu uloge | Admin se pravi samo u razvojnom okruženju |

## OpenAPI

U razvojnom okruženju je dostupan na `GET /openapi/v1.json`, a van razvoja ne postoji. Generisani dokument ne opisuje Bearer šemu, pa je ovaj dokument merodavan.
