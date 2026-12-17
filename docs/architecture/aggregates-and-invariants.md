# Obiekty Wartości i silnie typowane identyfikatory

---

## 1. Obiekty Wartości

| Obiekt Wartości | Kontekst | Opis |
|---|---|---|
| `Money` | Konfigurator Zestawów, Zamówienia, Płatności | Reprezentuje kwotę wraz z walutą; chroni przed ujemnymi kwotami, błędną precyzją i mieszaniem różnych walut. |
| `Quantity` | Magazyn | Reprezentuje nieujemną liczbę sztuk komponentu na stanie magazynowym lub w operacji rezerwacji. |
| `PowerDraw` | Konfigurator Zestawów | Reprezentuje moc w watach (pobór podzespołów lub moc znamionową zasilacza) oraz pozwala doliczyć zapas mocy. |
| `SocketType` | Konfigurator Zestawów | Reprezentuje znormalizowany typ gniazda procesora i płyty głównej do sprawdzania ich zgodności. |
| `MemoryType` | Konfigurator Zestawów | Reprezentuje znormalizowany standard pamięci RAM (np. DDR4, DDR5) do sprawdzania zgodności z płytą główną. |
| `ReservationPeriod` | Magazyn | Reprezentuje przedział czasu rezerwacji w UTC (początek i termin wygaśnięcia) oraz obsługuje wcześniejsze zakończenie rezerwacji. |
| `ShippingAddress` | Zamówienia, Realizacja | Grupuje dane adresowe dostawy w jeden spójny obiekt, walidując format pól (m.in. kod pocztowy dla Polski). |

---

## 2. Specyfikacja Obiektów Wartości

| Nazwa | Składowe (typ) | Twarde reguły samowalidacji | Przykładowa operacja zwracająca nową instancję |
|---|---|---|---|
| **`Money`** | `Amount` (`decimal`)<br>`Currency` (`string`) | `Amount < 0` → `InvalidMoneyAmountException`<br>`Amount` z więcej niż 2 miejscami po przecinku (np. `19.999`) → `InvalidMoneyAmountException`<br>`Currency` po `Trim().ToUpperInvariant()` inna niż dokładnie 3 litery A–Z (`null`, `""`, `"zł"`, `"PL1"`) → `InvalidCurrencyException`<br>`Add` dla różnych walut → `CurrencyMismatchException` | `Add(Money other)`<br>`Money.Of(1299.99, "PLN").Add(Money.Of(19.99, "PLN"))` → nowe `Money(1319.98, "PLN")`; oba operandy bez zmian |
| **`Quantity`** | `Value` (`int`) | `Value < 0` → `InvalidQuantityException`<br>`Subtract`, którego wynik byłby ujemny → `InsufficientQuantityException`<br>Zero jest dozwolone | `Subtract(Quantity other)`<br>`Quantity.Of(5).Subtract(Quantity.Of(2))` → `Quantity(3)`<br>`Quantity.Of(1).Subtract(Quantity.Of(2))` → `InsufficientQuantityException` |
| **`PowerDraw`** | `Watts` (`int`) | `Watts < 0` → `InvalidPowerDrawException`<br>`Watts > 3000` (granica kontroli błędnych danych z katalogu) → `InvalidPowerDrawException`<br>zapas poza zakresem 0–100 % → `InvalidPowerDrawException`<br>`0` jest dozwolone | `Add(PowerDraw other)` oraz `WithHeadroom(int percent)`<br>procesor 125 W + karta graficzna 320 W = `PowerDraw(445)`<br>`.WithHeadroom(20)` → `PowerDraw(534)` (zaokrąglenie w górę) |
| **`SocketType`** | `Value` (`string`, znormalizowany) | wejście po usunięciu spacji i myślników oraz zamianie na wielkie litery musi pasować do `^[A-Z0-9]{3,12}$`, inaczej (`null`, `""`, `"A"`, `"AM 5!"`) → `InvalidSocketTypeException` | `SocketType.Parse(string raw)`<br>`Parse(" am5 ")` → `SocketType("AM5")`, `Parse("LGA 1700")` → `SocketType("LGA1700")`<br>Brak arytmetyki, więc nową instancję zwraca fabryka z normalizacją. Zgodność to `IsCompatibleWith(other)` (równość wartości). |
| **`MemoryType`** | `Value` (`string`, znormalizowany) | wejście po usunięciu spacji i myślników oraz zamianie na wielkie litery musi pasować do `^DDR[1-9]$` (np. `DDR4`, `DDR5`), inaczej (`null`, `""`, `"RAM"`, `"DDR"`) → `InvalidMemoryTypeException` | `MemoryType.Parse(string raw)`<br>`Parse(" ddr5 ")` → `MemoryType("DDR5")`<br>Tak jak `SocketType`: brak arytmetyki, więc nową instancję zwraca fabryka z normalizacją. Zgodność to `IsCompatibleWith(other)`. |
| **`ReservationPeriod`** | `ReservedAt` (`DateTimeOffset`, UTC)<br>`ExpiresAt` (`DateTimeOffset`, UTC) | Data spoza UTC (`Offset != 0`), koniec przed początkiem (`ExpiresAt < ReservedAt`), czas trwania `<= 0` w `Start` lub moment zakończenia przed początkiem (`now < ReservedAt`) w `EndedAt` → `InvalidReservationPeriodException` | `EndedAt(now)`<br>Rezerwacja `10:00–10:15`:<br>• `EndedAt(10:07)` → nowy okres `10:00–10:07` (anulowana wcześniej)<br>• `EndedAt(10:20)` → bez zmian `10:00–10:15` (już wygasła) |
| **`ShippingAddress`** | `Street` (`string`)<br>`PostalCode` (`string`)<br>`City` (`string`)<br>`CountryCode` (`string`) | `Street`, `PostalCode`, `City` puste lub same spacje po `Trim()` → `InvalidShippingAddressException`<br>`Street` > 100 znaków, `City` > 60 znaków → `InvalidShippingAddressException`<br>`CountryCode` inny niż 2 litery A–Z → `InvalidShippingAddressException`<br>dla `PL` kod pocztowy inny niż `^\d{2}-\d{3}$` → `InvalidPostalCodeException` | `WithStreet(string newStreet)`<br>`("ul. Floriańska 12", "31-019", "Kraków", "PL").WithStreet("ul. Grodzka 5")` → nowy adres, pozostałe pola bez zmian; wymiana całego obiektu zamiast edycji pola |

