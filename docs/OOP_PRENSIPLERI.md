# Nesne yönelimli programlama

| İlke | Kaynak ve somut davranış |
| --- | --- |
| Sınıf ve nesne | Domain içindeki `Order` her masa siparişi için ayrı durum, zaman ve kalemler tutar. |
| Kapsülleme | `Order.cs` içinde durum, ödeme ve kapanış dışarıdan atanamaz. `Pay` tüm koşulları doğruladıktan sonra kapatır. `OrderItem.cs` ürünün birim fiyatını kopyalar. |
| Arayüz ayrımı | Business içindeki `Orders.cs` üç ayrı sözleşme sunar. Mutfak yalnızca `IKitchenService` üzerinden listeleme ve hazırlama işlemlerine erişebilir. |
| Kalıtım ve çok biçimlilik | `OrderWorkflow` ve `DashboardService` zaman için soyut `TimeProvider` kullanır. Üretimde sistem saati, testte `TestClock.GetUtcNow()` aynı çağrıya farklı zamanlar döndürür. |
| Genel koleksiyonlar | `Order` içinde `List<OrderItem>` kullanılır, kullanıcıya salt okunur koleksiyon açılır. Servisler `IReadOnlyList<T>` döndürür. |
| İstisnalar | `OrderRuleException`, `InvalidOperationException` sınıfından türetilir. `RestaurantStore` kural ve SQLite hatalarını `BusinessException` olarak iletir, özgün hatayı saklar. |
| Sorumluluk ayrımı | Domain geçişleri, Data şema ve saklamayı, Business kullanım senaryolarını yönetir. Formlar servis sözleşmelerini kullanacak. |

```mermaid
classDiagram
    IOrderService <|.. OrderWorkflow
    IKitchenService <|.. OrderWorkflow
    IPaymentService <|.. OrderWorkflow
    OrderWorkflow --> Order
    Order "1" *-- "0..*" OrderItem
    OrderWorkflow --> TimeProvider
    DashboardService --> TimeProvider
    TimeProvider <|-- TestClock
```

Nakit ve kart aynı yerel kayıt işleminden geçer. Ödeme şekli `PaymentMethod` ile gösterilir.
