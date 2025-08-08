# InventoryApp - Система управления инвентарем

Веб-приложение для управления инвентарем с поддержкой кастомных полей, тегов, поиска и совместной работы.

## Технологии

- **Backend**: ASP.NET Core 9.0, Entity Framework Core
- **Frontend**: Tailwind CSS, Alpine.js, Font Awesome
- **База данных**: PostgreSQL 16
- **Аутентификация**: ASP.NET Identity + OAuth (Google, GitHub)
- **Развертывание**: Docker, Docker Compose

## Возможности

✅ **Реализовано:**
- OAuth аутентификация (Google, GitHub)
- Управление инвентарями (CRUD)
- Кастомные форматы ID для элементов
- Система тегов с автокомплитом
- Полнотекстовый поиск
- Права доступа (публичные/приватные инвентари)
- Административная панель
- Адаптивный дизайн
- Оптимистичная блокировка
- Лайки элементов

🔄 **В разработке:**
- Кастомные поля для элементов
- Система комментариев
- Статистика и аналитика
- Экспорт в CSV/Excel
- Drag & drop для полей
- Уведомления в реальном времени

## Быстрый запуск с Docker

### Требования

- [Docker](https://docs.docker.com/get-docker/)
- [Docker Compose](https://docs.docker.com/compose/install/)

### Запуск

1. **Клонируйте репозиторий**
```bash
git clone <repository-url>
cd InventoryApp
```

2. **Запустите приложение**
```bash
# Запуск всех сервисов
docker-compose up -d

# Просмотр логов
docker-compose logs -f web
```

3. **Выполните миграции базы данных**
```bash
# Запуск контейнера для миграций
docker-compose --profile migration run --rm migrate

# Или через основной контейнер
docker-compose exec web dotnet ef database update
```

4. **Откройте приложение**
```
http://localhost:5000
```

### Управление контейнерами

```bash
# Остановка всех сервисов
docker-compose down

# Остановка с удалением volumes (ВНИМАНИЕ: удалит данные БД)
docker-compose down -v

# Пересборка образов
docker-compose build --no-cache

# Просмотр статуса
docker-compose ps

# Просмотр логов конкретного сервиса
docker-compose logs -f postgres
docker-compose logs -f web
```

## Разработка без Docker

### Требования

- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [PostgreSQL 16](https://www.postgresql.org/download/)

### Настройка

1. **Запустите PostgreSQL**
```bash
# Через Docker
docker run --name postgres-dev \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=inventorydb \
  -p 5432:5432 \
  -d postgres:16-alpine

# Или установите локально
```

2. **Настройте базу данных**
```bash
# Установите EF инструменты
dotnet tool install --global dotnet-ef

# Создайте миграцию (если нужно)
dotnet ef migrations add InitialCreate

# Примените миграции
dotnet ef database update
```

3. **Запустите приложение**
```bash
dotnet run
```

4. **Откройте браузер**
```
https://localhost:5001
```

## Структура проекта

```
InventoryApp/
├── Controllers/           # MVC контроллеры
├── Data/                 # Контекст базы данных
├── Models/               # Модели данных
├── Services/             # Бизнес-логика
├── Views/                # Razor представления
├── wwwroot/              # Статические файлы
├── docker-compose.yml    # Конфигурация Docker
├── Dockerfile           # Образ приложения
├── Dockerfile.migrate   # Образ для миграций
└── .env                # Переменные окружения
```

## Конфигурация

### Переменные окружения

Основные переменные настраиваются в `.env` файле:

```bash
# База данных
POSTGRES_DB=inventorydb
POSTGRES_USER=postgres
POSTGRES_PASSWORD=postgres

# OAuth Google
GOOGLE_CLIENT_ID=your-google-client-id
GOOGLE_CLIENT_SECRET=your-google-client-secret

# OAuth GitHub
GITHUB_CLIENT_ID=your-github-client-id
GITHUB_CLIENT_SECRET=your-github-client-secret
```

### Настройка OAuth

**Google OAuth:**
1. Перейдите в [Google Cloud Console](https://console.cloud.google.com)
2. Создайте новый проект или выберите существующий
3. Включите Google+ API
4. Создайте OAuth 2.0 Client ID
5. Добавьте redirect URI: `http://localhost:5000/signin-google`

**GitHub OAuth:**
1. Перейдите в [GitHub Settings → Developer settings → OAuth Apps](https://github.com/settings/developers)
2. Создайте новое OAuth приложение
3. Authorization callback URL: `http://localhost:5000/signin-github`

## База данных

### Структура

Приложение использует PostgreSQL с следующими основными таблицами:
- `AspNetUsers` - пользователи
- `AspNetRoles` - роли пользователей
- `Inventories` - инвентари
- `Items` - элементы инвентарей
- `Tags` - теги
- `Comments` - комментарии
- `Likes` - лайки

### Миграции

```bash
# Создание новой миграции
dotnet ef migrations add MigrationName

# Применение миграций
dotnet ef database update

# Откат к предыдущей миграции
dotnet ef database update PreviousMigrationName

# Удаление последней миграции
dotnet ef migrations remove
```

### Backup и восстановление

```bash
# Создание backup
docker-compose exec postgres pg_dump -U postgres inventorydb > backup.sql

# Восстановление из backup
docker-compose exec -T postgres psql -U postgres inventorydb < backup.sql
```

## Производственное развертывание

### Подготовка

1. Обновите переменные окружения для production
2. Настройте HTTPS (рекомендуется использовать reverse proxy)
3. Настройте мониторинг и логирование
4. Создайте первого администратора

### Создание администратора

После развертывания выполните в консоли базы данных:

```sql
-- Найдите ID пользователя
SELECT "Id", "UserName", "Email" FROM "AspNetUsers";

-- Добавьте роль администратора
INSERT INTO "AspNetUserRoles" ("UserId", "RoleId") 
VALUES ('user-id-here', (SELECT "Id" FROM "AspNetRoles" WHERE "Name" = 'Admin'));
```

### Масштабирование

Для высоконагруженных систем рекомендуется:
- Использовать отдельный сервер базы данных
- Настроить connection pooling
- Добавить Redis для кэширования
- Использовать CDN для статических файлов
- Настроить load balancer

## Мониторинг

### Healthchecks

Приложение поддерживает healthchecks:
- Приложение: `GET /health`
- База данных: автоматическая проверка в docker-compose

### Логи

```bash
# Просмотр логов приложения
docker-compose logs -f web

# Просмотр логов БД
docker-compose logs -f postgres

# Экспорт логов
docker-compose logs web > app.log
```

## Безопасность

- Все пароли и ключи должны храниться в переменных окружения
- Используется HTTPS в production (настройте reverse proxy)
- Применяется rate limiting
- Все входные данные валидируются
- Используется CSRF защита
- Сессии защищены HttpOnly cookies

## Устранение проблем

### Проблема: Контейнер не запускается
```bash
# Проверьте логи
docker-compose logs web

# Проверьте статус
docker-compose ps
```

### Проблема: БД недоступна
```bash
# Проверьте состояние PostgreSQL
docker-compose logs postgres

# Проверьте healthcheck
docker-compose ps postgres
```

### Проблема: OAuth не работает
- Проверьте redirect URLs в настройках OAuth приложений
- Убедитесь, что переменные окружения заданы правильно
- Проверьте доступность сервисов Google/GitHub

## Лицензия

MIT License

## Поддержка

Если у вас есть вопросы или проблемы, создайте Issue в репозитории.