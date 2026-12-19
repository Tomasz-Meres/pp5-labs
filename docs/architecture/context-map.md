# Mapa Kontekstów, klasyfikacja poddomen i granica ACL — PcShop

---

## 1. Klasyfikacja poddomen i dobór mikroarchitektury

| Kontekst | Klasyfikacja (Core / Supporting / Generic) | Główne agregaty | Uzasadnienie biznesowe | Mikroarchitektura wewnątrz modułu |
|---|---|---|---|---|
| **Konfigurator Zestawów** (`Configurator`) | **Core** | **Zestaw** (`ComputerSet`) | Główny wyróżnik sklepu komputerowego PcShop: gwarantuje klientowi techniczną kompatybilność dobieranych podzespołów (gniazdo CPU, typ pamięci RAM, pojedyncze komponenty bazowe, zapas mocy zasilacza) jeszcze przed złożeniem zamówienia, ograniczając zwroty i błędy montażowe. | **Rich Domain Model + Clean Architecture** — złożone niezmienniki (`I1–I6`), jawna maszyna stanów i wzorzec Strategy wymagają czystej warstwy domenowej testowanej jednostkowo bez bazy danych. |
| **Zamówienia** (`Ordering`) | **Supporting** | **Zamówienie** (`Order`) | Niezbędny proces zawarcia umowy sprzedaży (zamrożenie migawki specyfikacji zwalidowanego zestawu, koszt dostawy, cykl akceptacji/anulowania), lecz sam przepływ zamówienia nie różni PcShop od innych sklepów internetowych. | **Transaction Script / Active Record** — na obecnym etapie wystarcza prosta orkiestracja cyklu zamówienia i zapis migawki zestawu (`I7`), z opcją awansu do małego agregatu, gdy dojdą złożone reguły rabatowe lub B2B. |
| **Magazyn** (`Inventory`) | **Supporting** | **Pozycja magazynowa** (`StockItem`) | Zarządzanie stanami podzespołów i 15-minutowymi rezerwacjami na czas opłacenia zamówienia jest krytyczne operacyjnie, ale rozwiązuje standardowy problem magazynowy spotykany u każdego sprzedawcy sprzętu. | **Transaction Script** — operacje na stanach są proste, a ochronę przed rezerwacją ponad dostępną ilość (`I8`) wystarczy w razie potrzeby zamknąć w małym agregacie `StockItem`. |
| **Realizacja** (`Fulfillment`) | **Supporting** | **Montaż** (`Assembly`), **Wysyłka** (`Shipment`) | Montaż zestawu przez montera, przejście listy kontrolnej testów oraz nadanie paczki kurierem wspierają sprzedaż konfiguracji, ale przebiegają według stałej, powtarzalnej procedury operacyjnej. | **Transaction Script / Active Record + ACL do systemu kurierskiego** — liniowy przepływ etapów montażu i wysyłki bez złożonych reguł domenowych nie uzasadnia ciężkiego modelu, natomiast integracja z przewoźnikiem wymaga warstwy tłumaczącej. |
| **Płatności** (`Payments`) | **Generic** | **Płatność** (`Payment`) | Autoryzacja i obsługa płatności online to problem identyczny w całym e-commerce, dlatego korzystamy z zewnętrznej bramki płatniczej zamiast budować własny silnik. | **Cienki model + adapter za portem (`IPaymentGatewayPort`)** — kontekst ogranicza się do rejestracji wyniku transakcji i delegowania przetwarzania do zewnętrznej bramki płatniczej przez wąski port. |

---

## 2. Karta Bounded Context Canvas — Konfigurator Zestawów (`Configurator`)

