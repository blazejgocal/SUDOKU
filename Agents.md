# Sudoku Interpolation Solver

## 1. Cel projektu

Celem projektu jest stworzenie eksperymentalnego programu rozwiązującego sudoku za pomocą wielomianów interpolacyjnych Newtona, dodatkowych ograniczeń matematycznych oraz metod eliminacji algebraicznej.

Projekt ma charakter badawczy i edukacyjny. Nie zależy nam na stworzeniu najszybszego ani najbardziej zoptymalizowanego algorytmu rozwiązywania sudoku. Chcemy sprawdzić, czy możliwe jest stworzenie działającego programu opartego na zaproponowanej koncepcji matematycznej.

Interpolacja musi pozostać integralną częścią programu, nawet jeśli okaże się matematycznie zbędna lub nieefektywna.

## 2. Założenia projektu

- Język programowania: C#.
- Środowisko programistyczne: JetBrains Rider.
- Typ aplikacji: program konsolowy.
- Rozmiar sudoku: 4 × 4.
- Liczba wszystkich pól: 16.
- Liczba wierszy: 4.
- Liczba kolumn: 4.
- Liczba wewnętrznych kwadratów 2 × 2: 4.
- Dozwolone wartości: liczby całkowite od 1 do 4.
- Liczba wielomianów interpolacyjnych: 8.
- Maksymalny stopień wielomianu interpolacyjnego: 3.
- Wydajność obliczeniowa nie jest priorytetem.
- Dopuszczalne jest korzystanie z dodatkowych metod matematycznych i bibliotek obliczeń symbolicznych.
- Nie należy stosować klasycznego backtrackingu jako metody rozwiązywania sudoku.
- Należy preferować dokładne obliczenia symboliczne zamiast przybliżonych obliczeń zmiennoprzecinkowych.
- Projekt należy implementować etapami.

## 3. Zasady współpracy z użytkownikiem

Użytkownik uczy się programowania w C# i chce rozumieć zarówno implementację programu, jak i matematykę stojącą za jego działaniem.

Podczas pracy należy:

- Implementować program etapami.
- Wyjaśniać przeznaczenie poszczególnych klas, metod i fragmentów kodu.
- Wyjaśniać wykorzystywane wzory matematyczne.
- Testować każdy etap przed rozpoczęciem następnego.
- Informować o błędach matematycznych i programistycznych.
- Nie ukrywać problemów ani ograniczeń proponowanej metody.
- Nie przedstawiać nieprzetestowanego kodu jako działającego.
- Nie zmieniać głównej koncepcji projektu bez zgody użytkownika.
- Nie przechodzić do kolejnego etapu bez zaakceptowania poprzedniego przez użytkownika.
- Komunikować się z użytkownikiem w języku polskim.

Nie należy automatycznie zastępować eksperymentalnego algorytmu bardziej wydajnym, klasycznym solverem sudoku. Celem projektu jest sprawdzenie konkretnej koncepcji matematycznej.

## 4. Pierwotna koncepcja matematyczna

Pierwotny pomysł zakładał rozwiązanie klasycznego sudoku 9 × 9 poprzez utworzenie 18 wielomianów interpolacyjnych:

- 9 wielomianów opisujących wiersze.
- 9 wielomianów opisujących kolumny.

Każdemu pustemu polu przypisywana jest osobna niewiadoma. Każda niewiadoma występuje jednocześnie w wielomianie swojego wiersza oraz swojej kolumny.

Pierwotne założenie polegało na wykorzystaniu tych powiązań do algebraicznego eliminowania niewiadomych.

Na potrzeby pierwszej implementacji ograniczono rozmiar sudoku do 4 × 4, zachowując tę samą koncepcję.

## 5. Reprezentacja planszy

Każde pole planszy powinno posiadać własną wartość lub symboliczną niewiadomą.

Przykładowa plansza:

```text
1  a | b  4
c  4 | 1  d
-----+-----
e  1 | 4  f
4  g | h  1
```

Litery od a do h reprezentują niewiadome.

Każde pole należy identyfikować za pomocą numeru wiersza i kolumny.

W powyższym przykładzie występuje osiem znanych wartości oraz osiem niewiadomych.

UWAGA: powyższa plansza służy do prezentacji reprezentacji symbolicznej i posiada więcej niż jedno poprawne rozwiązanie. Do testowania jednoznacznego rozwiązywania należy wykorzystać inną, zweryfikowaną planszę.

