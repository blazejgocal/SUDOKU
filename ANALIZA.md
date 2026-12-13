# Czy interpolacja Newtona pomaga rozwiązać sudoku?

**Etap 12 · Wyniki eksperymentu dla plansz 4 × 4**

Program rozwiązuje sudoku algebraicznie i potrafi policzyć wszystkie uzupełnienia.
Pierwotna hipoteza, że porównanie dwóch wielomianów w miejscu przecięcia wyznaczy
brakującą cyfrę, okazała się fałszywa. Każdy z nich odtwarza tę samą niewiadomą.
O tym, jakie cyfry można wpisać, decydują reguły sudoku i ich wspólne konsekwencje.

| Co zmieniliśmy w doświadczeniu | Wynik |
|---|---|
| W teście kontrolnym pobraliśmy wartości bezpośrednio z pól zamiast z wielomianów Newtona | 430 752 identyczne równania, 0 różnic |
| Do reguł wierszy i kolumn dodaliśmy kwadraty 2 × 2 | Na domyślnej planszy pozostały 2 z 4 uzupełnień |
| Powtórzyliśmy porównanie dla pustej planszy | Pozostało 288 z 576 uzupełnień |

## 1. Skąd biorą się dwa rozwiązania?

```text
1  a | b  4
c  4 | 1  d
-----+-----
e  1 | 4  f
4  g | h  1
```

W polu (1, 2) program oblicza `P₁(2) = a` i `Q₂(1) = a`. Dopiero gdy
wymagamy, żeby pierwszy wiersz zawierał każdą cyfrę od 1 do 4, otrzymujemy
warunek na dwie niewiadome. Po usunięciu znanych czynników mamy

```text
(t − a)(t − b) = (t − 2)(t − 3) = t² − 5t + 6
a + b = 5
ab = 6
```

Zatem w polach a i b stoją 2 i 3 w jednej z dwóch kolejności. Same wiersze
i kolumny pozwalają niezależnie wybrać a oraz c. Obie litery mają po dwie
możliwości, co daje cztery uzupełnienia. Lewy górny kwadrat narzuca
`a + c = 5`, więc po wyborze a wartość c jest już ustalona.

Eliminacja równań sum w [AlgebraicAnalysis.cs](AlgebraicAnalysis.cs) daje
następujący opis wszystkich pozostałych pól.

```text
a = d = e = h
b = c = f = g = 5 − h
h ∈ {2, 3}
```

Dla obu wartości h spełnionych jest wszystkich 48 równań. Każda z ośmiu liter
zmienia wartość między wariantami, dlatego na tej planszy program pozostawia
wszystkie puste pola. Na innej badanej planszy, `0000301020000320`, istnieją
trzy rozwiązania i cztery z jedenastu początkowych niewiadomych mają tę samą
wartość we wszystkich trzech. Program wpisuje właśnie te cztery cyfry.

## 2. Co dokładnie sprawdził test kontrolny?

[BoardInterpolation.cs](BoardInterpolation.cs) tworzy osiem wielomianów.
[RegionConstraints.cs](RegionConstraints.cs) pobiera wartości węzłowe
z tych wielomianów i tworzy po cztery równania dla każdego z 12 obszarów.
Interpolacja uczestniczy więc w rzeczywistych obliczeniach programu.

W [teście kontrolnym](Tests/FinalTests.cs) zbudowaliśmy drugi zestaw równań,
korzystając bezpośrednio z pól. Dla każdej z 8974 plansz porównaliśmy
na wejściu zarówno wartości pól, jak i różnice lewej i prawej strony równań.
We wszystkich 8974 × 48 porównaniach po odjęciu wyrażeń otrzymaliśmy dokładnie
zero, również dla pól symbolicznych. Program produkcyjny zachował interpolację.

**Dlaczego ten wynik jest ogólny?** Cztery wartości w czterech różnych
punktach wyznaczają jeden wielomian stopnia co najwyżej 3. Z jego wartości
w tych punktach można odzyskać cały wiersz. Przejście do współczynników
Newtona jest odwracalną zmianą zapisu. Działa także dla symboli, ponieważ
wzór wykorzystuje liniowe kombinacje wartości z wymiernymi współczynnikami.