| Sekcja | Specyfikacja kontekstu |
|---|---|
| **1. Nazwa i cel** | **Konfigurator Zestawów (`Configurator`)** — umożliwia klientowi interaktywne skompletowanie zestawu komputerowego, weryfikuje w czasie rzeczywistym zgodność sprzętową dobieranych podzespołów oraz wylicza całkowitą cenę i bilans mocy zasilacza, dopuszczając do zamówienia wyłącznie spójne, zwalidowane konfiguracje. |
| **2. Klasyfikacja strategiczna** | **Poddomena:** `Core` (kluczowa przewaga konkurencyjna PcShop).<br>**Rola w systemie:** źródło prawdy o kompatybilności i statusie walidacji konfiguracji.<br>**Ewolucja:** budowany i rozwijany wewnętrznie (Rich Domain Model + Clean Architecture + TDD). |
| **3. Słownik Ubiquitous Language** | • **Zestaw (`ComputerSet`)** — korzeń agregatu reprezentujący konfigurację komputerową klienta wraz ze stanem cyklu życia (`Empty`, `Incomplete`, `ReadyForValidation`, `Validated`).<br>• **Komponent zestawu (`SetComponent`)** — encja wewnętrzna opisująca wybrany podzespół (`ComponentKind`: CPU, płyta główna, RAM, dysk, zasilacz, obudowa, opcjonalnie GPU) wraz z parametrami technicznymi i ceną.<br>• **Gniazdo (`SocketType`)** — znormalizowany typ podstawki procesora i płyty głównej używany do weryfikacji zgodności.<br>• **Standard pamięci (`MemoryType`)** — znormalizowany typ pamięci RAM i gniazd na płycie głównej.<br>• **Pobór mocy i zapas (`PowerDraw`)** — moc podzespołu lub moc znamionowa zasilacza w watach (0–3000 W) z obsługą wyliczania wymaganego zapasu mocy (`WithHeadroom`).<br>• **Reguła zgodności / walidacji (`ICompatibilityRule`, `ISetValidationRule`)** — wymienna strategia weryfikująca pojedynczy warunek techniczny przy dodawaniu podzespołu lub walidacji całości.<br>• **Walidacja zestawu (`Validate`)** — sprawdzenie kompletności 6 wymaganych rodzajów podzespołów i zapasu mocy zasilacza, nadające zestawowi status `Validated`. |
| **4. Reguły biznesowe** | • **I1 (`SocketRule`):** procesor i płyta główna muszą mieć identyczne `SocketType` → `IncompatibleSocketException`.<br>• **I2 (`MemoryTypeRule`):** pamięć RAM i płyta główna (oraz kolejne kości RAM) muszą mieć ten sam `MemoryType` → `IncompatibleMemoryTypeException`.<br>• **I3 (`SingleKindRule`):** zestaw może zawierać co najwyżej jeden CPU, jedną płytę główną, jeden zasilacz, jedną obudowę i jedną kartę graficzną (pamięci RAM i dysków może być wiele) → `ComponentKindAlreadyPresentException`.<br>• **I4:** usunąć można wyłącznie komponent znajdujący się w zestawie (dla wielu sztuk RAM/dysków usuwana jest jedna sztuka) → `ComponentNotInSetException`.<br>• **I5:** walidacja jest możliwa dopiero po dodaniu wszystkich 6 wymaganych rodzajów podzespołów (CPU, płyta główna, RAM, dysk, zasilacz, obudowa; GPU opcjonalne) → `IncompleteComputerSetException`.<br>• **I6 (`PowerSupplyRule`):** moc zasilacza musi pokrywać sumę poboru mocy pozostałych podzespołów powiększoną o zapas → `InsufficientPowerSupplyException`.<br>• **Wsparcie dla I7 (`EnsureOrderable`) oraz unieważnianie walidacji:** każda modyfikacja składu (`AddComponent` / `RemoveComponent`) w stanie `Validated` automatycznie cofa walidację; przekazanie zestawu do zamówienia poza stanem `Validated` jest zablokowane (`ComputerSetNotValidatedException`).<br>• **Spójność waluty (`Money`):** wszystkie komponenty dodawane do zestawu muszą mieć walutę zgodną z walutą zestawu (`CurrencyMismatchException`). |
| **5. Komunikacja przychodząca** | **Komendy (od aktora `Klient`):**<br>• *Rozpocznij konfigurację zestawu* (`StartConfigurationAsync` / `POST /api/computer-sets`)<br>• *Dodaj komponent do zestawu* (`AddComponentAsync` / `POST /api/computer-sets/{id}/components`)<br>• *Usuń komponent* (`RemoveComponentAsync` / `DELETE /api/computer-sets/{id}/components/{componentId}`)<br>• *Zwaliduj zestaw* (`ValidateSetAsync` / `POST /api/computer-sets/{id}/validate`)<br><br>**Zapytania i modele odczytu:**<br>• *Podsumowanie zestawu z ceną i statusem walidacji* (`GetComputerSetAsync` / `GET /api/computer-sets/{id}` → `ComputerSetDto`)<br>• *Katalog podzespołów*<br>• *Lista komponentów zgodnych z dotychczasowym zestawem* |
| **6. Zdarzenia wychodzące** | **Ścieżka pozytywna:**<br>• *Rozpoczęto konfigurację zestawu*<br>• *Dodano komponent do zestawu*<br>• *Usunięto komponent z zestawu* <br>• *Zwalidowano zestaw*<br><br>**Zdarzenia odrzucenia:**<br>• *Odrzucono niezgodny komponent* (`IncompatibleSocketException`, `IncompatibleMemoryTypeException`, `ComponentKindAlreadyPresentException`)<br>• *Odrzucono niezgodny zestaw* (`IncompleteComputerSetException`, `InsufficientPowerSupplyException`) |
| **7. Zależności** | • **`Zamówienia` (`Ordering` [D]):** `Configurator` działa jako **Upstream [U]** w relacji *Customer–Supplier* — udostępnia status `Validated` oraz specyfikację zestawu do wykonania migawki w zamówieniu (`I7`).<br>• **`Magazyn` (`Inventory`):** brak integracji systemowej (*Separate Ways*) — klient osobno sprawdza dostępność magazynową skompletowanego zestawu.<br>• **Systemy zewnętrzne:** brak bezpośrednich integracji.<br>• **Shared Kernel:** brak — typy wartościowe takie jak `Money` pozostają lokalne dla kontekstu, bez współdzielonej biblioteki między usługami. |