Uwaga do **`ReservationPeriod`**: obiekt pilnuje wyłącznie przedziału czasu w UTC (`ReservedAt`, `ExpiresAt`) i nie przechowuje flagi statusu (np. aktywna / anulowana). O tym, czy rezerwacja jeszcze trwa, decyduje porównanie z bieżącym czasem (`now < ExpiresAt`), a za faktyczne zwolnienie zablokowanych sztuk odpowiada agregat `StockItem` (przenosi je z puli zarezerwowanej z powrotem do dostępnej).

## 3. Silnie typowane identyfikatory

| Id | Należy do | Kontekst |
|---|---|---|
| `CustomerId` | Klient (identyfikator odwołania używany w `ComputerSet` i `Order`) | – |
| `ComponentId` | Komponent (odwołanie do podzespołu w `ComputerSet` i `StockItem`) | Konfigurator Zestawów |
| `ComputerSetId` | agregat **Zestaw** (`ComputerSet`) | Konfigurator Zestawów |
| `StockItemId` | agregat **Pozycja magazynowa** (`StockItem`) | Magazyn |
| `ReservationId` | encja Rezerwacja wewnątrz Pozycji magazynowej (`Reservation`) | Magazyn |
| `OrderId` | agregat **Zamówienie** (`Order`) | Zamówienia |
| `PaymentId` | agregat **Płatność** (`Payment`) | Płatności |
| `AssemblyId` | agregat **Montaż** (`Assembly`) | Realizacja |
| `ShipmentId` | agregat **Wysyłka** (`Shipment`) | Realizacja |

Dziewięć typów: 6 agregatów (`ComputerSetId`, `StockItemId`, `OrderId`, `PaymentId`, `AssemblyId`, `ShipmentId`) oraz `ComponentId`, `ReservationId`, `CustomerId`.
