# Архитектура PharmaWarehouse

## Целевая зависимость проектов

```text
WindowsFormsApp1 (WinForms) ---> PharmaWarehouse.Application ---> PharmaWarehouse.Domain
			 |                              ^
			 +----> Infrastructure.Access -+

PharmaWarehouse.Application.Tests ---> Application, Domain
```

Зависимости направлены внутрь. Domain не ссылается на UI, Access, OleDb или WinForms. Application зависит от Domain и описывает сценарии и порты. Infrastructure.Access реализует порты для MS Access. WinForms связывает реализации и сценарии в `Program.Main` и передаёт application-сервис формам.

## Реализованные вертикальные срезы: заказы, каталог, склад, продажи, авторизация и схема

- `PharmaWarehouse.Domain`: неизменяемые позиции заказа, проверка черновика и допустимые переходы статусов.
- `PharmaWarehouse.Application`: `IOrderService`, `ICatalogService`, `ISupplierService`, `IBatchService`, `IInventoryAlertService`, `ISalesReportingService`, `IAuthenticationService` и `ITableSchemaService`; порты репозиториев и хеширования паролей; типизированные команды и модели чтения. Сервисы каталога валидируют команды административного CRUD; складской сервис задаёт 30-дневное окно предупреждений; reporting-сервис нормализует включительный диапазон дат; authentication-сервис валидирует регистрацию и всегда назначает роль `user`.
- `PharmaWarehouse.Infrastructure.Access`: соединения с Access, `AccessDatabaseInitializer` и реализации репозиториев заказов, каталога, поставщиков, партий, предупреждений, продаж, пользователей и пользовательских таблиц. Создание схемы записывает последовательные версии миграций. Новые пароли хешируются PBKDF2-SHA256 без поддержки прежнего SHA-256 формата. Чтение и агрегирование данных изолировано здесь; создание заказа и распределение по партиям выполняются в одной транзакции, а обновление партий и препаратов проверяет исходные значения.
- `WindowsFormsApp1`: composition root связывает реализации и application-сервисы; формы не выполняют SQL или вызовы OleDb. Конструктор таблиц получает `ITableSchemaService`, а путь базы инициализатору передаёт composition root.
- `PharmaWarehouse.Application.Tests`: проверки сценариев заказов, каталога, поставщиков, партий, предупреждений, отчётности, входа/регистрации и управления схемой без WinForms и реальной БД.

Создание заказа получает текущую дату через `IClock`. Редактирование принимает дату, переданную администратором, в том числе будущую.

## Что осталось до полной Clean Architecture

Рефакторинг ещё не завершён: следует проверить оставшиеся направления ссылок, обработку ошибок и устойчивые бизнес-инварианты, которые могут перейти из Application в Domain. Для Access-изменений схемы нужны интеграционные проверки на временной копии базы.
