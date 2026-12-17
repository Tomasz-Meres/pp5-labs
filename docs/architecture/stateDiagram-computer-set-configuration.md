# Cykl życia agregatu Zestaw (`ComputerSet`): stany, niezmienniki, scenariusze i wzorzec

---

## 1. Diagram stanów

| Stan | Znaczenie |
|---|---|
| `Empty` | po *Rozpoczęto konfigurację zestawu* albo po usunięciu ostatniego komponentu, brak komponentów |
| `Incomplete` | są komponenty, ale brakuje przynajmniej jednego wymaganego rodzaju |
| `ReadyForValidation` | są wszystkie wymagane rodzaje, zestaw nie jest zwalidowany albo walidacja została unieważniona zmianą składu |
| `Validated` | po *Zwalidowano zestaw*, skład niezmieniony od walidacji |

**Wymagane rodzaje:** procesor, płyta główna, pamięć RAM, dysk, zasilacz, obudowa. Karta graficzna jest opcjonalna.
**Liczba sztuk:** pamięci RAM i dysków może być kilka, usunięcie usuwa jedną sztukę. Pozostałych rodzajów (procesor, płyta główna, zasilacz, obudowa, karta graficzna) co najwyżej jedna.

```mermaid
stateDiagram-v2
    direction LR

    [*] --> Empty : Rozpocznij konfigurację zestawu

    Empty --> Incomplete : Dodaj komponent [zgodny, brakuje rodzajów]
    Incomplete --> Incomplete : Dodaj komponent [zgodny, nadal brakuje rodzajów]
    Incomplete --> ReadyForValidation : Dodaj komponent [zgodny, skompletowano rodzaje]
    ReadyForValidation --> ReadyForValidation : Dodaj komponent [zgodny]
    Validated --> ReadyForValidation : Dodaj komponent [zgodny, unieważnia walidację]

    Incomplete --> Incomplete : Usuń komponent [zestaw nadal niepusty]
    Incomplete --> Empty : Usuń komponent [usunięto ostatni komponent]
    ReadyForValidation --> ReadyForValidation : Usuń komponent [wymagane rodzaje nadal obecne]
    ReadyForValidation --> Incomplete : Usuń komponent [usunięto wymagany rodzaj]
    Validated --> ReadyForValidation : Usuń komponent [wymagane rodzaje nadal obecne, unieważnia walidację]
    Validated --> Incomplete : Usuń komponent [usunięto wymagany rodzaj, unieważnia walidację]

    ReadyForValidation --> Validated : Zwaliduj zestaw [reguły spełnione, moc zasilacza z zapasem]

    note right of Empty
        ZAKAZANE w Empty
        Zwaliduj zestaw
        wyjątek IncompleteComputerSetException
        Usuń komponent
        wyjątek ComponentNotInSetException
    end note

    note right of Incomplete
        ZAKAZANE w Incomplete
        Zwaliduj zestaw
        wyjątek IncompleteComputerSetException
    end note

    note right of Validated
        ZAKAZANE poza Validated
        użycie zestawu w zamówieniu
        wyjątek ComputerSetNotValidatedException
    end note
```

Odrzucenia bez zmiany stanu:

| W stanach | Komenda | Warunek odrzucenia | Wyjątek | Zdarzenie z tablicy |
|---|---|---|---|---|
| `Empty`, `Incomplete`, `ReadyForValidation`, `Validated` | Dodaj komponent | niezgodne gniazdo procesora i płyty | `IncompatibleSocketException` | Odrzucono niezgodny komponent |
| `Empty`, `Incomplete`, `ReadyForValidation`, `Validated` | Dodaj komponent | niezgodny typ pamięci RAM i płyty | `IncompatibleMemoryTypeException` | Odrzucono niezgodny komponent |
| `Empty`, `Incomplete`, `ReadyForValidation`, `Validated` | Dodaj komponent | zestaw ma już komponent tego rodzaju (procesor, płyta, zasilacz, obudowa, karta graficzna) | `ComponentKindAlreadyPresentException` | Odrzucono niezgodny komponent |
| wszystkie stany | Usuń komponent | komponentu nie ma w zestawie | `ComponentNotInSetException` | (brak zdarzenia, komenda odrzucona) |
| `ReadyForValidation` | Zwaliduj zestaw | moc zasilacza nie pokrywa poboru z zapasem | `InsufficientPowerSupplyException` | Odrzucono niezgodny zestaw |

### Macierz komend i stanów 

