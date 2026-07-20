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

Официальный маркетплейс: [Umbraco Marketplace](https://marketplace.umbraco.com/).

## Локальная упаковка

Запустите `bash scripts/package.sh --check`. Если доступен .NET SDK, будет создан NuGet-пакет. Без `dotnet` скрипт создаёт source verification artifact, чтобы CI и review могли проверить структуру пакета.