---

## 3. Mapa Kontekstów (Context Map)

```mermaid
flowchart LR
    PG["<b>Bramka płatności</b><br/>System zewnętrzny [U zewn.]"]
    COURIER["<b>System kurierski</b><br/>System zewnętrzny [U zewn.]"]

    subgraph SHOP ["PcShop"]
        direction LR
        CFG["<b>Konfigurator Zestawów</b><br/>Configurator · Core<br/>[U]"]
        PAY["<b>Płatności</b><br/>Payments · Generic<br/>[D] / [U]"]
        ORD["<b>Zamówienia</b><br/>Ordering · Supporting<br/>[D] / [U]"]
        INV["<b>Magazyn</b><br/>Inventory · Supporting<br/>[D] / [U]"]
        FUL["<b>Realizacja</b><br/>Fulfillment · Supporting<br/>[D]"]

        CFG -->|"Customer–Supplier [U → D]<br/>status Validated i specyfikacja"| ORD
        CFG -.-|"Separate Ways<br/>brak integracji"| INV
        PAY -->|"Customer–Supplier [U → D]<br/>wynik płatności"| ORD
        ORD <-->|"Partnership<br/>rezerwacja i wygaśnięcie"| INV
        ORD -->|"OHS + Published Language [U → D]<br/>Opłacono zamówienie"| FUL
    end

    PG -->|"Conformist + port [U → D]<br/>autoryzacja płatności"| PAY
    PAY ~~~ COURIER
    COURIER -->|"Anti-Corruption Layer [U → D]<br/>nadanie i śledzenie wysyłki"| FUL

    classDef ext fill:#ffb3d9,stroke:#990066,color:#000
    classDef core fill:#fff0b3,stroke:#cc9900,color:#000
    classDef other fill:#e6f2ff,stroke:#0066cc,color:#000

    class PG,COURIER ext
    class CFG core
    class ORD,INV,PAY,FUL other
```