## 6. Interpolacja Newtona

Dla każdego wiersza i każdej kolumny należy stworzyć osobny wielomian interpolacyjny Newtona wykorzystujący różnice skończone.

Dla czterech wartości a1, a2, a3, a4 wzór ma postać:

```text
P(x) = a1
     + Δa1 · (x - 1)
     + (Δ²a1 / 2!) · (x - 1)(x - 2)
     + (Δ³a1 / 3!) · (x - 1)(x - 2)(x - 3)
```

Różnice skończone:

```text
Δa1 = a2 - a1
Δa2 = a3 - a2
Δa3 = a4 - a3

Δ²a1 = Δa2 - Δa1
Δ²a2 = Δa3 - Δa2

Δ³a1 = Δ²a2 - Δ²a1
```

Różnice mogą zawierać zarówno konkretne liczby, jak i wyrażenia symboliczne.

### Przykład

Dla wiersza:

```text
2, 1, 4, 3
```

Różnice skończone wynoszą:

```text
Wartości:       2    1    4    3
Δ:               -1    3   -1
Δ²:                 4   -4
Δ³:                  -8
```

Wielomian:

```text
P(x) = 2
     - (x - 1)
     + 2(x - 1)(x - 2)
     - (4/3)(x - 1)(x - 2)(x - 3)
```

Musi zachodzić:

```text
P(1) = 2
P(2) = 1
P(3) = 4
P(4) = 3
```

Analogicznie należy tworzyć wielomiany zawierające niewiadome.

## 7. Generowanie ośmiu wielomianów

Program powinien generować:

```text
P1(x) — pierwszy wiersz
P2(x) — drugi wiersz
P3(x) — trzeci wiersz
P4(x) — czwarty wiersz

Q1(x) — pierwsza kolumna
Q2(x) — druga kolumna
Q3(x) — trzecia kolumna
Q4(x) — czwarta kolumna
```

Dla pola znajdującego się w wierszu i oraz kolumnie j zachodzi:

```text
Pi(j) = Qj(i)
```

Jeżeli pole zawiera niewiadomą a, oba wielomiany powinny zwrócić tę samą symboliczną wartość.

## 8. Fundamentalne ograniczenie interpolacji

Podczas wcześniejszej analizy matematycznej ustalono, że sama interpolacja nie pozwala wyznaczyć brakujących wartości sudoku.

Jeżeli wielomian wiersza i wielomian kolumny zostały skonstruowane na podstawie tej samej niewiadomej, porównanie ich w miejscu przecięcia prowadzi do tożsamości:

```text
a = a
```

Nie dostarcza ona żadnych nowych informacji.

Dotyczy to wszystkich niewiadomych, a nie tylko niektórych pól.

Nawet po rozwiązaniu części planszy i aktualizacji wielomianów samo porównywanie ich w miejscach przecięcia nadal będzie prowadziło do tożsamości dla pozostałych niewiadomych.

Nie należy zakładać, że wielokrotne powtarzanie takich obliczeń doprowadzi do uzyskania nowych wartości.

Dlatego program musi wykorzystywać dodatkowe, niezależne ograniczenia matematyczne.

Porównywanie wielomianów w miejscach przecięcia można zachować jako element eksperymentu oraz mechanizm sprawdzania spójności reprezentacji.

## 9. Dodatkowe warunki matematyczne

Każdy poprawny wiersz, kolumna oraz kwadrat 2 × 2 zawiera dokładnie jeden raz każdą liczbę od 1 do 4.

W związku z tym każdy taki obszar posiada następujące właściwości:

```text
Suma:              1 + 2 + 3 + 4 = 10

Suma kwadratów:    1² + 2² + 3² + 4² = 30

Suma sześcianów:   1³ + 2³ + 3³ + 4³ = 100

Iloczyn:           1 · 2 · 3 · 4 = 24
```

Warunki te można nakładać bezpośrednio na wartości wielomianów interpolacyjnych.

Dla przykładowego wielomianu P:

```text
P(1) + P(2) + P(3) + P(4) = 10

P(1)² + P(2)² + P(3)² + P(4)² = 30

P(1)³ + P(2)³ + P(3)³ + P(4)³ = 100

P(1) · P(2) · P(3) · P(4) = 24
```

