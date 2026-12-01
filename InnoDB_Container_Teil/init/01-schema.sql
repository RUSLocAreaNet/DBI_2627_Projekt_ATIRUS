-- Runs automatically the first time the container starts (empty data volume).
USE shop;

-- ---------------------------------------------------------------
-- Customer
-- ---------------------------------------------------------------
CREATE TABLE Customer (
    CustomerId  INT UNSIGNED  NOT NULL AUTO_INCREMENT,
    FirstName   VARCHAR(100)  NOT NULL,
    LastName    VARCHAR(100)  NOT NULL,
    Email       VARCHAR(255)  NOT NULL,
    PRIMARY KEY (CustomerId),
    UNIQUE KEY UQ_Customer_Email (Email)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ---------------------------------------------------------------
-- Item
-- ---------------------------------------------------------------
CREATE TABLE Item (
    ItemId       INT UNSIGNED   NOT NULL AUTO_INCREMENT,
    Name         VARCHAR(200)   NOT NULL,
    Description  TEXT           NULL,
    Price        DECIMAL(10,2)  NOT NULL,
    PRIMARY KEY (ItemId),
    CONSTRAINT CHK_Item_Price CHECK (Price >= 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ---------------------------------------------------------------
-- Order  (table is named `Orders` because ORDER is a reserved word)
-- One customer per order.
-- ---------------------------------------------------------------
CREATE TABLE Orders (
    OrderId        INT UNSIGNED  NOT NULL AUTO_INCREMENT,
    OrderDate      DATETIME      NOT NULL DEFAULT CURRENT_TIMESTAMP,
    OrderCustomer  INT UNSIGNED  NOT NULL,
    PRIMARY KEY (OrderId),
    KEY IX_Orders_OrderCustomer (OrderCustomer),
    CONSTRAINT FK_Orders_Customer
        FOREIGN KEY (OrderCustomer) REFERENCES Customer (CustomerId)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- ---------------------------------------------------------------
-- ItemOrder  (junction table: an order contains many items,
--             an item can appear in many orders)
-- ---------------------------------------------------------------
CREATE TABLE ItemOrder (
    ItemId   INT UNSIGNED  NOT NULL,
    OrderId  INT UNSIGNED  NOT NULL,
    PRIMARY KEY (OrderId, ItemId),
    KEY IX_ItemOrder_ItemId (ItemId),
    CONSTRAINT FK_ItemOrder_Order
        FOREIGN KEY (OrderId) REFERENCES Orders (OrderId)
        ON UPDATE CASCADE
        ON DELETE CASCADE,
    CONSTRAINT FK_ItemOrder_Item
        FOREIGN KEY (ItemId) REFERENCES Item (ItemId)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- Let the app user bulk-load data (LOAD DATA LOCAL INFILE etc.)
GRANT ALL PRIVILEGES ON shop.* TO 'shop_user'@'%';
FLUSH PRIVILEGES;
