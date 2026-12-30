# SportHub

Веб-додаток для бронювання спортивних залів і секцій. Курсова робота з дисципліни
«Документування програмного забезпечення та шаблони проектування», варіант 1.
Виконала: Бабій Ольга Андріївна.

## Можливості

- каталог залів, секцій і тренерів із фільтрами;
- бронювання залу або місця в секції, розрахунок вартості, тестова оплата;
- особистий кабінет: історія, профіль із фото, абонементи, персональні пропозиції;
- картки клієнтів, бонусні бали, сповіщення;
- адмін-частина: довідники, клієнти, бронювання, налаштування, статистика.

## Як запустити

Потрібен лише [.NET SDK 9](https://dotnet.microsoft.com/download/dotnet/9.0). СУБД встановлювати не треба.

1. Завантажте проєкт і перейдіть у його папку:

   ```
   git clone https://github.com/wmrrrr/sporthub.git
   cd sporthub
   ```

2. Запустіть застосунок:

   ```
   dotnet run --project src/SportHub.Web
   ```

3. Відкрийте <http://localhost:5126>. Документація REST API: <http://localhost:5126/swagger>.

Під час першого запуску створюється файл `src/SportHub.Web/sporthub.db` з демонстраційними даними.
Щоб почати з чистої бази, зупиніть застосунок і видаліть цей файл.

### Демонстраційні акаунти

| Роль | Пошта | Пароль |
|---|---|---|
| Адміністратор | admin@sporthub.test | Admin123! |
| Клієнт | client@sporthub.test | Client123! |

Акаунти призначені лише для локальної демонстрації. Перед розгортанням у мережі змініть їх у `DbSeeder.cs`.

## Тести

```
dotnet test
```

## Структура

| Проєкт | Відповідальність |
|---|---|
| `src/SportHub.Domain` | сутності, бізнес-правила, більшість GoF-шаблонів |
| `src/SportHub.Application` | сценарії використання, фасад бронювання, спостерігачі |
| `src/SportHub.Infrastructure` | EF Core і SQLite, платіжний адаптер, хешування паролів |
| `src/SportHub.Web` | REST API, фонові задачі, веб-інтерфейс (`wwwroot`) |
| `tests/SportHub.Tests` | модульні та інтеграційні тести |

## GoF-шаблони

| Шаблон | Де шукати |
|---|---|
| Factory Method | `Domain/Subscriptions/SubscriptionCreators.cs` |
| Builder | `Domain/Bookings/BookingBuilder.cs` |
| Adapter | `Infrastructure/Payments/AcquiringPaymentAdapter.cs` |
| Decorator | `Domain/Pricing/PriceComponents.cs` |
| Facade | `Application/Bookings/BookingFacade.cs` |
| Strategy | `Domain/Pricing/CardPricingStrategies.cs` |
| State | `Domain/Bookings/States/BookingState.cs` |
| Observer | `Domain/Events/ClubEvents.cs`, `Application/Notifications/Observers.cs` |
| Chain of Responsibility | `Domain/Bookings/Validation/BookingValidation.cs` |
| Template Method | `Domain/Notifications/NotificationTemplates.cs` |

## Обмеження

- Оплата тестова: `ExternalAcquiringClient` імітує банк і не списує гроші.
- Сповіщення надходять у кабінет, а не електронною поштою.
- Схема БД створюється через `EnsureCreated`, тому після зміни моделі файл БД потрібно створити заново.
