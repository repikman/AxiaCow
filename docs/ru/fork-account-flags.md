---
title: Блокировка учётной записи и срок действия пароля
parent: Русский
nav_order: 20
lang: ru
description: >-
  Доработки форка: блокировка учётной записи и флаг «срок действия пароля не ограничен».
---

# Блокировка учётной записи и срок действия пароля

Страница описывает доработки форка. Консоль Axia уже считала отключённую в каталоге учётную
запись недоступной для сессии, но не давала выставить эти флаги в карточке пользователя.

Mailcow берёт Full name ящика из `displayName`. Поле «Имя» по-прежнему пишет `displayName`.
Новое здесь — управление доступностью учётной записи.

## Что может оператор

В **Пользователи → Изменить**:

| Элемент | Смысл |
| --- | --- |
| Учётная запись заблокирована | Вход невозможен. Снятие блокировки возвращает доступ, если каталог не держит учётную запись выключенной по другой причине. |
| Срок действия пароля не ограничен | Флаг Active Directory `DONT_EXPIRE_PASSWD`. |

В таблице пользователей отображается состояние **Заблокирована** или **Активна**. Те же флаги
видны в карточке пользователя.

Администратор не может заблокировать собственную учётную запись.

## API

`GET /api/v1/users`, `GET /api/v1/users/{id}` и строки поиска содержат:

```json
{ "locked": false, "passwordNeverExpires": false }
```

`PUT /api/v1/users/{id}` принимает те же поля. Если поле не передано, флаг не меняется:

```json
{
  "name": "Ivan Petrov",
  "locked": true,
  "passwordNeverExpires": true
}
```

Разрешение: `users.update`. Действуют те же правила защищённых учётных записей, что и при любом
другом изменении пользователя.

## Запись в каталог

| Каталог | Блокировка | Пароль не истекает |
| --- | --- | --- |
| Active Directory, Samba AD | бит `ACCOUNTDISABLE` (`0x2`) в `userAccountControl` | бит `DONT_EXPIRE_PASSWD` (`0x10000`) |
| OpenLDAP со схемой этого форка | те же биты `userAccountControl` на вспомогательном классе `axiaAccountFlags` | так же |
| OpenLDAP с оверлеем password policy без `userAccountControl` | `pwdAccountLockedTime=000001010000Z` | не поддерживается |
| eDirectory | `loginDisabled` | не поддерживается |

Перед записью провайдер читает текущий `userAccountControl`, поэтому остальные биты сохраняются.

Проверка Mailcow для AD смотрит на `userAccountControl`. Блокировка в этой консоли видна Mailcow,
если каталог имеет форму AD.

## OpenLDAP быстрого старта

Демонстрационный каталог Axia — обычный `inetOrgPerson` без `userAccountControl`. Форк добавляет:

- `deploy/quickstart/account-flags.schema.ldif` — атрибут `userAccountControl` и класс
  `axiaAccountFlags`
- демо-учётные записи в `bootstrap.ldif` с `userAccountControl: 512`

Том, созданный до этого изменения, нужно один раз дополнить схемой:

```bash
docker exec -i nelsar-axia-openldap-1 ldapadd -Y EXTERNAL -H ldapi:/// \
  < deploy/quickstart/account-flags.schema.ldif
```

Затем добавить людям `objectClass: axiaAccountFlags` и `userAccountControl: 512` либо пересоздать
тома LDAP и поднять стек заново.

## Делегирование

На управляемых OU учётной записи привязки нужно право записи `userAccountControl` в дополнение к
`displayName` и `mail`. Сброс пароля остаётся отдельным правом.

## Обновление форка из основной ветки Axia

См. [`FORK.md`](../../FORK.md). В Axia нет API расширений: изменения собраны в отдельных файлах
и небольших правках, со списком файлов upstream, которые нужно проверить при слиянии
`upstream/main`.

Подробный перечень изменений — в [`CHANGELOG.fork.md`](../../CHANGELOG.fork.md).