Każda wartość poza węzłami też jest już ustalona przez cztery pola.
Dodatkowe zrównanie wiersza z kolumną poza ich przecięciem wymagałoby
odrębnego uzasadnienia. Na poprawnej planszy `1234341221434321` program
oblicza `P₁(0) = 0` i `Q₁(0) = −10`. Warunek ich równości usunąłby więc
poprawne rozwiązanie.

## 3. Które operacje pomagają wyznaczać cyfry?

| Operacja | Co wnosi |
|---|---|
| Interpolacja Newtona i porównanie przecięć | Odtwarza pola i wykrywa niespójny odczyt wiersza, kolumny lub planszy. |
| Porównanie współczynników iloczynów `(t − x)` | Zapisuje warunek, że w obszarze każda cyfra występuje dokładnie raz. |
| [Usuwanie znanych czynników](ReducedRegion.cs) | Zmniejsza stopień równania i pozwala odczytać brakujące cyfry jako jego pierwiastki. |
| Eliminacja Gaussa, podstawienia i przecięcie zbiorów kandydatów | Łączą warunki różnych obszarów. Ujawniają zależności, wymuszenia i sprzeczności. |
| [Propagacja pierwiastków](SolverState.cs) | Wykrywa, że wymagana cyfra ma tylko jedno dostępne pole albo nie ma żadnego. |
| [Mnożenie wskaźników Lagrange’a](LagrangeElimination.cs) | Pozostawia zgodne warianty całej planszy. Pozwala je policzyć i odczytać wspólne wartości. |

Wielomian Newtona opisuje **pozycję** cyfry. Wielomian z czynnikami
`(t − x)` opisuje **zbiór cyfr z ich krotnościami**. Ten drugi zapis
ułatwia eliminację, bo znane cyfry można usunąć przez dzielenie.
Same przekształcenia algebraiczne ujawniają konsekwencje przyjętych reguł.

### Dlaczego wynik pełnej eliminacji można policzyć?

Na dziedzinie od 1 do 4 wskaźnik `L₂(a)` wynosi 1 dla `a = 2` i 0 dla
każdej innej dozwolonej cyfry. Dla pierwszego wiersza z przykładu
otrzymujemy dwa niezerowe składniki.

```text
(L₂(a) + L₂(b)) · (L₃(a) + L₃(b))
= L₂(a)L₃(b) + L₂(b)L₃(a)
```

Składniki przypisujące temu samemu polu dwie różne cyfry znikają.
W ogólnym przypadku w obszarze jest tyle brakujących cyfr, ile pustych pól.
Każda cyfra musi trafić do innego pola, więc każdej poprawnej permutacji
odpowiada dokładnie jeden składnik. Przy mnożeniu obszarów pełna plansza
jednoznacznie ustala swoją permutację w każdym z nich. Dzięki temu liczba
końcowych składników jest liczbą rozwiązań.

Te reguły mnożenia obowiązują dla funkcji na dozwolonej dziedzinie cyfr.
Program zapisuje składniki jako przypisania liter do liczb i łączy zgodne
przypisania. Unika klasycznego backtrackingu, ale **nadal jawnie tworzy
warianty**. Dla pustej planszy 4 × 4 największy zaobserwowany iloczyn
pośredni zawierał 768 składników, a końcowy 288.

## 4. Dodatkowe własności wielomianów

**Suma wielomianów jest stała także poza planszą.** Dla poprawnego sudoku
zachodzi dla każdego x

```text
P₁(x) + P₂(x) + P₃(x) + P₄(x) = 10
Q₁(x) + Q₂(x) + Q₃(x) + Q₄(x) = 10
```

W pierwszym równaniu dla x od 1 do 4 dostajemy sumy kolejnych kolumn.
Po odjęciu 10 mamy wielomian stopnia co najwyżej 3 z czterema różnymi zerami.
Musi być identycznie zerowy. Druga równość wynika tak samo z sum wierszy.
Test symboliczny potwierdził obie tożsamości na wszystkich 288 pełnych planszach.

