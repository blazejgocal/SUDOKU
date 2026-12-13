# Etap 11. Testy końcowe sudoku 4 × 4

Wszystkie 8974 plansze dały taki sam zbiór rozwiązań jak niezależny wzorzec.
Zgodność sprawdzono dwukrotnie, najpierw dla całego programu, a następnie dla
samej eliminacji Lagrange’a na danych wejściowych. Gdy program uruchomił ją
od razu, wystarczył jeden wynik do obu porównań.

| Wynik | Liczba plansz |
|---|---:|
| Brak rozwiązania | 290 |
| Dokładnie jedno rozwiązanie | 7203 |
| Wiele rozwiązań | 1481 |
| **Łącznie** | **8974** |

W zwykłym przebiegu podstawowa pętla rozpoznała wszystkie przypadki z jednym
rozwiązaniem i wszystkie sprzeczności w tej próbie. Pełna eliminacja była
potrzebna do policzenia rozwiązań dla 1481 plansz wieloznacznych.

## Jak sprawdzono wyniki

Test [FinalTests.cs](FinalTests.cs) tworzy 24 permutacje cyfr od 1 do 4.
Z 24⁴ zestawień czterech wierszy wybiera te, które spełniają reguły kolumn
i kwadratów. Tak powstaje wzorzec obejmujący wszystkie 288 pełnych plansz.
Ten fragment testu nie korzysta z klas solvera.

Dla każdej planszy wejściowej test wybiera ze wzorca wszystkie uzupełnienia
zgodne z podanymi cyframi. Porównuje je z wynikami programu, sprawdza
zachowanie wskazówek, poprawność wpisanych cyfr, zbiory kandydatów i postęp
w kolejnych iteracjach. Na końcu każde pole wspólne dla wszystkich rozwiązań
musi być wypełnione, a pozostałe pola muszą zachować dokładnie dopuszczalne cyfry.

Próba obejmuje wszystkie 288 pełnych plansz, wszystkie 4608 plansz z jednym
pustym polem, wybrane plansze z większą liczbą niewiadomych, pustą planszę
i układy sprzeczne bez lokalnych powtórzeń. Dla częściowych plansz zastosowano
próbkowanie z ziarnem 1104. Test nie obejmuje każdej możliwej planszy częściowej.

Osobno sprawdzono 259 błędnych danych wejściowych. Program odrzucił brak
tablicy, dwa błędne rozmiary, 32 wartości spoza zakresu i 224 przypadki
powtórzenia cyfry. Przeszły też wszystkie 1132 sprawdzenia z [AlgebraTests.cs](AlgebraTests.cs).

## Najdłuższy zaobserwowany przebieg

W zapisie wejściowym `0000200300000010` zera oznaczają puste pola.

| Krok | Puste pola | Kandydaci łącznie | Co się zmieniło |
|---|---:|---:|---|
| Początek | 13 | 32 | Dane wejściowe |
| 1 | 11 | 24 | Wpisano dwie cyfry |
| 2 | 10 | 21 | Wpisano jedną cyfrę |
| 3 | 8 | 17 | Wpisano dwie cyfry |
| 4 | 8 | 16 | Wykluczono jednego kandydata |
| 5 | 7 | 15 | Wpisano jedną cyfrę |

Pełna eliminacja wykazała trzy rozwiązania. Sześć wpisanych cyfr jest
wspólnych dla wszystkich trzech. Pozostałe siedem pól zachowało swoje symbole.

## Powtórzenie testów

Polecenia należy uruchomić w katalogu głównym projektu. Użyto .NET SDK 10.0.402.

```powershell
dotnet build Sudoku.slnx -c Release
dotnet run --file Tests/AlgebraTests.cs
dotnet run --file Tests/FinalTests.cs -c Release
```

Kompilacja Release zakończyła się bez błędów i ostrzeżeń. Przy uruchamianiu
testów NuGet zgłosił NU1900, ponieważ nie mógł pobrać informacji o podatnościach
pakietów. Oba zestawy testów zakończyły się kodem 0.

Sprawdzono też zwykłe uruchomienie, `--demo` i `--steps`, każdy tryb bez
opcji dodatkowych oraz z `--details`. Domyślna plansza ma dwa rozwiązania.
Przykłady `--demo` i `--steps` mają po jednym i wymagają odpowiednio jednego
i dwóch kroków.