Analogiczne warunki należy zastosować do kolumn oraz kwadratów 2 × 2.

Dla kwadratów można wykorzystać wartości odpowiednich wielomianów wierszy lub kolumn, bez konieczności tworzenia dodatkowych wielomianów interpolacyjnych.

### Przykład wyznaczania niewiadomych

Dla wiersza:

```text
1, a, b, 4
```

Z warunku sumy otrzymujemy:

```text
1 + a + b + 4 = 10
a + b = 5
```

Z warunku iloczynu:

```text
1 · a · b · 4 = 24
ab = 6
```

Otrzymujemy układ:

```text
a + b = 5
ab = 6
```

Możliwe rozwiązania:

```text
a = 2, b = 3
```

lub:

```text
a = 3, b = 2
```

Właściwą kolejność należy ustalić na podstawie pozostałych ograniczeń sudoku.

## 10. Kompletne ograniczenia sudoku

Program musi posiadać matematyczne ograniczenia gwarantujące, że każde zaakceptowane rozwiązanie jest poprawnym sudoku.

### Dozwolony zakres wartości

Dla każdej niewiadomej a można zastosować równanie:

```text
(a - 1)(a - 2)(a - 3)(a - 4) = 0
```

Równanie wymusza, aby a należało do zbioru:

```text
{1, 2, 3, 4}
```

### Unikalność wartości

Dla każdej pary różnych pól a i b znajdujących się w tym samym wierszu, kolumnie lub kwadracie musi zachodzić:

```text
a - b ≠ 0
```

### Alternatywna reprezentacja wielomianowa

Kompletne ograniczenia dla obszaru można również zapisać jako tożsamość wielomianową:

```text
(t - a1)(t - a2)(t - a3)(t - a4)
=
(t - 1)(t - 2)(t - 3)(t - 4)
```

Po rozwinięciu prawej strony:

```text
t⁴ - 10t³ + 35t² - 50t + 24
```

Porównując współczynniki obu wielomianów, otrzymujemy:

```text
a1 + a2 + a3 + a4 = 10

a1a2 + a1a3 + a1a4 + a2a3 + a2a4 + a3a4 = 35

a1a2a3 + a1a2a4 + a1a3a4 + a2a3a4 = 50

a1a2a3a4 = 24
```

Te cztery równania łącznie wymuszają, aby wartości obszaru stanowiły permutację liczb 1, 2, 3, 4.

Warunki należy zastosować do wszystkich dwunastu obszarów sudoku:

- 4 wierszy.
- 4 kolumn.
- 4 kwadratów 2 × 2.

Nie ma konieczności stosowania wszystkich równoważnych reprezentacji jednocześnie. Wybór konkretnej reprezentacji należy uzasadnić matematycznie i omówić z użytkownikiem.

## 11. Główna koncepcja algorytmu

Program powinien działać według następującego schematu:

```text
Wczytanie planszy
        |
Przypisanie niewiadomych
        |
Wygenerowanie 8 wielomianów Newtona
        |
Sprawdzenie spójności wielomianów
        |
Nałożenie dodatkowych warunków matematycznych
        |
Próba algebraicznego wyznaczenia niewiadomych
        |
Czy uzyskano nowe informacje?
        |
       TAK
        |
Aktualizacja planszy, wielomianów i równań
        |
Czy plansza jest rozwiązana?
        |
   TAK ----> Weryfikacja i zakończenie
        |
       NIE
        |
Powtórzenie procesu
```

Jeżeli program nie uzyska nowych informacji, powinien uruchomić mechanizm rozwiązania pozostałego układu algebraicznego jako całości.

Po wyznaczeniu konkretnej wartości niewiadomej należy:

1. Wstawić wartość do odpowiedniego pola.
2. Zastąpić niewiadomą jej wartością w pozostałych wyrażeniach.
3. Zaktualizować wielomian odpowiedniego wiersza.
4. Zaktualizować wielomian odpowiedniej kolumny.
5. Zaktualizować wszystkie powiązane ograniczenia matematyczne.
6. Ponownie przeprowadzić analizę pozostałych niewiadomych.

Nowe informacje nie muszą oznaczać wyłącznie rozwiązania konkretnego pola. Mogą również oznaczać uzyskanie nowych zależności algebraicznych lub zawężenie zbioru możliwych wartości.

