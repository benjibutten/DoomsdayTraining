# DoomsdayTraining

- https://doomsdaytraining.bensoft.dev körs på rasp441, port 5006. Se README för drift.
- Kör `dotnet test -c Release` och bygg API och webb tillsammans med `./publish-pi.ps1`.
- Bevara iOS-genvägarnas API. Testa `/date`, `/result` och `/session/clear` med samma `queryId`.