### Uzasadnienie relacji na Mapie Kontekstów

| Relacja (kierunek) | Wzorzec | Kto dyktuje model | Dlaczego wybrano ten wzorzec | Główne ryzyko |
|---|---|---|---|---|
| **Konfigurator Zestawów** `[U]` → **Zamówienia** `[D]` | **Customer–Supplier** | `Configurator` (Upstream), z możliwością zgłaszania potrzeb przez `Ordering` | `Ordering` musi zweryfikować stan `Validated` (`I7`) i pobrać dane zestawu do zapisania migawki w zamówieniu; oba konteksty rozwijane są wewnątrz PcShop, więc zespoły mogą wspólnie uzgadniać zakres przekazywanych pól bez budowy ACL. | Wąskie gardło, gdy zmiany w modelu zestawu opóźniają wdrożenia po stronie `Ordering` lub gdy `Ordering` przejmie szczegóły techniczne konfiguratora zamiast wąskiej migawki. |
| **Konfigurator Zestawów** ↔ **Magazyn** | **Separate Ways** | Brak wspólnego modelu (każdy niezależnie) | Zgodnie z tablicą Event Storming oba konteksty nie integrują się ze sobą bezpośrednio — klient najpierw waliduje zgodność sprzętową w konfiguratorze, a dostępność komponentów weryfikuje osobno w magazynie. | Rozbieżność doświadczenia użytkownika: klient może skompletować i zwalidować zestaw z podzespołu chwilowo niedostępnego na stanie magazynowym. |
| **Zamówienia** ↔ **Magazyn** | **Partnership** | Wspólnie `Ordering` i `Inventory` | Polityki biznesowe działają w obie strony: `Ordering` zleca rezerwację i zwolnienie komponentów, a `Inventory` wymusza odrzucenie zamówienia przy braku towaru lub jego anulowanie po wygaśnięciu 15-minutowej rezerwacji — powodzenie obu kontekstów jest ściśle powiązane. | Konieczność ciągłej koordynacji zmian kontraktów między oboma zespołami; opóźnienie po jednej stronie blokuje wdrożenie zmian w procesie rezerwacji po drugiej. |
| **Płatności** `[U]` → **Zamówienia** `[D]` | **Customer–Supplier** | `Payments` (Upstream), z uwzględnieniem potrzeb `Ordering` | Klient inicjuje `Opłać zamówienie` w `Payments`, który zwraca do `Ordering` wynik transakcji (`Opłacono zamówienie` / `Odrzucono płatność`); przy jednym wewnętrznym konsumencie wystarczy uzgadniany kontrakt bez rozbudowanej warstwy tłumaczącej. | Niespójność statusów zamówienia przy opóźnionym lub zduplikowanym powiadomieniu o wyniku płatności. |
| **Zamówienia** `[U]` → **Realizacja** `[D]` | **Open Host Service + Published Language** | `Ordering` (Upstream) poprzez stabilny, jawny kontrakt zdarzenia | `Ordering` jest właścicielem statusu zamówienia, migawki specyfikacji zestawu oraz adresu dostawy, dlatego publikuje ustandaryzowane zdarzenie *Opłacono zamówienie*, na podstawie którego `Fulfillment` uruchamia `Zleć montaż`. Kontrakt jest gotowy na przyszłych konsumentów. | Koszt utrzymania kompatybilności wstecznej i wersjonowania kontraktu przy ewolucji danych zamówienia. |
| **Bramka płatności** `[U zewn.]` → **Płatności** `[D]` | **Conformist** | Zewnętrzna bramka płatnicza | `Payments` to poddomena *Generic*, a nowoczesne bramki płatnicze udostępniają spójny, dobrze udokumentowany model autoryzacji; cienki port izoluje warstwę aplikacyjną od SDK dostawcy bez potrzeby utrzymywania pełnego translatora słownika. | Uzależnienie od zmian API i harmonogramu wycofywania wersji po stronie zewnętrznego operatora płatności. |
| **System kurierski** `[U zewn.]` → **Realizacja** `[D]` | **Anti-Corruption Layer (ACL)** | `Fulfillment` (Downstream) chroni własny model poprzez warstwę tłumaczącą | Systemy kurierskie narzucają obcy słownik, techniczne kody błędów oraz ograniczenia formatów etykiet i adresów; ACL zatrzymuje te szczegóły na granicy infrastruktury i ułatwia podpięcie kolejnych przewoźników. | Dodatkowy koszt utrzymania i testowania warstwy tłumaczącej oraz ryzyko błędów mapowania przy zmianach API przewoźnika. |

