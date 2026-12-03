# Работа выполнена Claude (Anthropic).
# Верфь SoT: названия прототипов, окно консоли, фразы консоли и ошибки.

# --- Прототипы ---
ent-SotShipyardConsoleAthena = консоль верфи Афины
    .desc = Здесь Афина покупает, продаёт и пересоздаёт корабли. Оплата идёт с общего счёта фракции.
    .suffix = SoT, Афина
ent-SotShipyardConsoleReapers = консоль верфи Жнецов
    .desc = Здесь Жнецы покупают, продают и пересоздают корабли. Оплата идёт с общего счёта фракции.
    .suffix = SoT, Жнецы
ent-SotShipyardDockAthena = шлюз верфи Афины
    .desc = Сюда стыкуются корабли, купленные Афиной. Пока шлюз занят, купить новый корабль нельзя.
    .suffix = SoT, Афина
ent-SotShipyardDockReapers = шлюз верфи Жнецов
    .desc = Сюда стыкуются корабли, купленные Жнецами. Пока шлюз занят, купить новый корабль нельзя.
    .suffix = SoT, Жнецы

# --- Корабли (заглушки: названия и описания подставьте свои) ---
sot-vessel-athena-small-name = Малый корабль Афины
sot-vessel-athena-small-desc = Лёгкий корабль для небольшого экипажа.
sot-vessel-athena-medium-name = Средний корабль Афины
sot-vessel-athena-medium-desc = Вместительный корабль для крупного экипажа.
sot-vessel-reapers-small-name = Малый корабль Жнецов
sot-vessel-reapers-small-desc = Лёгкий корабль для небольшого экипажа.
sot-vessel-reapers-medium-name = Средний корабль Жнецов
sot-vessel-reapers-medium-desc = Вместительный корабль для крупного экипажа.
sot-vessel-opolon-small-name = Opolon
sot-vessel-opolon-small-desc =  (Автор Whete)

# --- Окно ---
sot-shipyard-window-title = Верфь
sot-shipyard-balance = Счёт фракции: { $balance } кр.
sot-shipyard-balance-none = Счёт фракции недоступен
sot-shipyard-hint = Лидер действует сразу, остальные предлагают и голосуют.

sot-shipyard-dock-Missing = Шлюз верфи не найден
sot-shipyard-dock-Free = Шлюз верфи свободен
sot-shipyard-dock-Occupied = Шлюз верфи занят

sot-shipyard-ship-None = Купленного корабля нет
sot-shipyard-ship-Docked = Корабль «{ $name }» стоит в доке
sot-shipyard-ship-Away = Корабль «{ $name }» вне дока

sot-shipyard-size-Small = малый
sot-shipyard-size-Medium = средний
sot-shipyard-size-Large = большой
sot-shipyard-vessel-row = { $name } ({ $size }), { $price } кр.

sot-shipyard-button-buy = Купить
sot-shipyard-button-recreate = Пересоздать ({ $price } кр.)
sot-shipyard-button-sell = Продать ({ $price } кр.)
sot-shipyard-button-vote = Поддержать
sot-shipyard-button-vote-revoke = Снять голос
sot-shipyard-button-cancel = Отменить предложение

sot-shipyard-proposal = { $name } предлагает: { $action }.
sot-shipyard-votes = Голосов: { $votes } из { $required }, осталось { $seconds } с

sot-shipyard-action-buy = купить «{ $vessel }»
sot-shipyard-action-recreate = пересоздать корабль
sot-shipyard-action-sell = продать корабль

# --- Фразы консоли в чат ---
sot-shipyard-say-proposal = { $name } предлагает: { $action }. Голосуйте на консоли верфи.
sot-shipyard-say-proposal-cancelled = Предложение отменено.
sot-shipyard-say-proposal-expired = Время голосования вышло, предложение отклонено.
sot-shipyard-say-proposal-passed = Большинство за. Выполняю.
sot-shipyard-say-bought = Куплен корабль «{ $vessel }» за { $price } кр. Он стыкуется со шлюзом верфи.
sot-shipyard-say-sold = Корабль продан. Возвращено { $price } кр.
sot-shipyard-say-recreating = Корабль пересоздаётся. Плата { $price } кр.
sot-shipyard-say-recreated = Корабль «{ $vessel }» пересоздан и пристыкован.
sot-shipyard-say-recreate-failed = Не удалось пересоздать корабль. Возвращено { $price } кр.

# --- Всплывающие подсказки и ошибки ---
sot-shipyard-popup-wrong-faction = Верфью пользуется только своя фракция.
sot-shipyard-popup-proposal-active = Уже идёт голосование, дождитесь его конца.
sot-shipyard-popup-no-proposal = Сейчас нет предложения для голосования.
sot-shipyard-popup-cannot-vote = Голосовать могут живые члены фракции, стоящие рядом с консолью.
sot-shipyard-popup-cannot-cancel = Отменить может лидер или автор предложения.

sot-shipyard-error-busy = Верфь занята: корабль пересоздаётся.
sot-shipyard-error-no-account = У станции нет счёта фракции.
sot-shipyard-error-no-dock = Шлюз верфи не найден на этом корабле.
sot-shipyard-error-no-vessel = Такого корабля нет в каталоге вашей фракции.
sot-shipyard-error-has-ship = У фракции уже есть купленный корабль. Продайте его или дождитесь, пока он будет уничтожен.
sot-shipyard-error-dock-occupied = Шлюз верфи занят. Освободите его, чтобы купить корабль.
sot-shipyard-error-no-funds = На счёте фракции не хватает кредитов.
sot-shipyard-error-no-ship = У фракции нет купленного корабля.
sot-shipyard-error-ship-away = Корабль должен стоять в доке верфи.
sot-shipyard-error-ship-busy = Корабль в прыжке или в бою.
sot-shipyard-error-crew-aboard = На борту корабля есть живые существа.
sot-shipyard-error-load-failed = Не удалось загрузить корабль. Кредиты возвращены.
sot-shipyard-error-dock-failed = Корабль не удалось состыковать со шлюзом верфи. Кредиты возвращены.
