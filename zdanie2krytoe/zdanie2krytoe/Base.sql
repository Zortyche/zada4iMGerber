CREATE TABLE IF NOT EXISTS [Product] (
    ID INTEGER PRIMARY KEY,
    Артикул TEXT NOT NULL UNIQUE,
    Название TEXT NOT NULL,
    Категория TEXT NOT NULL,
    Описание TEXT NOT NULL,
    Единица TEXT NOT NULL,
    Статус TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [Material] (
    ID INTEGER PRIMARY KEY,
    Код TEXT NOT NULL UNIQUE,
    Название TEXT NOT NULL,
    Тип TEXT NOT NULL,
    Единица TEXT NOT NULL,
    Минимум REAL NOT NULL CHECK(typeof(Минимум) IN ('integer','real') AND Минимум>=0),
    Цена REAL NOT NULL CHECK(typeof(Цена) IN ('integer','real') AND Цена>=0)
);

CREATE TABLE IF NOT EXISTS [Supplier] (
    ID INTEGER PRIMARY KEY,
    ИНН TEXT NOT NULL UNIQUE,
    Название TEXT NOT NULL,
    Контакты TEXT NOT NULL,
    Рейтинг REAL NOT NULL CHECK(typeof(Рейтинг) IN ('integer','real') AND Рейтинг>=0),
    Оплата TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [Employee] (
    ID INTEGER PRIMARY KEY,
    Табельный TEXT NOT NULL UNIQUE,
    ФИО TEXT NOT NULL,
    Должность TEXT NOT NULL,
    Отдел TEXT NOT NULL,
    Квалификация TEXT NOT NULL,
    Оплата TEXT NOT NULL,
    Ставка REAL NOT NULL CHECK(typeof(Ставка) IN ('integer','real') AND Ставка>=0),
    Статус TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [Equipment] (
    ID INTEGER PRIMARY KEY,
    Номер TEXT NOT NULL UNIQUE,
    Модель TEXT NOT NULL,
    Тип TEXT NOT NULL,
    Характеристики TEXT NOT NULL,
    Ввод TEXT NOT NULL,
    Статус TEXT NOT NULL,
    График_ТО TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [Warehouse] (
    ID INTEGER PRIMARY KEY,
    Название TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS [BillOfMaterials] (
    ID INTEGER PRIMARY KEY,
    Продукт INTEGER NOT NULL REFERENCES [Product](ID),
    Материал INTEGER NOT NULL REFERENCES [Material](ID),
    Количество REAL NOT NULL CHECK(typeof(Количество) IN ('integer','real') AND Количество>0),
    UNIQUE(Продукт,Материал)
);

CREATE TABLE IF NOT EXISTS [TechRoute] (
    ID INTEGER PRIMARY KEY,
    Продукт INTEGER NOT NULL REFERENCES [Product](ID),
    Название TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [TechOperation] (
    ID INTEGER PRIMARY KEY,
    Маршрут INTEGER NOT NULL REFERENCES [TechRoute](ID),
    Порядок INTEGER NOT NULL CHECK(typeof(Порядок) IN ('integer','real') AND Порядок>0),
    Название TEXT NOT NULL,
    UNIQUE(Маршрут,Порядок)
);

CREATE TABLE IF NOT EXISTS [PurchaseOrder] (
    ID INTEGER PRIMARY KEY,
    Поставщик INTEGER NOT NULL REFERENCES [Supplier](ID),
    Материал INTEGER NOT NULL REFERENCES [Material](ID),
    Заказано REAL NOT NULL CHECK(typeof(Заказано) IN ('integer','real') AND Заказано>0),
    Цена REAL NOT NULL CHECK(typeof(Цена) IN ('integer','real') AND Цена>=0),
    Скидка REAL NOT NULL CHECK(typeof(Скидка) IN ('integer','real') AND Скидка>=0),
    Мин_партия REAL NOT NULL CHECK(typeof(Мин_партия) IN ('integer','real') AND Мин_партия>0),
    Доставка TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [PurchaseReceipt] (
    ID INTEGER PRIMARY KEY,
    Закупка INTEGER NOT NULL REFERENCES [PurchaseOrder](ID),
    Склад INTEGER NOT NULL REFERENCES [Warehouse](ID),
    Принято REAL NOT NULL CHECK(typeof(Принято) IN ('integer','real') AND Принято>=0),
    Брак REAL NOT NULL CHECK(typeof(Брак) IN ('integer','real') AND Брак>=0),
    Дата TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [StockBalance] (
    ID INTEGER PRIMARY KEY,
    Склад INTEGER NOT NULL REFERENCES [Warehouse](ID),
    Материал INTEGER NOT NULL REFERENCES [Material](ID),
    Остаток REAL NOT NULL CHECK(typeof(Остаток) IN ('integer','real') AND Остаток>=0),
    UNIQUE(Склад,Материал)
);

CREATE TABLE IF NOT EXISTS [ProductionOrder] (
    ID INTEGER PRIMARY KEY,
    Клиент TEXT NOT NULL,
    Продукт INTEGER NOT NULL REFERENCES [Product](ID),
    Количество INTEGER NOT NULL CHECK(typeof(Количество) IN ('integer','real') AND Количество>0),
    Приоритет TEXT NOT NULL,
    Срок TEXT NOT NULL,
    Статус TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [ProductionStage] (
    ID INTEGER PRIMARY KEY,
    Заказ INTEGER NOT NULL REFERENCES [ProductionOrder](ID),
    Операция INTEGER NOT NULL REFERENCES [TechOperation](ID),
    Статус TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [QualityDefect] (
    ID INTEGER PRIMARY KEY,
    Этап INTEGER NOT NULL REFERENCES [ProductionStage](ID),
    Количество INTEGER NOT NULL CHECK(typeof(Количество) IN ('integer','real') AND Количество>0),
    Причина TEXT NOT NULL,
    Решение TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [WorkLog] (
    ID INTEGER PRIMARY KEY,
    Этап INTEGER NOT NULL REFERENCES [ProductionStage](ID),
    Сотрудник INTEGER NOT NULL REFERENCES [Employee](ID),
    Дата TEXT NOT NULL,
    Часы REAL NOT NULL CHECK(typeof(Часы) IN ('integer','real') AND Часы>0)
);

CREATE TABLE IF NOT EXISTS [EquipmentUsageLog] (
    ID INTEGER PRIMARY KEY,
    Этап INTEGER NOT NULL REFERENCES [ProductionStage](ID),
    Станок INTEGER NOT NULL REFERENCES [Equipment](ID),
    Дата TEXT NOT NULL,
    Часы REAL NOT NULL CHECK(typeof(Часы) IN ('integer','real') AND Часы>0)
);

CREATE TABLE IF NOT EXISTS [User] (
    ID INTEGER PRIMARY KEY,
    Логин TEXT NOT NULL UNIQUE,
    Пароль TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS [Role] (
    ID INTEGER PRIMARY KEY,
    Название TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS [UserRole] (
    ID INTEGER PRIMARY KEY,
    Пользователь INTEGER NOT NULL REFERENCES [User](ID),
    Роль INTEGER NOT NULL REFERENCES [Role](ID),
    UNIQUE(Пользователь,Роль)
);

-- Принято означает годные материалы. Брак учитывается отдельно.
CREATE TRIGGER IF NOT EXISTS ReceiptCheck BEFORE INSERT ON PurchaseReceipt
BEGIN
    SELECT RAISE(ABORT,'Проверьте количество в приёмке')
    WHERE NEW.Принято + NEW.Брак <= 0 OR
    NEW.Принято + NEW.Брак + IFNULL((SELECT SUM(Принято + Брак)
    FROM PurchaseReceipt WHERE Закупка = NEW.Закупка),0)
    > (SELECT Заказано FROM PurchaseOrder WHERE ID = NEW.Закупка) + 0.00000001;
END;

CREATE TRIGGER IF NOT EXISTS UpdateStock AFTER INSERT ON PurchaseReceipt
BEGIN
    INSERT OR IGNORE INTO StockBalance(Склад,Материал,Остаток)
    SELECT NEW.Склад, Материал, 0 FROM PurchaseOrder WHERE ID = NEW.Закупка;
    UPDATE StockBalance SET Остаток = Остаток + NEW.Принято
    WHERE Склад = NEW.Склад AND Материал =
    (SELECT Материал FROM PurchaseOrder WHERE ID = NEW.Закупка);
END;

CREATE TRIGGER IF NOT EXISTS CheckStage BEFORE INSERT ON ProductionStage
BEGIN
    SELECT RAISE(ABORT,'Выберите операцию для продукта заказа')
    WHERE (SELECT Продукт FROM ProductionOrder WHERE ID=NEW.Заказ) <>
    (SELECT r.Продукт FROM TechRoute r JOIN TechOperation o ON o.Маршрут=r.ID WHERE o.ID=NEW.Операция);
END;

INSERT OR IGNORE INTO Role VALUES (1,'Администратор'),(2,'Склад'),(3,'Производство');
INSERT OR IGNORE INTO Warehouse VALUES (1,'Основной'),(2,'Временный'),(3,'Брак');
INSERT OR IGNORE INTO Product VALUES (1,'С01','Стол','Мебель','Стол письменный','шт','Активен');
INSERT OR IGNORE INTO Material VALUES (1,'М01','Доска','Сырьё','шт',5,350);
INSERT OR IGNORE INTO Supplier VALUES (1,'1234567890','Лес','test@example.org',5,'При получении');
INSERT OR IGNORE INTO TechRoute VALUES (1,1,'Стол');
INSERT OR IGNORE INTO TechOperation VALUES (1,1,1,'Заготовка'),(2,1,2,'Сборка'),(3,1,3,'Тестирование'),(4,1,4,'Упаковка');
INSERT OR IGNORE INTO BillOfMaterials VALUES (1,1,1,4);
