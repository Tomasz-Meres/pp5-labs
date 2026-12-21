# Architektoniczne funkcje przystosowania (Fitness Functions) — PcShop

---

## 1. Statyczni strażnicy architektury i autonomii mikroserwisów (FF-01 .. FF-05)

| ID | Nazwa strażnika | Zakres (Warstwa / Przestrzeń nazw) | Reguła weryfikowalna (Predykat techniczny) | Jaki błąd AI / programisty zatrzymuje? | Narzędzie weryfikacji |
|---|---|---|---|---|---|
| **FF-01** | **Czystość technologiczna warstwy Domain** | `PcShop.Configurator.Domain`, `PcShop.Ordering.Domain`, `PcShop.Inventory.Domain`, `PcShop.Fulfillment.Domain`, `PcShop.Payments.Domain` | Żaden typ w żadnym assembly `PcShop.*.Domain` nie może posiadać zależności (`HaveDependencyOnAny`) od przestrzeni nazw: `PcShop.*.Application`, `PcShop.*.Infrastructure`, `PcShop.*.Presentation`, `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`, `System.Net.Http`, `System.Text.Json`, `Confluent.Kafka`, `RabbitMQ.Client`. Projekt `*.Domain.csproj` ma zero zewnętrznych pakietów NuGet i zero `<ProjectReference>`. | Agent AI dodaje atrybuty EF Core (`[Table]`, `[Column]`), `HttpStatusCode` do `DomainException` albo `JsonPropertyName` bezpośrednio do klas agregatów (`ComputerSet`, `StockItem`, `Order`) zamiast umieścić mapowanie w `*.Infrastructure` i `*.Presentation`. | `NetArchTest.Rules` (xUnit — `CleanArchitectureGuardTests`) |
| **FF-02** | **Enkapsulacja niezmienników w rdzeniu domeny i Value Objects** | `PcShop.Configurator.Domain` (`ComputerSet`, `SetComponent`), wszystkie `PcShop.*.Domain.ValueObjects` (`Money`, `PowerDraw`, `SocketType`, `MemoryType`, `Quantity`, `ReservationPeriod`, `ShippingAddress`) oraz `PcShop.Inventory.Domain` (`StockItem`, `Reservation`) | Żadna klasa ani rekord we wskazanym zakresie nie może posiadać właściwości z publicznym mutowalnym setterem (`PropertyInfo.SetMethod` z `IsPublic == true`, z wyłączeniem `init`-only setterów oznaczonych modyfikatorem `IsExternalInit`). Chroni to bezpośrednio niezmienniki **I1–I6** oraz wsparcie dla **I7** (`ComputerSet.EnsureOrderable()` i cofanie stanu `Validated` przy mutacji składu), niezmiennik **I8** w `StockItem` oraz samowalidację i niemutowalność wszystkich 7 Value Objects z Lab 2. | Agent AI generuje anemiczny model z `public ComputerSetState State { get; set; }` lub `public decimal Amount { get; set; }`, pozwalając kontrolerowi lub serwisowi ręcznie ustawić `set.State = ComputerSetState.Validated` z pominięciem reguł `SocketRule`, `MemoryTypeRule`, `SingleKindRule` i `PowerSupplyRule` albo nadpisać stan magazynu w `StockItem` z naruszeniem `I8`. | `System.Reflection` + `NetArchTest.Rules` (xUnit — `CleanArchitectureGuardTests`) |
| **FF-03** | **Izolacja warstwy Application i hermetyzacja CQRS** | `PcShop.Configurator.Application`, `PcShop.Ordering.Application`, `PcShop.Inventory.Application`, `PcShop.Fulfillment.Application`, `PcShop.Payments.Application` | 1. Żaden typ w `PcShop.*.Application` nie może mieć zależności od `PcShop.*.Infrastructure` ani `PcShop.*.Presentation`.<br>2. Wszystkie typy w `PcShop.*.Application` o nazwie kończącej się na `CommandHandler` lub `QueryHandler` muszą spełniać predykat `AreNotPublic()` oraz `BeSealed()` (`internal sealed`). | Kontroler lub serwis aplikacyjny (np. `ComputerSetService`) wstrzykuje bezpośrednio `DbContext` albo konkretne repozytorium SQL zamiast portu (`IComputerSetRepository`, `IStockItemRepository`, `IOrderRepository`), albo agent AI wystawia handlery CQRS jako `public`, umożliwiając dziedziczenie po nich i omijanie warstwy kontraktów. | `NetArchTest.Rules` (xUnit — `CleanArchitectureGuardTests`) |
| **FF-04** | **Szczelność granicy Anti-Corruption Layer (System kurierski)** | `PcShop.Fulfillment.Infrastructure.Acl` oraz granica wobec `PcShop.Fulfillment.Application` i `PcShop.Fulfillment.Domain` | 1. Wszystkie typy w przestrzeni nazw `PcShop.Fulfillment.Infrastructure.Acl` — w szczególności obce kontrakty (`PRZESYLKA_ZLEC_DTO`, `PRZESYLKA_ODP_DTO`), translator (`CourierModelTranslator`), adapter komunikacyjny (`HttpCourierAdapter`) oraz fasada (`CourierShippingAcl`) — muszą spełniać `AreNotPublic()` (`internal`).<br>2. Żaden typ w `PcShop.Fulfillment.Domain` ani `PcShop.Fulfillment.Application` (w tym port `ICourierShippingPort` oraz rekordy `CourierDispatchConfirmation`, `CourierDeliveryStatus`) nie może mieć zależności od `PcShop.Fulfillment.Infrastructure.Acl` ani od typów kończących się na `_DTO`. | Agent AI zwraca surowy obiekt `PRZESYLKA_ODP_DTO` z portu `ICourierShippingPort`, przekazuje obce pola (`ULICA_NR`, `KOD_POCZT`, `STATUS_PRZES`) zamiast Value Objectu `ShippingAddress` i wyliczenia `ShipmentDeliveryState`, albo wprowadza magiczne kody `KOD_STAT == -203` bezpośrednio do `ShipmentService` zamiast wyjątku `UndeliverableAddressException`. | `NetArchTest.Rules` (xUnit — `CleanArchitectureGuardTests`) |
| **FF-05** | **Izolacja pomiędzy mikroserwisami w kodzie i bazie danych** | Wszystkie 5 mikroserwisów w `src/Services/*` (`PcShop.Configurator.*`, `PcShop.Ordering.*`, `PcShop.Inventory.*`, `PcShop.Fulfillment.*`, `PcShop.Payments.*`) oraz schematy SQL (`configurator`, `ordering`, `inventory`, `fulfillment`, `payments`) | 1. **Kod:** żaden projekt ani typ w `PcShop.<SerwisA>.*` nie może posiadać `<ProjectReference>` ani zależności (`HaveDependencyOnAny`) od przestrzeni nazw innego mikroserwisu `PcShop.<SerwisB>.*` (komunikacja wyłącznie przez jawne kontrakty HTTP/OpenAPI lub zdarzenia).<br>2. **Baza danych:** każdy mikroserwis operuje wyłącznie na własnym schemacie/bazie; zapytanie kontrolne na `sys.foreign_keys` (klucze obce między różnymi schematami) musi zwracać `0` wierszy, a w zapytaniach SQL/EF Core obowiązuje zakaz złączeń `JOIN` pomiędzy schematami różnych mikroserwisów. | Zatrzymuje próby dodania `<ProjectReference>` między serwisami w solucji `PcShop.slnx` oraz łączenia tabel (`ordering.Orders` ↔ `inventory.StockItems`) przez `JOIN` lub klucz obcy, blokując powstanie rozproszonego monolitu. | `NetArchTest.Rules` (xUnit — `CleanArchitectureGuardTests`) + skrypt kontrolny SQL (`sys.foreign_keys`) w CI |

