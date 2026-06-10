# МИС «Lirika» — информационная система частной медицинской клиники

Веб-приложение по ТЗ: учёт пациентов, врачей, услуг, расписание, онлайн-запись,
электронная медкарта и отчётность. Реализовано на **ASP.NET Core + Blazor (.NET 10)**,
**EF Core Code-First**, **Microsoft SQL Server**, **ASP.NET Core Identity**.

---

## Технологии

| Слой | Технология |
|------|------------|
| Backend | ASP.NET Core 10, C# |
| Frontend | Blazor Web App (Interactive Server) |
| ORM | Entity Framework Core 10 (Code-First) |
| СУБД | Microsoft SQL Server (LocalDB по умолчанию) |
| Аутентификация | ASP.NET Core Identity (роли, хеширование паролей) |
| Отчёты | DocumentFormat.OpenXml (генерация `.docx`) |

---

## Требования (Windows 11)

1. **.NET 10 SDK** — https://dotnet.microsoft.com/download/dotnet/10.0
2. **SQL Server** — подойдёт любой из вариантов:
   - **SQL Server Express LocalDB** (ставится вместе с Visual Studio / «Data storage and processing» workload), либо
   - **SQL Server Express / Developer** + **SSMS**.
3. (Опционально) **Visual Studio 2022** (последняя версия с поддержкой .NET 10) или просто `dotnet` CLI.

Строка подключения в `appsettings.json` по умолчанию:

```
Server=(localdb)\MSSQLLocalDB;Database=LirikaClinic;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```

Если используете полноценный SQL Server, замените `Server=...` на свой инстанс,
например `Server=.\SQLEXPRESS;...`.

---

## Запуск

Откройте PowerShell в папке проекта (где лежит `LirikaClinic.csproj`).

```powershell
# 1. Установить инструмент EF Core (один раз на машину)
dotnet tool install --global dotnet-ef

# 2. Восстановить пакеты
dotnet restore

# 3. Создать первую миграцию (Code-First)
dotnet ef migrations add InitialCreate

# 4. Запустить приложение
dotnet run
```

При старте приложение **само применит миграции** (`Database.Migrate()`) и **заполнит
базу демо-данными** (роли, услуги, врачи, расписание, тестовый пациент).

После запуска откройте адрес из консоли (обычно `https://localhost:7295`).

> В Visual Studio: откройте `LirikaClinic.sln`, в «Package Manager Console» выполните
> `Add-Migration InitialCreate`, затем нажмите F5. База создастся и наполнится при первом запуске.

---

## Тестовые учётные записи

| Роль | Email | Пароль |
|------|-------|--------|
| Администратор | `admin@lirika.by` | `Admin#2026` |
| Регистратор | `registrar@lirika.by` | `Reg#2026` |
| Врач (терапевт) | `petrov@lirika.by` | `Doc#2026` |
| Врач (кардиолог) | `sidorova@lirika.by` | `Doc#2026` |
| Врач (невролог) | `kozlov@lirika.by` | `Doc#2026` |
| Пациент | `patient@lirika.by` | `Pat#2026` |

Новые пациенты могут регистрироваться сами на странице `/Account/Register`.

---

## Структура проекта

```
LirikaClinic/
├── Program.cs                       — конфигурация DI, Identity, EF, эндпоинты отчётов
├── appsettings.json                 — строка подключения
├── Data/
│   ├── Domain.cs                    — сущности DOCTORS, SERVICES, PATIENTS, APPOINTMENTS, роли
│   ├── ApplicationUser.cs           — пользователь Identity (ссылки на Patient/Doctor)
│   ├── ApplicationDbContext.cs      — DbContext (Code-First)
│   └── DbSeeder.cs                  — заполнение начальными данными
├── Services/
│   ├── BookingService.cs            — логика записи: слоты, проверки, отмена
│   └── ReportService.cs             — отчёты + генерация .docx
├── Components/
│   ├── App.razor / Routes.razor     — корень приложения и маршрутизация
│   ├── Layout/                      — навбар и общий макет
│   ├── Account/                     — Identity (вход, регистрация, инфраструктура)
│   └── Pages/                       — страницы по ролям
└── wwwroot/app.css                  — дизайн-система (ваш styles.css + дополнения)
```

---

## Соответствие ТЗ

- **Роли** (Регистратор, Врач, Пациент, Администратор) — ASP.NET Core Identity, `[Authorize(Roles=...)]`.
- **Запись на приём** — `BookingService`:
  - длительность слота рассчитывается из услуги (`Service.DurationMinutes`);
  - запрет двойной записи врача и пациента (проверка пересечения интервалов);
  - запрет записи «задним числом» (слот в прошлом не показывается и блокируется на сервере);
  - запись только в рамках графика работы врача.
- **Сохранение цены в истории** — при записи цена услуги копируется в `Appointment.Price`;
  изменение цены в справочнике не меняет уже созданные записи.
- **Страницы**: главная, каталог услуг и врачей, запись/расписание, кабинет пациента,
  панель врача (электронная карта + результаты приёма), панель администратора (отчёты,
  справочник услуг, таблицы), рабочее место регистратора (регистрация, график, запись, список на день).
- **Отчёты** формируются на сервере и доступны для скачивания в формате **.docx**
  (`/reports/workload.docx`, `/reports/finance.docx`).
- **Защита**: хеширование паролей и разграничение прав — встроенные механизмы Identity;
  параметризованные запросы EF Core исключают SQL-инъекции.

---

## Примечания

- Слоты генерируются с шагом 15 минут; отмена записи пациентом разрешена не позднее чем
  за 24 часа до приёма (`BookingService.SlotGranularityMinutes`, `CancelDeadlineHours`).
- Иконки подключаются через CDN Font Awesome, шрифт Inter — через Google Fonts
  (нужен доступ в интернет; на офлайн-стенде можно положить их в `wwwroot`).
- Версии NuGet-пакетов указаны как `10.0.0` / `3.1.0`. Если `dotnet restore` не находит
  точную версию, обновите её до актуальной патч-версии в `LirikaClinic.csproj`.
