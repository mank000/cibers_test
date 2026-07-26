# CIBERS Project Management

Тестовое приложение для управления проектами, сотрудниками, задачами и
документами.

## Реализованные возможности

- создание, просмотр, изменение и удаление проектов и сотрудников;
- связь многие-ко-многим между проектами и сотрудниками;
- фильтрация и сортировка проектов;
- пятишаговый мастер создания проекта;
- серверный AJAX-поиск руководителя и исполнителей;
- drag-and-drop загрузка документов;
- создание, просмотр, изменение, удаление и фильтрация задач;
- статусы задач `ToDo`, `InProgress` и `Done`;
- авторизация через ASP.NET Core Identity;
- разграничение доступа для директора, менеджера проекта и сотрудника;
- демонстрационные данные, unit-тесты и ролевой smoke-тест.

## Стек

- .NET / ASP.NET Core Web API `10.0`
- Entity Framework Core и провайдер SQLite `10.0.10`
- ASP.NET Core Identity Entity Framework Core `10.0.10`
- Microsoft.AspNetCore.OpenApi `10.0.10`
- Microsoft.OpenApi `2.7.5`
- SQLitePCLRaw.bundle_e_sqlite3 `2.1.12`
- Vue `3.5.x`
- Vite `7.3.x` и `@vitejs/plugin-vue` `6.0.x`

Точные зафиксированные версии backend-пакетов находятся в
`cibers_test.csproj`, frontend-пакетов — в `frontend/package-lock.json`.

## Требования

Для локального запуска необходимы:

- .NET SDK `10.0`;
- Node.js с npm;
- Git — только для клонирования репозитория.

Отдельно устанавливать SQLite или создавать базу вручную не требуется.

## Клонирование и запуск

```bash
git clone <repository-url>
cd cibers_test

dotnet restore

cd frontend
npm install
cd ..

bash scripts/build-frontend.sh
dotnet run --launch-profile http
```

Откройте `http://localhost:5226`.

Vue-клиент собирается в `wwwroot` и раздаётся тем же ASP.NET-приложением.
Отдельный frontend-сервер для обычного запуска не нужен.

После изменения Vue-кода пересоберите клиент:

```bash
bash scripts/build-frontend.sh
```

Скрипт использует временную директорию без символа `#`, поскольку Vite
может некорректно обрабатывать такой символ в полном пути проекта.

## База данных и демонстрационные данные

В качестве хранилища используется SQLite. Файл `cibers.db` создаётся
автоматически и не хранится в Git. При запуске приложение применяет все
EF Core migrations из каталога `Migrations`.

При запуске приложение автоматически применяет миграции и в окружении
Development создаёт директора:

- email: `director@cibers.local`
- пароль: `ChangeMe123!`

Также создаются демонстрационные сотрудники, три проекта и шесть задач.
Доступны два дополнительных аккаунта:

- менеджер проекта: `manager@cibers.local` / `Manager123!`
- сотрудник: `developer@cibers.local` / `Employee123!`

Демонстрационный seeder идемпотентный: повторный запуск не создаёт
дубликаты.

Демонстрационные данные можно отключить переменной окружения:

```bash
SeedDemoData=false dotnet run --launch-profile http
```

Путь к другой SQLite-базе можно передать без изменения исходников:

```bash
ConnectionStrings__DefaultConnection="Data Source=custom.db" \
dotnet run --launch-profile http
```

Перед реальным развёртыванием замените демонстрационные пароли в
`appsettings.Development.json` или передайте настройки через переменные
окружения.

## Архитектура

Проект разделён на три логических уровня:

```text
Frontend / Controllers → Services → AppDbContext / SQLite
```

- `frontend` и `Controllers` — представление и HTTP API;
- `Services` — бизнес-логика приложения;
- `Data`, `Models` и `Migrations` — модель и доступ к данным.

DTO из каталога `Dtos` отделяют HTTP-контракты от EF Core entities.

## Структура проекта

```text
Controllers/    Web API controllers
Data/           DbContext и seeders
Dtos/           модели запросов и ответов API
Migrations/     EF Core migrations
Models/         сущности базы данных
Security/       названия ролей
Services/       бизнес-логика
frontend/       исходники Vue
wwwroot/        собранный frontend
tests/          xUnit-тесты
scripts/        сборка frontend и ролевой smoke-тест
```

## Роли

- `Director` видит все данные, управляет сотрудниками, проектами и аккаунтами.
- `ProjectManager` видит свои проекты, управляет их участниками, документами
  и задачами.
- `Employee` видит проекты, в которых участвует, и назначенные ему задачи;
  может менять статус своей задачи.

Аккаунты для существующих сотрудников создаются директором через
`POST /api/users`.

## Документы

Документы загружаются через HTML5 drag-and-drop uploader. Backend:

- ограничивает размер одного файла десятью мегабайтами;
- проверяет допустимое расширение;
- генерирует безопасное внутреннее имя;
- хранит метаданные документа в SQLite, а содержимое — в `uploads`.

Каталог `uploads` не хранится в Git.

## Основные маршруты

- `/api/auth` — вход, выход, текущий пользователь
- `/api/employees` — CRUD и AJAX-поиск сотрудников
- `/api/projects` — CRUD, фильтрация, сортировка, участники
- `/api/projects/{id}/documents` — загрузка, список, скачивание и удаление
- `/api/tasks` — CRUD, фильтрация, сортировка и смена статуса

Миграции хранятся в `Migrations`, база по умолчанию — `cibers.db`.

## Тесты

Простые unit-тесты сервисного слоя используют отдельную SQLite-базу
в памяти и не изменяют рабочие данные:

```bash
dotnet test CibersTest.slnx
```

Дополнительный smoke-тест проверяет HTTP-авторизацию и права всех ролей:

```bash
bash scripts/smoke-test-roles.sh
```
