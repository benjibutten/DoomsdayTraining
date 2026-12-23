# DoomsdayTraining

Öva på att räkna ut veckodagar med domedagsalgoritmen. Beräkningarna finns i `src/DoomsdayTraining.Domain`. Blazor-appen ligger i `src/DoomsdayTraining.Web` och API:t för genvägar i `src/DoomsdayTraining.Api`.

## Träna i appen

Öppna [appen](https://doomsdaytraining.bensoft.dev) och välj **Installera appen** eller lägg till den på hemskärmen i Safari. Öppna den installerade appen med nät första gången för att hämta offlinefilerna. Stäng alla öppna fönster med appen och öppna igen om en äldre version ligger kvar efter en uppdatering.

Med symbolen uppe till höger väljer du ljust eller mörkt läge. Appen följer enhetens tema tills du väljer ett eget.

**Min träning** innehåller nio korta lektioner. Efter lektionen **Datum i år** klarar du alla datum under innevarande år, innan du lär dig sekel och årsberäkning. Svar med ledtråd och missade frågor kommer tillbaka. Räknefrågorna får nya tal från och med andra gången, så att du övar metoden och inte minns svaret. När du svarar rätt utan hjälp återkommer frågan efter 1, 3, 7, 14 och därefter 30 dagar. Kursens framsteg finns lokalt i den aktuella webbläsaren eller installationen.

Under **Historik** kan du välja att aktivera SQLite-historik. Aktivera den i den installation där du tänker öva. Alla sex fria övningar och lektionerna sparar då ett försök per svar. Efter ett fel i Flashcards kan du svara på var det gick snett. Då sparas även det momentet, så att förslaget pekar på rätt lektion. Sidan visar de senaste 200 svaren. Vid minst två fel eller svar med stöd bland de senaste fem i ett moment föreslår appen mer träning. Efter två rätt utan stöd i följd försvinner förslaget för momentet. Försök utan uppkoppling köas lokalt och skickas när uppkopplingen återkommer, vid nästa svar, appstart eller besök på historiksidan med nät.

### Historik och drift

API:t använder `$STATE_DIRECTORY/learning.db` från systemd på rasp441. Vid lokal körning används `App_Data/learning.db` under API-projektet. Håll databasen utanför både webbrot och katalogen som byts vid publicering.

Tabellen `attempts` innehåller profilen, ett unikt försöks-id, tidpunkt i Unix-millisekunder, moment, övning, rätt eller fel, stöd, kursfrågans id och eventuell svarstid i sekunder. Se `src/DoomsdayTraining.Domain/Study/TrainingHistory.cs` för numreringen. Vid en begärd uppföljning kan användaren lämna träningskoden från **Historik**. Koden är de första tolv tecknen i fältet `profile`. Avgränsa analysen till den profilen. Dela aldrig webbläsarens åtkomstnyckel.

Anrop till `/api/history` använder en slumpmässig nyckel per installation i Authorization-headern. GET hämtar historik, POST sparar högst 50 svar åt gången och DELETE raderar installationens historik. Radera via appen innan du tar bort lokal lagring om du vill få bort svaren på servern.

## Lokal utveckling

Kör `dotnet run --project src/DoomsdayTraining.Web` för webbappen. Starta `dotnet run --project src/DoomsdayTraining.Api` i en separat terminal för att prova genvägarna. Använd respektive lokal adress som visas i terminalen.

## Drift på Raspberry Pi

[DoomsdayTraining](https://doomsdaytraining.bensoft.dev) körs på `rasp441`. Samma ASP.NET Core-process serverar både API och Blazor WebAssembly från `wwwroot`. Cloudflare-tunneln `bensoft-doomsdaytraining.service` pekar på `127.0.0.1:5006`. Apptjänsten heter `doomsdaytraining.service` och kör `/opt/doomsdaytraining/DoomsdayTraining.Api`.

### Bygg ett paket

Använd PowerShell 7 och .NET 10 SDK från repots rot.

```powershell
dotnet test ./DoomsdayTraining.slnx -c Release
./publish-pi.ps1
```

Skriptet bygger API:t för Linux ARM64 med medföljande .NET-runtime och lägger webbbyggets `wwwroot` i samma paket. Varje körning får en egen katalog under `publish/`. Skriptet skriver ut sökvägen till den färdiga appen. En push till GitHub uppdaterar inte servern.

### Uppdatera en befintlig installation

1. Överför **innehållet i appmappen** till en ny katalog bredvid `/opt/doomsdaytraining`. Kontrollera att `DoomsdayTraining.Api` är körbar och att `wwwroot/index.html` finns.
2. Stoppa bara `doomsdaytraining.service`. Spara den gamla katalogen för återgång, byt in den nya som `/opt/doomsdaytraining` och starta tjänsten.
3. Kontrollera `systemctl is-active doomsdaytraining bensoft-doomsdaytraining` och kör `./test-pwa.ps1` för att kontrollera offlinefilerna och iOS-genvägarna över HTTPS. Vid fel, återställ den gamla appkatalogen och starta om apptjänsten.

Behåll port, systemd-konfiguration och tunnel. Se `RaspSetup/BENSOFT.md` för tunneldrift. En vanlig uppdatering kräver ingen ny DNS-post.

Sessionerna ligger i minnet och försvinner vid omstart. Prova `/date`, `/result` och `/session/clear` i den ordningen med samma unika `queryId`. Se [guiden för iOS-genvägar](docs/ios-shortcuts-guide.md).
