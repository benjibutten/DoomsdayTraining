# Doomsday Training — iOS Shortcuts Guide

Tre genvägar som låter dig öva Doomsday-algoritmen direkt från din iPhone.
Tanken är enkel: du får ett datum, räknar ut veckodagen i huvudet, och kollar sedan svaret.

---

## Förberedelse

Alla tre genvägar behöver veta adressen till ditt API och ditt sessions-ID.
Vi sätter upp detta som återanvändbara värden i varje genväg.

| Värde | Exempel |
|---|---|
| **Bas-URL** | `https://doomsdaytraining.bensoft.dev` |
| **Query-ID** | Valfri sträng, t.ex. `mitt-id` — detta är din sessionsnyckel |

> **Tips:** Använd samma Query-ID i alla tre genvägar så delar de session.

---

## Genväg 1 — "Ge mig ett datum"

Hämtar ett slumpmässigt datum kopplat till din session.
Anropar du den igen får du **samma** datum tills du rensar sessionen.

### Steg-för-steg

1. Öppna appen **Genvägar** (Shortcuts)
2. Tryck **+** för att skapa en ny genväg
3. Namnge den **"Ge mig ett datum"**

Lägg till följande åtgärder i ordning:

#### Åtgärd 1 — Text

```
https://doomsdaytraining.bensoft.dev/date?queryId=mitt-id
```

> Denna ruta skapar URL:en vi ska anropa.

#### Åtgärd 2 — Hämta innehåll från URL

```
Hämta innehåll från URL: [Text]
Metod: GET
```

> Sök efter **"Hämta innehåll från URL"** (eller "Get Contents of URL").
> Sätt inmatningen till den Text-åtgärd du skapade ovan.
> Se till att metoden är **GET** (detta är standard).

#### Åtgärd 3 — Visa varning

```
Visa varning: [Innehåll från URL]
```

> Sök efter **"Visa varning"** (eller "Show Alert").  
> Sätt innehållet till resultatet från föregående steg.  
> Du kommer se datumet i formatet `2021-12-10`.

### Så här ser flödet ut

```
┌─────────────────────────────────────────────┐
│  Text                                       │
│  https://doomsdaytraining.bensoft.dev       │
│  /date?queryId=mitt-id                      │
└──────────────────┬──────────────────────────┘
                   ▼
┌─────────────────────────────────────────────┐
│  Hämta innehåll från URL                    │
│  Metod: GET                                 │
└──────────────────┬──────────────────────────┘
                   ▼
┌─────────────────────────────────────────────┐
│  Visa varning                               │
│  "1987-04-15"                               │
└─────────────────────────────────────────────┘
```

---

## Genväg 2 — "Visa svaret"

Hämtar den korrekta veckodagen för datumet du fick i Genväg 1.
Kör denna **efter** att du räknat ut svaret i huvudet!

### Steg-för-steg

1. Skapa en ny genväg: **"Visa svaret"**

#### Åtgärd 1 — Text

```
https://doomsdaytraining.bensoft.dev/result?queryId=mitt-id
```

#### Åtgärd 2 — Hämta innehåll från URL

```
Hämta innehåll från URL: [Text]
Metod: GET
```

#### Åtgärd 3 — Visa varning

```
Visa varning: [Innehåll från URL]
```

> Svaret är veckodagen på svenska, t.ex. `Tisdag` eller `Fredag`.

### Så här ser flödet ut

```
┌─────────────────────────────────────────────┐
│  Text                                       │
│  https://doomsdaytraining.bensoft.dev       │
│  /result?queryId=mitt-id                    │
└──────────────────┬──────────────────────────┘
                   ▼
┌─────────────────────────────────────────────┐
│  Hämta innehåll från URL                    │
│  Metod: GET                                 │
└──────────────────┬──────────────────────────┘
                   ▼
┌─────────────────────────────────────────────┐
│  Visa varning                               │
│  "Fredag"                                   │
└─────────────────────────────────────────────┘
```

---

## Genväg 3 — "Nytt datum"

Rensar din pågående session så att nästa anrop till "Ge mig ett datum" ger ett helt nytt datum.

### Steg-för-steg

1. Skapa en ny genväg: **"Nytt datum"**

#### Åtgärd 1 — Text

```
https://doomsdaytraining.bensoft.dev/session/clear?queryId=mitt-id
```

#### Åtgärd 2 — Hämta innehåll från URL

```
Hämta innehåll från URL: [Text]
Metod: GET
```

> Precis som de andra genvägarna — metoden är **GET** (standard).

#### Åtgärd 3 — Visa varning

```
Visa varning: "Session rensad!"
```

> Här kan du skriva en egen text om du vill, eller visa svaret från API:t.

### Så här ser flödet ut

```
┌─────────────────────────────────────────────┐
│  Text                                       │
│  https://doomsdaytraining.bensoft.dev       │
│  /session/clear?queryId=mitt-id             │
└──────────────────┬──────────────────────────┘
                   ▼
┌─────────────────────────────────────────────┐
│  Hämta innehåll från URL                    │
│  Metod: GET                                 │
└──────────────────┬──────────────────────────┘
                   ▼
┌─────────────────────────────────────────────┐
│  Visa varning                               │
│  "Session rensad!"                          │
└─────────────────────────────────────────────┘
```

---

## Övningsflöde

Så här ser ett typiskt övningspass ut:

```
1.  Kör "Ge mig ett datum"        →  Du ser: 1987-04-15
2.  Räkna ut veckodagen i huvudet →  Du tänker: "Onsdag!"
3.  Kör "Visa svaret"             →  Du ser: Onsdag ✓
4.  Kör "Nytt datum"              →  Sessionen rensas
5.  Börja om från steg 1
```

---

## Bonustips

- **Lägg genvägarna på hemskärmen** — Tryck på `ⓘ`-ikonen på genvägen → "Lägg till på hemskärmen". Då får du tre appikonliknande knappar.
- **Byt Query-ID** om du vill ha separata sessioner på olika enheter.
- **Fungerar offline?** Nej, API:t kräver internetanslutning. Sessionerna lever i API:ts minne på rasp441.
