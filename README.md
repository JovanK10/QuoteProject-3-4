# Quotovi API

Backend aplikacije za quotove, u C# (ASP.NET Core 10).

- [Predlog serverske arhitekture i domena](docs/01-serverska-arhitektura-i-domen.md)
- [API ugovor i autentifikacija](docs/02-api-ugovor-i-autentifikacija.md)

Podaci su za sada u memoriji i gube se pri restartu. Baza se uključuje preko interfejsa u `Quotovi.Api/Persistence`.

## Pokretanje

Potreban je [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Komande se pokreću iz foldera u kome je `Quotovi.slnx`.

**Samo prvi put na svakom računaru**, u PowerShell-u:

```powershell
$b = New-Object byte[] 32
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b)
dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String($b)) --project Quotovi.Api
dotnet user-secrets set "Seed:AdminPassword" "izmisli-svoju-lozinku" --project Quotovi.Api
```

Tajne se čuvaju van repozitorijuma i svaki član tima ima svoje.

**Pokretanje:**

```powershell
dotnet run --project Quotovi.Api
```

API radi na `http://localhost:5229`. Provera: `http://localhost:5229/api/v1/categories`.

Upozorenje `Failed to determine the https port for redirect` je očekivano kada se aplikacija pokrene preko HTTP profila.

Pri svakom pokretanju u razvojnom okruženju pravi se admin nalog `admin@quotovi.local` i po dva probna quote-a u svakoj kategoriji. Admin lozinku možeš da pročitaš ovako:

```powershell
dotnet user-secrets list --project Quotovi.Api
```

## Testiranje ruta

`Quotovi.Api/Quotovi.Api.http` sadrži sve rute sa očekivanim odgovorima, redom. Fajl se otvara u Visual Studio-u, Rider-u ili VS Code-u sa ekstenzijom REST Client. Pre pokretanja upiši admin lozinku u `@adminPassword`, ali je nemoj sačuvati u repozitorijumu.

## Struktura

```text
Quotovi.Api/
  Controllers/    rute
  Contracts/      oblik zahteva i odgovora, validacija
  Domain/         Quote, AppUser, kategorije i njihova pravila
  Auth/           JWT
  Persistence/    interfejsi prema skladištu
    InMemory/     privremeno skladište i probni podaci za razvoj
```

## Konfiguracija

| Ključ | Gde stoji | Značenje |
| --- | --- | --- |
| `Jwt:SigningKey` | User secrets ili promenljiva okruženja | Ključ za potpis, najmanje 32 bajta. Bez njega aplikacija ne startuje |
| `Jwt:Issuer`, `Jwt:Audience` | `appsettings.json` | Izdavalac i publika tokena |
| `Jwt:AccessTokenMinutes` | `appsettings.json` | Trajanje tokena |
| `Cors:AllowedOrigins` | `appsettings.json` | Adrese klijenata iz browsera. Podrazumevano nijedna |
| `Seed:AdminEmail` | `appsettings.Development.json` | Email razvojnog admina |
| `Seed:AdminPassword` | User secrets | Lozinka razvojnog admina, do 128 znakova jer prijava ne prima dužu. Bez nje se probni podaci ne prave |

Van razvojnog okruženja ključevi se zadaju promenljivama okruženja, sa `__` umesto `:`, na primer `Jwt__SigningKey` ili `Cors__AllowedOrigins__0`.