> **Uwagi odnośnie spójności:**
> * **Selektywny zakres `FF-02`:** Zgodnie z klasyfikacją poddomen w `docs/architecture/context-map.md`, konteksty wspierające/generyczne (`Ordering`, `Fulfillment`, `Payments`) wykorzystują lekki model (*Transaction Script / Active Record*), dlatego zakaz `public set` nie jest narzucany globalnie na ich encje. Obowiązuje natomiast bezwzględnie w rdzeniu `Configurator`, w agregacie `StockItem` (niezmiennik `I8`) oraz we wszystkich `ValueObjects` w całej solucji. W przypadku awansu `Order` do małego agregatu zostanie on dopisany do zakresu `FF-02`.

---

## 2. Dynamiczne funkcje przystosowania (FF-06 .. FF-07)

| ID | Nazwa i typ funkcji | Chroniona granica / Zakres | Reguła weryfikowalna / Próg akceptacji (SLO) | Kiedy się uruchamia i co zatrzymuje? | Narzędzie weryfikacji |
|---|---|---|---|---|---|
| **FF-06** | **Zgodność kontraktowa HTTP z OpenAPI 3.1**<br>*(Atomowa + Dynamiczna + Wyzwalana)* | Granica HTTP mikroserwisu `PcShop.Inventory.Presentation` (`/api/v1/inventory/*`) wobec specyfikacji `docs/contracts/openapi-inventory.yaml` | **100 %** żądań i odpowiedzi wszystkich 4 endpointów (`POST /api/v1/inventory/availability-checks`, `POST /api/v1/inventory/reservations`, `GET /api/v1/inventory/reservations/{reservationId}`, `POST /api/v1/inventory/reservations/{reservationId}/releases`) — w tym kody statusu (`200`, `201`, `400`, `404`, `409`, `422`, `503`), wymagane pola JSON, ograniczenia Value Objects (`Quantity`, `ReservationPeriod` w UTC) oraz struktura błędów `application/problem+json` z polem `errorCode` — musi być zgodne ze schematami JSON Schema w `openapi-inventory.yaml`. | Uruchamiana w potoku CI przy każdym Pull Requeście przed zbudowaniem obrazu Docker. Naruszenie kontraktu przerywa build i blokuje publikację niezgodnej wersji usługi. | Testy integracyjne / kontraktowe (`WebApplicationFactory<Program>`, xUnit) + linter `Spectral` |
| **FF-07** | **Wydajność, niezawodność i idempotentność na granicy sieci**<br>*(Holistyczna + Dynamiczna + Ciągła)* | Komunikacja synchroniczna `PcShop.Ordering` → `PcShop.Inventory` (`POST /api/v1/inventory/reservations` oraz `POST /api/v1/inventory/reservations/{reservationId}/releases`) | Dla synchronicznych operacji rezerwacji i zwalniania rezerwacji:<br>• czas odpowiedzi **`p95 < 400 ms`**,<br>• odsetek błędów HTTP **`5xx < 0,5 %`** w oknie 5-minutowym,<br>• **`0`** zduplikowanych rezerwacji oraz **`0`** podwójnych zwolnień puli przy ponowieniu żądania z tym samym nagłówkiem `Idempotency-Key`. | Monitorowana ciągle na działającym systemie (telemetria SLO) oraz sprawdzana w testach obciążeniowych i integracyjnych w CI. Przekroczenie progu wyzwala alert SLO oraz bezpiecznik (*Circuit Breaker*). | OpenTelemetry + Prometheus, testy obciążeniowe `k6` oraz testy integracyjne xUnit |