| Komenda | `Empty` | `Incomplete` | `ReadyForValidation` | `Validated` |
|---|---|---|---|---|
| Rozpocznij konfigurację zestawu | tworzy nowy zestaw w stanie `Empty`, nie wywołuje się na istniejącym | – | – | – |
| Dodaj komponent | dozwolone → `Incomplete` | dozwolone → `Incomplete` lub `ReadyForValidation` | dozwolone → `ReadyForValidation` | dozwolone → `ReadyForValidation` |
| Usuń komponent | **zakazane** (`ComponentNotInSetException`, nie ma czego usunąć) | dozwolone → `Incomplete` lub `Empty` (gdy usunięto ostatni komponent) | dozwolone → `ReadyForValidation` lub `Incomplete` | dozwolone → `ReadyForValidation` lub `Incomplete` (nigdy nie zostaje `Validated`) |
| Zwaliduj zestaw | **zakazane** (`IncompleteComputerSetException`) | **zakazane** (`IncompleteComputerSetException`) | dozwolone → `Validated` (albo odrzucenie mocy) | dozwolone, bez efektu (skład niezmieniony, brak nowego zdarzenia) |
| Użycie zestawu w zamówieniu | **zakazane** (`ComputerSetNotValidatedException`) | **zakazane** | **zakazane** | dozwolone |

W każdym stanie *Usuń komponent* jest dozwolone tylko wtedy, gdy wskazany komponent faktycznie jest w zestawie. Dla kilku sztuk RAM albo dysków usuwa jedną sztukę.

**Jawnie zakazane operacje:**

1. *Zwaliduj zestaw* w stanie `Empty` albo `Incomplete`. Nie ma czego sprawdzać mocą zasilacza, gdy brakuje zasilacza lub płyty.
2. *Usuń komponent* w stanie `Empty` oraz usunięcie komponentu, którego nie ma w zestawie.
3. Użycie zestawu przy składaniu zamówienia w każdym stanie poza `Validated`. Chroni to przed zamówieniem zestawu, który Klient zmienił po walidacji albo którego nie sprawdził.

---

## 2. Katalog niezmienników biznesowych

| # | Agregat | Reguła biznesowa | Wyjątek domenowy | Gdzie egzekwowana |
|---|---|---|---|---|
| I1 | `ComputerSet` | Procesor i płyta główna w zestawie muszą mieć to samo gniazdo (`SocketType`). Sprawdzane, gdy druga strona pary jest już w zestawie. | `IncompatibleSocketException` | dodanie komponentu |
| I2 | `ComputerSet` | Pamięć RAM i płyta główna w zestawie muszą mieć ten sam typ pamięci (`MemoryType`, np. DDR4 kontra DDR5). Sprawdzane, gdy druga strona pary jest już w zestawie. | `IncompatibleMemoryTypeException` | dodanie komponentu |
| I3 | `ComputerSet` | Zestaw ma co najwyżej jeden komponent rodzaju procesor, płyta główna, zasilacz, obudowa, karta graficzna (pamięci RAM i dysków może być kilka). | `ComponentKindAlreadyPresentException` | dodanie komponentu |
| I4 | `ComputerSet` | Usunąć można tylko komponent, który jest w zestawie. | `ComponentNotInSetException` | usunięcie komponentu |
| I5 | `ComputerSet` | Zestaw można zwalidować tylko wtedy, gdy zawiera wszystkie wymagane rodzaje komponentów (procesor, płyta główna, RAM, dysk, zasilacz, obudowa). | `IncompleteComputerSetException` | walidacja zestawu |
| I6 | `ComputerSet` | Moc zasilacza musi pokrywać sumę poboru mocy pozostałych komponentów (procesor, płyta, RAM, dysk, karta graficzna, obudowa) powiększoną o zapas 20 % (`PowerDraw.WithHeadroom`). Zapas jest parametrem reguły. | `InsufficientPowerSupplyException` | walidacja zestawu |
| I7 | `Order` (czyta status `ComputerSet`) | Zamówienie można złożyć tylko dla zestawu w stanie `Validated`. Zamówienie zapisuje migawkę specyfikacji w chwili złożenia. | `ComputerSetNotValidatedException` | tworzenie zamówienia |
| I8 | `StockItem` | Nie można zarezerwować więcej sztuk, niż wynosi ilość dostępna (nawet jeśli wcześniejsze *Sprawdź dostępność komponentów* wypadło pozytywnie, stan mógł się zmienić). | `InsufficientStockException` | rezerwacja komponentów (`Quantity.Subtract`) |