> **Doprecyzowania architektoniczne:**
> * **Przepływ `Payments → Ordering → Fulfillment`:** Na tablicy Event Storming polityka *Gdy opłacono zamówienie, to zleć montaż* leży bezpośrednio za zdarzeniem z agregatu `Płatność`. Po wydzieleniu `Payments` jako osobnego kontekstu przepływ przechodzi przez `Ordering`, ponieważ to `Ordering` posiada stan zamówienia, migawkę konfiguracji zestawu i adres dostawy potrzebne do zlecenia montażu i wysyłki.

---

## 4. Specyfikacja Anti-Corruption Layer (ACL) — System kurierski → Realizacja

Zewnętrzny **System kurierski** posługuje się własnym, technicznym słownikiem (skróty pól `ULICA_NR`, `KOD_POCZT`, `STATUS_PRZES`), niestandardowym formatem kodów pocztowych i dat oraz liczbowymi kodami błędów (`KOD_STAT`). Aby ten model nie skaził kontekstu `Realizacja` (`Fulfillment`), cała integracja jest odizolowana za warstwą **Anti-Corruption Layer** w projekcie `PcShop.Fulfillment.Infrastructure/Acl` (wszystkie klasy obce i translator są `internal`).

### 4.1. Diagram przepływu (komenda *Wyślij zestaw* ze ścieżką błędu)

```mermaid
sequenceDiagram
    participant Svc as ShipmentService<br/>(Application)
    participant Port as ICourierShippingPort<br/>(Port / CourierShippingAcl)
    participant Trans as CourierModelTranslator<br/>(Translator)
    participant Adapter as HttpCourierAdapter<br/>(Adapter komunikacyjny)
    participant Ext as System kurierski<br/>(API zewnętrzne)

    Svc->>Port: DispatchShipmentAsync(shipmentId, orderId, shippingAddress, ct)
    Port->>Trans: ToCourierRequest(shipmentId, orderId, shippingAddress)
    Trans-->>Port: PRZESYLKA_ZLEC_DTO (KOD_POCZT: "31019", ULICA_NR, KRAJ_ISO)
    Port->>Adapter: NadajPaczkeAsync(PRZESYLKA_ZLEC_DTO, ct)
    Adapter->>Ext: HTTP POST /api/nadania (PRZESYLKA_ZLEC_DTO)
    Ext-->>Adapter: PRZESYLKA_ODP_DTO (KOD_STAT, NR_LISTU, DATA_NAD)
    Adapter-->>Port: PRZESYLKA_ODP_DTO

    alt KOD_STAT == 0 (Sukces)
        Port->>Trans: ToDispatchConfirmation(PRZESYLKA_ODP_DTO)
        Trans-->>Port: CourierDispatchConfirmation (TrackingNumber, DispatchedAtUtc)
        Port-->>Svc: CourierDispatchConfirmation (zdarzenie: Wysłano zestaw)
    else KOD_STAT == -203 (Ścieżka błędu: nieobsługiwana strefa / kod pocztowy)
        Port->>Trans: ToException(KOD_STAT: -203, shipmentId, shippingAddress)
        Trans-->>Port: UndeliverableAddressException
        Port-->>Svc: throw UndeliverableAddressException (status wysyłki bez zmian)
    end
```