---

## 3. Rozmieszczenie strażników architektury (FF-01 .. FF-07)

```mermaid
flowchart TB
    subgraph ModOrd ["Mikroserwis Ordering (PcShop.Ordering.*)"]
        direction TB
        ORD_PRES["<b>Presentation</b> (Kontrolery REST)<br/><i>FF-03: nie jest referowana przez Application ani Domain</i>"]
        ORD_APP["<b>Application</b> (Use Cases CQRS, Porty wyjściowe)<br/><i>FF-03: *CommandHandler / *QueryHandler są internal sealed;<br/>nie zna Infrastructure</i>"]
        ORD_DOM["<b>Domain</b> (Order, Value Objects: Money, ShippingAddress)<br/><i>FF-01: ZERO zależności od EF Core, ASP.NET, HTTP, JSON, Kafka/RabbitMQ</i><br/><i>FF-02: ZERO public set na Value Objects</i>"]
        subgraph ORD_INFRA ["Infrastructure (Adaptery wyjściowe)"]
            ORD_REPO["<b>SqlOrderRepository + OrderingDbContext</b><br/>baza / schemat: ordering.*"]
            ORD_HTTP["<b>HttpInventoryAdapter (HttpClient)</b><br/>adapter portu magazynu"]
        end
        ORD_PRES --> ORD_APP
        ORD_APP --> ORD_DOM
        ORD_REPO --> ORD_APP
        ORD_REPO --> ORD_DOM
        ORD_HTTP --> ORD_APP
    end

    subgraph ModInv ["Autonomiczny Mikroserwis Inventory (PcShop.Inventory.*)"]
        direction TB
        INV_CONTRACT["<b>Publiczny kontrakt sieciowy: OpenAPI 3.1</b><br/>docs/contracts/openapi-inventory.yaml<br/>POST /api/v1/inventory/availability-checks<br/>POST /api/v1/inventory/reservations<br/>GET /api/v1/inventory/reservations/{reservationId}<br/>POST /api/v1/inventory/reservations/{reservationId}/releases<br/><i>FF-06: 100% zgodności z openapi-inventory.yaml</i><br/><i>FF-07: SLO p95 &lt; 400 ms, 5xx &lt; 0,5%, 0 duplikatów (Idempotency-Key)</i>"]
        INV_INTERNAL["<b>Wnętrze mikroserwisu Inventory</b><br/>InventoryDbContext (baza / schemat: inventory.*)<br/>Domain: StockItem, Reservation, Quantity, ReservationPeriod<br/><i>FF-01: czystość Domain</i><br/><i>FF-02: ZERO public set (ochrona I8)</i>"]
        INV_CONTRACT --> INV_INTERNAL
    end

    subgraph ModFul ["Granica ACL w mikroserwisie Fulfillment (PcShop.Fulfillment.*)"]
        direction TB
        FUL_CORE["<b>Application / Domain</b><br/>Port: ICourierShippingPort<br/>Model: ShippingAddress, ShipmentDeliveryState<br/><i>FF-01, FF-03, FF-04: brak zależności od Infrastructure.Acl i *_DTO</i>"]
        FUL_ACL["<b>PcShop.Fulfillment.Infrastructure.Acl</b><br/>CourierShippingAcl, CourierModelTranslator, HttpCourierAdapter<br/><i>FF-04: wszystkie typy ACL oraz PRZESYLKA_ZLEC_DTO /<br/>PRZESYLKA_ODP_DTO są internal i nie wyciekają do Application/Domain</i>"]
        FUL_ACL -->|"implementuje ICourierShippingPort"| FUL_CORE
    end

    EXT_COURIER["<b>System kurierski</b><br/>(zewnętrzny system przewoźnika)"]

    ORD_HTTP -->|"DOZWOLONE (FF-05, FF-06, FF-07):<br/>komunikacja przez kontrakt HTTP / OpenAPI z kontrolą SLO"| INV_CONTRACT
    ORD_REPO -.->|"ZABRONIONE (FF-05):<br/>brak referencji w kodzie między serwisami<br/>oraz zero FK/JOIN między bazami ordering i inventory"| INV_INTERNAL
    FUL_ACL <-->|"żądanie: PRZESYLKA_ZLEC_DTO<br/>odpowiedź: PRZESYLKA_ODP_DTO"| EXT_COURIER

    style ORD_DOM fill:#e6ffe6,stroke:#2d862d,color:#000
    style ORD_APP fill:#cce6ff,stroke:#0066cc,color:#000
    style ORD_PRES fill:#f2f2f2,stroke:#666,color:#000
    style ORD_INFRA fill:#fff0b3,stroke:#cc9900,color:#000
    style INV_CONTRACT fill:#ccf2cc,stroke:#1f601f,color:#000
    style INV_INTERNAL fill:#ffe6e6,stroke:#cc0000,color:#000
    style FUL_CORE fill:#cce6ff,stroke:#0066cc,color:#000
    style FUL_ACL fill:#fff0b3,stroke:#cc9900,color:#000
    style EXT_COURIER fill:#f9f0ff,stroke:#722ed1,color:#000
```