---

## 3. Scenariusze Given–When–Then 

| # | Typ | Given | When | Then |
|---|---|---|---|---|
| S1 | pozytywny | Zestaw w stanie `Empty`. | Klient dodaje procesor z gniazdem `AM5` (125 W). | Komponent trafia do zestawu, stan zmienia się na `Incomplete`, powstaje zdarzenie *Dodano komponent do zestawu*. |
| S2 | pozytywny | Zestaw w stanie `ReadyForValidation` ze składem: procesor 125 W, płyta główna 60 W, RAM 10 W, dysk 5 W, obudowa 0 W, zasilacz 550 W. | Klient wykonuje *Zwaliduj zestaw*. | Wymagana moc to 125 + 60 + 10 + 5 = 200 W, z zapasem 20 % = 240 W, a zasilacz ma 550 W. Stan zmienia się na `Validated`, powstaje zdarzenie *Zwalidowano zestaw*. |
| S3 | pozytywny | Zestaw w stanie `Validated` (skład ze S2, bez karty graficznej). | Klient dodaje kartę graficzną 320 W. | Walidacja zostaje unieważniona: stan zmienia się na `ReadyForValidation`. Zestaw trzeba zwalidować ponownie. |
| S4 | pozytywny | Zestaw w stanie `Validated` (skład ze S2). | Klient usuwa płytę główną. | Powstaje zdarzenie *Usunięto komponent z zestawu*. Brakuje wymaganego rodzaju, więc stan zmienia się na `Incomplete` (walidacja unieważniona). |
| S5 | negatywny | Zestaw w stanie `Incomplete` z płytą główną o gnieździe `AM5`. | Klient dodaje procesor z gniazdem `LGA1700`. | Rzucony `IncompatibleSocketException`. Stan i skład bez zmian (procesora nie ma w zestawie). |
| S6 | negatywny | Zestaw w stanie `Empty`. | Klient wykonuje *Zwaliduj zestaw*. | Rzucony `IncompleteComputerSetException`. Stan nadal `Empty`. |
| S7 | negatywny | Zestaw w stanie `ReadyForValidation`: procesor 125 W, płyta 60 W, RAM 10 W, dysk 5 W, karta graficzna 320 W, obudowa, zasilacz 550 W. | Klient wykonuje *Zwaliduj zestaw*. | Wymagana moc to 520 W, z zapasem 20 % = 624 W, a zasilacz ma 550 W. Rzucony `InsufficientPowerSupplyException`. Stan nadal `ReadyForValidation`, brak zdarzenia *Zwalidowano zestaw*. |
| S8 | negatywny | Zestaw w stanie `Incomplete` zawierający tylko procesor. | Klient usuwa płytę główną, której nie ma w zestawie. | Rzucony `ComponentNotInSetException`. Stan i skład bez zmian. |

---

## 4. Wzorzec projektowy: Strategy (reguły zgodności)

```mermaid
classDiagram
    class ComputerSet {
        +ComputerSetId Id
        +ComputerSetState State
        +Start(CustomerId) ComputerSet
        +AddComponent(Component, rules) void
        +RemoveComponent(Component) void
        +Validate(rules) void
        +EnsureOrderable() void
    }
    class ICompatibilityRule {
        <<interface>>
        +EnsureCanAdd(current, candidate) void
    }
    class ISetValidationRule {
        <<interface>>
        +EnsureSatisfiedBy(components) void
    }
    class SocketRule
    class MemoryTypeRule
    class SingleKindRule
    class PowerSupplyRule

    ComputerSet ..> ICompatibilityRule : używa przy Dodaj komponent
    ComputerSet ..> ISetValidationRule : używa przy Zwaliduj zestaw
    ICompatibilityRule <|.. SocketRule
    ICompatibilityRule <|.. MemoryTypeRule
    ICompatibilityRule <|.. SingleKindRule
    ISetValidationRule <|.. PowerSupplyRule
```

| Reguła (strategia) | Interfejs | Niezmiennik | Wyjątek |
|---|---|---|---|
| `SocketRule` | `ICompatibilityRule` | I1 | `IncompatibleSocketException` |
| `MemoryTypeRule` | `ICompatibilityRule` | I2 | `IncompatibleMemoryTypeException` |
| `SingleKindRule` | `ICompatibilityRule` | I3 | `ComponentKindAlreadyPresentException` |
| `PowerSupplyRule` (zapas 20 % jako parametr) | `ISetValidationRule` | I6 | `InsufficientPowerSupplyException` |
