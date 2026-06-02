# Курсовая работа

Тема И-01. Разработка программного модуля менеджера игровых модификаций с каталогизацией и управлением загрузками средствами C#.

## Возможности

- **Импорт модов** — поддержка `.jar`, `.zip`, `.rar`; одиночный и множественный импорт через диалог или drag-and-drop
- **Автоимпорт из Minecraft** — при запуске сканирует `%appdata%/.minecraft/mods` и добавляет новые моды в библиотеку
- **Активация/деактивация** — копирование мода в папку `.minecraft/mods` и обратно; поддержка массового включения/отключения
- **Профили (сборки)** — создание профилей, добавление/удаление модов в профиль, загрузка и выгрузка сборки
- **Поиск и фильтрация** — поиск по названию, описанию, категории и тегам
- **Проверка конфликтов** — обнаружение конфликтов по именам файлов с помощью стратегии `FileNameConflictStrategy`
- **Журнал операций** — логирование всех действий (импорт, активация, удаление и т.д.)
- **Тёмная тема** — встроенный DarkTheme

## Технологии

- **Язык:** C#
- **Платформа:** .NET 8, WPF
- **База данных:** SQLite (System.Data.SQLite.Core)
- **Архивация:** SharpCompress

## Архитектура

Проект построен с использованием трёх паттернов проектирования:

| Паттерн | Реализация | Назначение |
|---|---|---|
| **Facade** | `ModManagerFacade` | Единая точка доступа ко всем сервисам |
| **Command** | `ICommand` + 4 команды | Инкапсуляция операций с возможностью отката |
| **Strategy** | `IConflictDetectionStrategy` | Переключаемые алгоритмы проверки конфликтов |

### Структура проекта

```
├── Helpers/
│   └── FileHelper.cs              — MD5-хэширование, работа с файлами
├── Models/
│   ├── BaseEntity.cs              — базовый класс с Id
│   ├── Mod.cs                     — модель мода
│   ├── Profile.cs                 — модель профиля
│   ├── ModConflict.cs             — модель конфликта
│   └── OperationLog.cs            — запись журнала
├── Patterns/
│   ├── Command/
│   │   ├── ICommand.cs            — интерфейс команды
│   │   ├── ActivateModCommand.cs  — активация мода
│   │   ├── DeactivateModCommand.cs — деактивация
│   │   ├── DeleteModCommand.cs    — удаление с backup
│   │   └── InstallModCommand.cs   — установка
│   ├── Facade/
│   │   └── ModManagerFacade.cs    — фасад
│   └── Strategy/
│       ├── IConflictDetectionStrategy.cs  — интерфейс стратегии
│       └── FileNameConflictStrategy.cs    — конфликты по именам файлов
├── Services/
│   ├── DatabaseService.cs         — SQLite (CRUD, инициализация БД)
│   ├── ModService.cs              — операции с модами
│   ├── ProfileService.cs          — операции с профилями
│   └── ConflictService.cs         — поиск конфликтов
├── Themes/
│   └── DarkTheme.xaml             — тёмная тема оформления
├── App.xaml / App.xaml.cs         — точка входа
├── MainWindow.xaml / .cs          — главное окно
├── CreateProfileWindow.xaml / .cs — окно создания профиля
├── SelectModWindow.xaml / .cs     — окно выбора мода
└── GameModManager.sln             — файл решения
```

## Установка и запуск

### Из релиза
Скачайте последнюю версию со [страницы релизов](https://github.com/varyaliik/GameModManager/releases) и запустите `GameModManager.exe`.

### Сборка из исходников

```bash
git clone https://github.com/varyaliik/GameModManager.git
cd GameModManager
dotnet build GameModManager.sln
```

**Требования:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)