### 4.2. Port domenowy (`ICourierShippingPort`)

Interfejs portu leży w `PcShop.Fulfillment.Application/Ports` i operuje wyłącznie na typach domenowych kontekstu `Fulfillment` (`ShipmentId`, `OrderId`, `ShippingAddress`) — żaden typ DTO ani kod błędu przewoźnika nie przenika do `Application` ani `Domain`.

```csharp
using PcShop.Fulfillment.Domain.Identifiers;
using PcShop.Fulfillment.Domain.ValueObjects;

namespace PcShop.Fulfillment.Application.Ports;

public interface ICourierShippingPort
{
    /// <exception cref="UndeliverableAddressException">Kurier nie obsługuje podanego adresu lub kodu pocztowego.</exception>
    /// <exception cref="CourierIntegrationException">System kurierski jest niedostępny lub zwrócił błąd techniczny.</exception>
    Task<CourierDispatchConfirmation> DispatchShipmentAsync(
        ShipmentId shipmentId,
        OrderId orderId,
        ShippingAddress destination,
        CancellationToken cancellationToken = default);

    Task<CourierDeliveryStatus> GetDeliveryStatusAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default);

    Task CancelDispatchAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default);
}

public sealed record CourierDispatchConfirmation(
    string TrackingNumber,
    DateTimeOffset DispatchedAtUtc);

public sealed record CourierDeliveryStatus(
    string TrackingNumber,
    ShipmentDeliveryState State,
    DateTimeOffset? DeliveredAtUtc);
```

### 4.3. Tabela mapowania

| Obcy element (System kurierski) | Odpowiednik w modelu PcShop (`Fulfillment`) | Logika tłumaczenia w `CourierModelTranslator` |
|---|---|---|
| `ULICA_NR`, `KOD_POCZT` (np. `"31019"` bez myślnika), `MIEJSCOWOSC`, `KRAJ_ISO` (`"PL"`) | **`ShippingAddress`** *(Value Object)* | Przy wysyłce usuwa myślnik z kodu pocztowego (`"31-019"` → `"31019"`) i dopasowuje długość pola `ULICA_NR` do wymogu etykiety przewoźnika. Przy odczycie normalizuje dane do `ShippingAddress` (`^\d{2}-\d{3}$` dla `PL`, `Street <= 100`, `City <= 60`); błędne dane z API są zatrzymywane przez `InvalidPostalCodeException` / `InvalidShippingAddressException`. |
| `STATUS_PRZES` (`"NAD"`, `"W_DR"`, `"DOR"`, `"ZWR"`) | **`ShipmentDeliveryState`** (`Dispatched`, `InTransit`, `Delivered`, `Returned`) | Tłumaczy skrótowe kody tekstowe przewoźnika na słownik kontekstu `Realizacja`, wspierając przejścia *Wysłano zestaw* i *Dostarczono zestaw*; nieznany kod rzuca `CourierIntegrationException`. |
| `DATA_DOR` / `DATA_NAD` (`"20261219 1430"`, tekst w czasie lokalnym) | **`DateTimeOffset`** (UTC) | Parsuje łańcuch znaków przez `CultureInfo.InvariantCulture` ze strefą przewoźnika i konwertuje na jednoznaczny znacznik czasu w UTC. |
| `KOD_STAT = -203` (nieobsługiwana strefa doręczenia / błędny kod pocztowy) | **`UndeliverableAddressException`** | Zamienia magiczną liczbę na deterministyczny wyjątek biznesowy z naszego słownika; warstwa `Application` nie ponawia żądania, lecz zwraca błąd wymagający korekty adresu. |
| `KOD_STAT = -500` lub wyjątki transportowe (`TimeoutException`, `HttpRequestException`) | **`CourierIntegrationException`** | Zamyka błędy techniczne i sieciowe po stronie `HttpCourierAdapter`, oddzielając awarie przejściowe od błędów biznesowych. |