Nie wolno przypisywać niewiadomej konkretnej liczby, jeśli nie wynika ona jednoznacznie z przyjętych ograniczeń.

## 12. Obsługa braku postępu

Może wystąpić sytuacja, w której program nie jest w stanie jednoznacznie wyznaczyć kolejnej niewiadomej.

Powtarzanie identycznych obliczeń bez zmiany danych nie prowadzi do nowych informacji.

Program musi wykrywać brak postępu i zapobiegać nieskończonym pętlom.

W przypadku zatrzymania podstawowej pętli należy rozważyć:

- Propagację ograniczeń.
- Symboliczne podstawianie wyrażeń.
- Eliminację algebraiczną.
- Rozwiązanie pozostałego układu równań wielomianowych.
- Wykorzystanie baz Gröbnera.

Preferowanym kierunkiem jest rozwiązanie algebraiczne, a nie klasyczne sprawdzanie kolejnych kombinacji liczb metodą backtrackingu.

Dokładny mechanizm eliminacji algebraicznej nie został jeszcze wybrany ani zaimplementowany. Należy opracować go podczas odpowiedniego etapu projektu.

Program powinien rozróżniać następujące przypadki:

- Sudoku posiada dokładnie jedno rozwiązanie.
- Sudoku posiada wiele rozwiązań.
- Sudoku nie posiada żadnego rozwiązania.
- Zastosowana metoda nie potrafi rozwiązać pozostałego układu.

Brak możliwości rozwiązania układu przez konkretną implementację nie oznacza automatycznie, że sudoku nie posiada rozwiązania.

## 13. Plan implementacji

### Etap 1 — Reprezentacja planszy

- Utworzenie projektu konsolowego C#.
- Reprezentacja planszy 4 × 4.
- Przechowywanie znanych wartości.
- Przypisywanie symbolicznych niewiadomych.
- Wyświetlanie planszy.
- Podstawowa walidacja danych wejściowych.

### Etap 2 — Obliczenia symboliczne

- Wybór sposobu reprezentacji wyrażeń matematycznych.
- Obsługa liczb i niewiadomych.
- Obsługa dodawania, odejmowania, mnożenia i dzielenia.
- Upraszczanie wyrażeń.
- Podstawianie wartości za niewiadome.
- Obsługa dokładnych liczb wymiernych.

Należy rozważyć wykorzystanie istniejącej biblioteki obliczeń symbolicznych kompatybilnej z C#. Wybór biblioteki nie został jeszcze dokonany.

### Etap 3 — Różnice skończone

- Implementacja obliczania różnic pierwszego rzędu.
- Implementacja różnic drugiego rzędu.
- Implementacja różnic trzeciego rzędu.
- Obsługa wyrażeń symbolicznych.
- Testowanie wyników na konkretnych przykładach.

### Etap 4 — Wielomian interpolacyjny Newtona

- Implementacja wzoru interpolacyjnego.
- Generowanie wielomianu dla czterech wartości.
- Obsługa niewiadomych.
- Obliczanie wartości wielomianu dla wybranego argumentu.
- Sprawdzanie zgodności wyników z wartościami wejściowymi.

### Etap 5 — Generowanie wszystkich wielomianów

- Utworzenie czterech wielomianów wierszy.
- Utworzenie czterech wielomianów kolumn.
- Wyświetlanie wygenerowanych wzorów.
- Porównywanie wielomianów w miejscach przecięcia.
- Potwierdzenie występowania tożsamości dla nierozwiązanych pól.

### Etap 6 — Ograniczenia matematyczne

- Implementacja warunków sumy i iloczynu.
- Implementacja pozostałych potrzebnych równań.
- Uwzględnienie wszystkich wierszy, kolumn i kwadratów 2 × 2.
- Zapewnienie kompletności ograniczeń.
- Testowanie na poprawnych i niepoprawnych obszarach sudoku.

### Etap 7 — Algebraiczne wyznaczanie niewiadomych

- Generowanie układów równań.
- Upraszczanie równań.
- Eliminowanie niewiadomych.
- Wyznaczanie możliwych wartości.
- Wykrywanie wartości jednoznacznych.
- Wykrywanie sprzeczności.

### Etap 8 — Aktualizacja danych

- Wstawianie rozwiązanych wartości do planszy.
- Aktualizacja odpowiednich wielomianów.
- Aktualizacja powiązanych równań.
- Ponowne upraszczanie wyrażeń.

