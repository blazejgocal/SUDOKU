# SUDOKU

Eksperymentalny solver sudoku 4 × 4 w C# z interpolacją Newtona i eliminacją algebraiczną.

- [Analiza eksperymentu i możliwości rozszerzenia do 9 × 9](ANALIZA.md)
- [Wyniki testów i sposób ich powtórzenia](Tests/README.md)

## Uruchomienie w .NET 10

| Polecenie | Wynik |
|---|---|
| `dotnet run` | Przykład z dwoma rozwiązaniami |
| `dotnet run -- --demo` | Uzupełnienie ośmiu pól w jednym kroku |
| `dotnet run -- --steps` | Rozwiązanie w dwóch krokach |
| `dotnet run -- --steps --details` | Tabele różnic, wielomiany i równania dla kolejnych kroków |

Własną planszę wpisz w tablicy `input` w [Program.cs](Program.cs) i uruchom
`dotnet run`. Zero oznacza puste pole.