Można więc wyznaczyć cały czwarty wielomian z trzech pozostałych,
np. `P₄(x) = 10 − P₁(x) − P₂(x) − P₃(x)`. To przydatny test zgodności.
Zawiera dokładnie tę informację, którą wcześniej dały cztery sumy kolumn.

**Żaden poprawny wiersz 4 × 4 nie daje wielomianu dokładnie kwadratowego.**
Spośród 24 permutacji dwie dają prostą, a 22 wielomian trzeciego stopnia.
Dla cyfr a, b, c, d zniknięcie trzeciej różnicy wymaga `d − a = 3(c − b)`.
Skrajne cyfry muszą więc różnić się o 3, a środkowe o 1 w tym samym kierunku.
Pozostają wyłącznie `1234` i `4321`. Ten sam argument działa dla kolumn.

**Wersja 4 × 4 ma szczególny skrót.** Spośród 256 uporządkowanych czwórek
cyfr 1–4 dokładnie 44 mają sumę 10. Po dodaniu warunku iloczynu 24 zostają
dokładnie 24 permutacje. To działa przy jawnie ograniczonej dziedzinie.
Zachowaliśmy cztery równania, bo dają pełny wielomian potrzebny do dzielenia
przez znane czynniki.

## 5. Co zmieniłoby się w sudoku 9 × 9?

| Wielkość | 4 × 4 | 9 × 9 |
|---|---:|---:|
| Wielomiany Newtona | 8 | 18 |
| Maksymalny stopień | 3 | 8 |
| Obszary | 12 | 27 |
| Równania przy porównaniu wszystkich współczynników | 48 | 243 |
| Permutacje jednego pustego wiersza | 24 | 362 880 |

Wzór Newtona i dzielenie przez znane czynniki dają się uogólnić.
Suma i iloczyn już nie wystarczą. Ciąg `1, 2, 4, 4, 4, 5, 7, 9, 9`
ma sumę 45 i iloczyn 362 880. Zastąpienie trójki `3, 6, 8` przez
`4, 4, 9` zachowuje zarówno sumę 17, jak i iloczyn 144.

**Główną barierą jest przechowywanie wariantów.** Pusta plansza 9 × 9
ma 6 670 903 752 021 072 936 960 uzupełnień, jak wyliczyli
[Bertram Felgenhauer i Frazer Jarvis](https://www.afjarvis.org.uk/sudoku/bertram.html).
Obecna metoda tworzyłaby osobny składnik dla każdego z nich. Sama zmiana
rozmiaru tablicy ani użycie większego licznika nie rozwiąże tego problemu.

W dalszym eksperymencie warto zachować Newtona, wprowadzić identyfikatory
dla 81 pól zamiast pojedynczych liter i generować współczynniki w pętli.
Pełną eliminację należałoby przeprojektować tak, aby łączyć częściowe wyniki
i sumować ich liczności po usunięciu zmiennych, które nie występują już
w pozostałych ograniczeniach. Do ustalania wartości wspólnych potrzebne byłyby
też liczności dla poszczególnych cyfr w każdym polu. Wydajność takiego
wariantu wymaga osobnego eksperymentu. Wersja 9 × 9 nie została zaimplementowana.

## 6. Zakres wniosków i odtworzenie wyników

Zbadano wszystkie pełne plansze 4 × 4 i próbę plansz częściowych.
[Raport z testów](Tests/README.md) opisuje dobór danych. Nie mierzono
przewagi czasowej nad innymi algorytmami. Algebraiczne modele sudoku były
już opisywane, m.in. w rozdziale [Sudoku, Cambridge University Press](https://doi.org/10.1017/CBO9781139565769.005)
poświęconym bazom Gröbnera. W naszym programie pełną eliminację wykonują
wskaźniki Lagrange’a. Eksperyment nie rozstrzyga oryginalności tej kombinacji metod.

Polecenia do uruchomienia z katalogu projektu w .NET 10

```powershell
dotnet run -- --details
dotnet run --file Tests/FinalTests.cs -c Release -- --experiment
```

Pierwsze polecenie pokazuje przebieg dla przykładowej planszy.
Drugie uruchamia testy końcowe z dodatkowymi porównaniami etapu 12.
