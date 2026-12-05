# Library Backend

Backend-сервис «Библиотека / книжный клуб»

## Требования

- .NET SDK 9
- PostgreSQL
- Инструмент EF Core:

```powershell
dotnet tool install -g dotnet-ef
```

**1. Строка подключения к базе:**

```powershell
dotnet user-secrets set "ConnectionStrings:Library" "Host=localhost;Port=5432;Database=library;Username=postgres;Password=ПАРОЛЬ"
```

**2. Ключ подписи JWT:**

```powershell
dotnet user-secrets set "Jwt:SigningKey" "случайная-строка-длиннее-32-символов"
```

**3. Создать базу и применить миграции:**

```powershell
dotnet ef database update
```

## Запуск

```powershell
dotnet run
```

Приложение слушает `http://localhost:8080`. При первом старте автоматически создаются:

- библиотекарь `lib@example.com` / `Password123!` (роль `LIBRARIAN`);
- категории Fiction, Non-fiction, Science, History.

## Сброс базы

```powershell
dotnet ef database drop -f
dotnet ef database update
```

После `database update` перезапустите приложение — сид выполняется при старте.