### Etap 9 — Główna pętla programu

- Połączenie poprzednich etapów.
- Wielokrotne wyznaczanie niewiadomych.
- Śledzenie postępu.
- Wykrywanie zakończenia obliczeń.
- Zapobieganie nieskończonym pętlom.

### Etap 10 — Rozwiązywanie pozostałego układu

- Obsługa sytuacji, w której podstawowa pętla przestaje robić postępy.
- Wybór i implementacja kompletnej metody algebraicznej.
- Rozróżnianie rozwiązania jednoznacznego, wielu rozwiązań oraz braku rozwiązania.

### Etap 11 — Testowanie końcowe

- Testowanie na prostych planszach.
- Testowanie na trudniejszych planszach.
- Testowanie plansz posiadających wiele rozwiązań.
- Testowanie plansz sprzecznych.
- Testowanie plansz już rozwiązanych.
- Sprawdzanie poprawności końcowych wyników.
- Analiza przebiegu obliczeń.

### Etap 12 — Analiza eksperymentu

Po stworzeniu działającego programu należy przeanalizować:

- Czy interpolacja pełni rzeczywistą funkcję w procesie rozwiązywania?
- Czy reprezentacja wielomianowa ułatwia eliminację niewiadomych?
- Które operacje rzeczywiście dostarczają nowych informacji?
- Czy można odkryć dodatkowe użyteczne właściwości powiązanych wielomianów?
- Czy program mógłby zostać rozszerzony do sudoku 9 × 9?

Porównanie wydajności z klasycznymi algorytmami jest opcjonalne i nie stanowi obecnie priorytetu.

## 14. Diagnostyka programu

Program powinien umożliwiać obserwowanie przebiegu obliczeń, w szczególności:

- Aktualnego stanu planszy.
- Wygenerowanych wielomianów.
- Tabel różnic skończonych.
- Równań matematycznych.
- Wyników upraszczania wyrażeń.
- Wyznaczonych niewiadomych.
- Nowych zależności algebraicznych.
- Liczby pozostałych niewiadomych.
- Numeru aktualnej iteracji.
- Przyczyny zatrzymania obliczeń.

Diagnostyka jest ważniejsza niż wydajność, ponieważ program ma służyć również do zrozumienia i analizy eksperymentalnej metody.

## 15. Znane ograniczenia i stan wiedzy

Na podstawie dotychczasowej analizy ustalono:

1. Sama interpolacja nie pozwala rozwiązać sudoku.
2. Porównywanie wielomianów w miejscach przecięcia prowadzi do tożsamości.
3. Konieczne są dodatkowe ograniczenia matematyczne.
4. Aktualizowanie wielomianów nie powoduje samoistnego powstawania nowych informacji.
5. Podstawowa pętla może przestać robić postępy.
6. Potrzebna jest kompletna metoda rozwiązania pozostałego układu algebraicznego.
7. Interpolacja może okazać się matematycznie zbędna, ale mimo to ma pozostać częścią eksperymentu.
8. Algebraiczne rozwiązywanie sudoku za pomocą układów równań wielomianowych i baz Gröbnera jest już znanym kierunkiem matematycznym.
9. Nie potwierdzono oryginalności dokładnie naszej koncepcji wykorzystującej powiązane wielomiany interpolacyjne Newtona.
10. Nie opracowano jeszcze kompletnej implementacji ani nie przeprowadzono testów programu.

Nie należy przedstawiać projektu jako odkrycia nowej metody matematycznej bez odpowiedniego dowodu i przeglądu literatury.

## 16. Instrukcja rozpoczęcia pracy

Przed rozpoczęciem implementacji należy zapoznać się z aktualną strukturą projektu i istniejącymi plikami.

Następnie należy rozpocząć wyłącznie od etapu pierwszego.

Nie należy od razu implementować całego solvera.

Po zakończeniu każdego etapu należy przedstawić użytkownikowi:

- Co zostało zaimplementowane.
- Jak działa kod.
- Jakie testy zostały przeprowadzone.
- Jakie uzyskano wyniki.
- Czy występują jakiekolwiek błędy lub ograniczenia.

Dopiero po zaakceptowaniu etapu przez użytkownika można przejść do następnego.

Najważniejszym celem jest stworzenie działającego programu zgodnego z ustaloną koncepcją matematyczną oraz pełne zrozumienie jego działania.