# VediSMM — контент Umbraco в черновики соцсетей

VediSMM добавляет backoffice dashboard для отправки материалов Umbraco в публикационный процесс соцсетей. Пакет маппит имя материала, body text и абсолютный URL в draft input VediSMM; версия остаётся частью идемпотентного ключа.

## Возможности

- Создание черновиков VediSMM из контента Umbraco.
- Публикация через VediSMM с идемпотентными ключами по content ID и version ID.
- Backoffice API защищён авторизацией Umbraco и anti-forgery проверкой.
- App_Plugins dashboard для редакторов.
- NuGet metadata для индексации в Umbraco Marketplace.

## Требования

Для работы нужен аккаунт VediSMM и персональный токен доступа. VediSMM — внешний сервис для планирования и публикации контента в соцсетях.

Маркетплейс: [Umbraco Marketplace](https://marketplace.umbraco.com/).
