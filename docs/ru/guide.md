# VediSMM для Umbraco

VediSMM для Umbraco отправляет опубликованные материалы в VediSMM как черновики постов. Редакторы могут открыть dashboard VediSMM в Content section и создать черновик или публикацию через VediSMM.

## Требования

- Umbraco 13 или 14.
- .NET 8 SDK для сборки NuGet-пакета.
- Аккаунт VediSMM и персональный токен со scope `posts:write`, `posts:publish`, `accounts:read`, `groups:read`.

## Установка

1. Установите NuGet-пакет `VediSMM.Umbraco`.
2. Укажите `VediSMM:ApiBaseUrl` как `https://vedismm.ru/api/v1`.
3. Сохраните `VediSMM:ApiToken` через production secret provider.
4. Пересоберите и перезапустите Umbraco.

## Трекинг ссылок

В dashboard VediSMM раздела Content есть две изначально выключенные настройки.
**Сокращать ссылки** просит ВедиSMM создать отдельную короткую ссылку для каждой
целевой площадки. **Добавлять источник площадки** доступна только при включённом
сокращении. Выключение сокращения сбрасывает источник перед сохранением и ещё
раз на сервере до создания запроса черновика.

Плагин отправляет только `options.tracking.shorten_links` и
`options.tracking.add_source`. Он не переписывает контент или URL и не хранит
состояние созданных ссылок. Незавершённый выбор хранится в browser session
только для текущего пользователя Umbraco и материала и удаляется после
успешной отправки.

UTM precedence выполняется на сервере: если непустой `utm_source` отсутствует,
ВедиSMM добавляет `utm_source=<network>` и сохраняет существующий `utm_term`.
Если `utm_source` уже есть, ВедиSMM сохраняет его, а все значения `utm_term`
заменяет (или добавляет одно) ровно одним `utm_term=<network>`. Все остальные
query-параметры, encoded values, их порядок и fragment остаются без изменений.

Dashboard отправляет POST через авторизованный backoffice route Umbraco с
нативным Angular anti-forgery token. Исходящий запрос ВедиSMM использует
серверные `VediSMM:ApiBaseUrl` и Bearer `VediSMM:ApiToken`; browser input не
может задавать ни одно из этих значений.

Официальный маркетплейс: [Umbraco Marketplace](https://marketplace.umbraco.com/).

## Локальная упаковка

Запустите `bash scripts/package.sh --check`. Если доступен .NET SDK, будет создан NuGet-пакет. Без `dotnet` скрипт создаёт source verification artifact, чтобы CI и review могли проверить структуру пакета.
