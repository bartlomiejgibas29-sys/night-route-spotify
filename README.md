# Night Route — projekt w przygotowaniu

Tapeta internetowa Wallpaper Engine wyświetla informacje o aktualnych mediach. Oddzielny moduł Windows pozwala wysyłać polecenia do sesji Spotify przy użyciu lokalnego połączenia.

**Stan:** projekt testowy; wydanie do pobrania nie zostało jeszcze opublikowane. Pełne działanie sterowania z Wallpaper Engine wymaga weryfikacji.

## Kompilowanie modułu

Na Windows z .NET 8 SDK:

```powershell
dotnet publish bridge/Bridge.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist
```

Po uruchomieniu modułu należy wprowadzić wyświetlony kod w polu „Kod modulu” ustawień tapety. Kod jest przechowywany lokalnie w katalogu użytkownika i nie należy go nikomu udostępniać. Moduł nie wymaga hasła do Spotify. Zamknięcie okna modułu wyłącza sterowanie.

Tapeta korzysta z integracji multimediów Wallpaper Engine oraz aktywnej sesji Spotify dla Windows. Dostępność funkcji zależy od tego, jakie polecenia obsługuje sesja Spotify. Tapeta nie instaluje ani nie uruchamia modułu automatycznie.

