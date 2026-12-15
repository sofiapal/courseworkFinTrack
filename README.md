# FinTrack — Система обліку особистих фінансів

Веб-додаток обліку особистих фінансів, побудований на **ASP.NET Core MVC (.NET)** із використанням **Entity Framework Core + SQLite**, розроблений із застосуванням підходу **TDD** та покритий модульними (**xUnit + Moq**) й наскрізними UI-тестами (**Selenium WebDriver + Page Object Model**).

---

## Технологічний стек

- **Backend / Web:** ASP.NET Core MVC (Razor Views, Bootstrap 5)
- **ORM / База даних:** Entity Framework Core + SQLite (`fintrack.db`)
- **Модульне тестування:** xUnit, Moq, Coverlet (`XPlat Code Coverage`)
- **E2E UI-тестування:** Selenium WebDriver, ChromeDriver (Headless Chromium), Page Object Model (POM)

---

## Структура проєкту

```text
FinTrack/
├── FinTrack.sln
├── src/
│   └── FinTrack.Web/
│       ├── Controllers/          # Home, Accounts, Categories, Transactions
│       ├── Data/                 # FinTrackDbContext, DbInitializer
│       ├── Models/               # Account, Category, Transaction, ViewModels, OperationResult
│       ├── Repositories/         # IAccountRepository, ICategoryRepository, ITransactionRepository
│       ├── Services/             # AccountService, CategoryService, TransactionService, DashboardService
│       └── Views/                # Razor-представлення з data-testid атрибутами
├── tests/
│   ├── FinTrack.UnitTests/       # 40 модульних тестів (AAA, xUnit + Moq)
│   └── FinTrack.SeleniumTests/   # 12 E2E UI-сценаріїв (WebServerFixture + POM)
└── docs/
    ├── diagrams/                 # ER, архітектура, TDD цикл (.png + .mmd)
    ├── screenshots/              # Скріншоти UI, Selenium та консольних звітів
    └── REPORT_NOTES.md           # Аналітичні нотатки до звіту курсової роботи
```

---

## Основні можливості

- **Рахунки:** створення, редагування та видалення рахунків (`Card`, `Cash`, `Savings`) у валютах `UAH`, `USD`, `EUR` із контролем невід'ємного балансу.
- **Категорії та бюджети:** поділ на доходи й витрати, унікальність назв (case-insensitive), місячні ліміти витрат.
- **Транзакції:** автоматичний перерахунок та відкат балансу рахунку при створенні, редагуванні й видаленні операцій, захист від овердрафту, попередження `BudgetWarning` при перевищенні місячного ліміту, багатокритеріальна фільтрація.
- **Дашборд:** зведені KPI (загальний баланс, місячні доходи/витрати, чистий грошовий потік), прогрес-бари бюджетів і останні транзакції.

---

## Команди запуску

### 1. Збірка всього рішення
```bash
dotnet build FinTrack.sln
```

### 2. Запуск веб-додатку
```bash
dotnet run --project src/FinTrack.Web
```
Після запуску додаток доступний за адресою, вказаною у консолі (або з явним портом `--urls "http://127.0.0.1:5050"`). База даних SQLite створюється та наповнюється початковими тестовими даними автоматично через `DbInitializer`.

### 3. Запуск модульних тестів та збір покриття
```bash
dotnet test tests/FinTrack.UnitTests --verbosity normal
dotnet test tests/FinTrack.UnitTests --collect:"XPlat Code Coverage"
```
Очікуваний результат: **40/40 Passed**.

### 4. Запуск E2E Selenium-тестів
> Потрібні встановлені `chromium` (`/usr/bin/chromium`) та `chromedriver` (`/usr/bin/chromedriver`).

```bash
dotnet test tests/FinTrack.SeleniumTests --verbosity normal
```
Очікуваний результат: **12/12 Passed** (автоматично піднімає ізольований веб-сервер з тимчасовою БД у `/tmp/fintrack_selenium_*.db` і зберігає скріншоти в `docs/screenshots/`).
