-- ==========================
-- 🔹 XÓA & TẠO LẠI DATABASE
-- ==========================
IF DB_ID('ShopPA') IS NOT NULL
    DROP DATABASE ShopPA;

CREATE DATABASE ShopPA;
GO
USE ShopPA;
GO

-- ==========================
-- 🔹 TẠO CÁC BẢNG
-- ==========================

-- 1️⃣ BẢNG NGƯỜI DÙNG
CREATE TABLE users (
    userid INT IDENTITY(1,1) PRIMARY KEY,
    username NVARCHAR(100) NOT NULL,
    email NVARCHAR(150) UNIQUE NOT NULL,
    passwordhash NVARCHAR(255) NOT NULL,
    role NVARCHAR(50) DEFAULT 'Customer',
    isactive BIT DEFAULT 1,
    lastlogin DATETIME NULL,
    createdat DATETIME DEFAULT GETDATE(),
    updatedat DATETIME DEFAULT GETDATE()
);
CREATE INDEX ix_users_email ON users(email);

-- 2️⃣ BẢNG THÔNG TIN NGƯỜI DÙNG
CREATE TABLE userinfo (
    infoid INT IDENTITY(1,1) PRIMARY KEY,
    userid INT NOT NULL,
    fullname NVARCHAR(100) NOT NULL,
    phone NVARCHAR(20),
    address NVARCHAR(255),
    city NVARCHAR(100),
    paymentmethod NVARCHAR(100) DEFAULT N'Thanh toán tiền mặt',
    FOREIGN KEY (userid) REFERENCES users(userid) ON DELETE CASCADE
);

-- 3️⃣ BẢNG SẢN PHẨM (ĐÃ FIX)
CREATE TABLE products (
    productid INT IDENTITY(1,1) PRIMARY KEY,
    productname NVARCHAR(200) NOT NULL,
    description NVARCHAR(MAX),
    price DECIMAL(10,2) NOT NULL,
    imageurl NVARCHAR(255),
    Category NVARCHAR(100),   
    createdat DATETIME DEFAULT GETDATE(),
    updatedat DATETIME DEFAULT GETDATE()
);

-- 4️⃣ BẢNG TỒN KHO
CREATE TABLE inventory (
    inventoryid INT IDENTITY(1,1) PRIMARY KEY,
    productid INT NOT NULL,
    quantity INT DEFAULT 0,
    lastupdated DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (productid) REFERENCES products(productid) ON DELETE CASCADE
);

-- 5️⃣ BẢNG GIỎ HÀNG
CREATE TABLE cart (
    cartid INT IDENTITY(1,1) PRIMARY KEY,
    userid INT,
    createdat DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (userid) REFERENCES users(userid) ON DELETE CASCADE
);

-- 6️⃣ BẢNG CHI TIẾT GIỎ HÀNG
CREATE TABLE cartitems (
    cartitemid INT IDENTITY(1,1) PRIMARY KEY,
    cartid INT NOT NULL,
    productid INT NOT NULL,
    quantity INT NOT NULL CHECK (quantity > 0),
    price DECIMAL(10,2) NOT NULL,
    createdat DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (cartid) REFERENCES cart(cartid) ON DELETE CASCADE,
    FOREIGN KEY (productid) REFERENCES products(productid)
);

-- 7️⃣ BẢNG ĐƠN HÀNG
CREATE TABLE orders (
    orderid INT IDENTITY(1,1) PRIMARY KEY,
    userid INT NOT NULL,
    customername NVARCHAR(100),
    email NVARCHAR(150),
    phone NVARCHAR(20),
    address NVARCHAR(255),
    note NVARCHAR(255),
    orderdate DATETIME DEFAULT GETDATE(),
    totalamount DECIMAL(10,2),
    paymentmethod NVARCHAR(100) DEFAULT N'Thanh toán tiền mặt',
    status NVARCHAR(50) DEFAULT 'Pending',
    updatedat DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (userid) REFERENCES users(userid) ON DELETE CASCADE
);

-- 8️⃣ BẢNG CHI TIẾT ĐƠN HÀNG
CREATE TABLE orderdetails (
    orderdetailid INT IDENTITY(1,1) PRIMARY KEY,
    orderid INT NOT NULL,
    productid INT NOT NULL,
    quantity INT NOT NULL,
    price DECIMAL(10,2) NOT NULL,
    size NVARCHAR(50),
    FOREIGN KEY (orderid) REFERENCES orders(orderid) ON DELETE CASCADE,
    FOREIGN KEY (productid) REFERENCES products(productid)
);

-- 9️⃣ BẢNG LỊCH SỬ ĐƠN HÀNG
CREATE TABLE orderhistory (
    historyid INT IDENTITY(1,1) PRIMARY KEY,
    orderid INT NOT NULL,
    status NVARCHAR(50) NOT NULL,
    note NVARCHAR(255) NULL,
    updatedat DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (orderid) REFERENCES orders(orderid) ON DELETE CASCADE
);
--- quên mật khẩu
CREATE TABLE passwordreset (
    resetid INT IDENTITY(1,1) PRIMARY KEY,
    userid INT NOT NULL,
    token NVARCHAR(200) NOT NULL,
    expiresat DATETIME NOT NULL,
    isused BIT DEFAULT 0,
    createdat DATETIME DEFAULT GETDATE(),
    FOREIGN KEY (userid) REFERENCES users(userid) ON DELETE CASCADE
);


-- 🔟 BẢNG NHẬT KÝ ADMIN
CREATE TABLE adminactivitylog (
    logid INT IDENTITY(1,1) PRIMARY KEY,
    adminuser NVARCHAR(100),
    action NVARCHAR(50),
    target NVARCHAR(100),
    description NVARCHAR(255),
    createdat DATETIME DEFAULT GETDATE()
);
GO


-- ==========================
-- 🔹 TRIGGER GHI LỊCH SỬ
-- ==========================
GO
CREATE TRIGGER trg_orderstatuschange
ON orders
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(status)
    BEGIN
        INSERT INTO orderhistory (orderid, status, note, updatedat)
        SELECT i.orderid, i.status, N'Tự động ghi khi cập nhật trạng thái', GETDATE()
        FROM inserted i;
    END
END;
GO

-- ==========================
-- 🔹 DỮ LIỆU MẪU
-- ==========================

-- ADMIN USERS
INSERT INTO users (username, email, passwordhash, role, isactive) VALUES
(N'admin', 'admin@shoppa.vn', '123456', 'Admin', 1),
(N'hnam', 'hnam@admin.vn', '123456', 'Admin', 1),
(N'phuocanh', 'phuocanh@admin.vn', '123456', 'Admin', 1);

-- CUSTOMER USERS (20 users)
INSERT INTO users (username, email, passwordhash, role, isactive) VALUES
(N'user1', 'user1@example.com', '123456', 'Customer', 1),
(N'user2', 'user2@example.com', '123456', 'Customer', 1),
(N'user3', 'user3@example.com', '123456', 'Customer', 1),
(N'user4', 'user4@example.com', '123456', 'Customer', 1),
(N'user5', 'user5@example.com', '123456', 'Customer', 1)

-- USER INFO
INSERT INTO userinfo (userid, fullname, phone, address, city, paymentmethod) VALUES
(1, N'Quản trị viên', '0900000000', N'123 Đường ABC', N'Hà Nội', N'Thanh toán tiền mặt'),
(2, N'Hải Nam', '0912345678', N'456 Đường DEF', N'Hồ Chí Minh', N'Chuyển khoản'),
(3, N'Phước Anh', '0923456789', N'789 Đường GHI', N'Đà Nẵng', N'Thanh toán tiền mặt');

-- SẢN PHẨM - ÁO THUN
INSERT INTO products (productname, description, price, imageurl, category) VALUES
('HAVENIX CLASSIC LOGO TEE V3', 'VN | HAVENIX | 100% Cotton | Regular Fit | 320GSM', 350000, 'AA CLASSIC LOGO TEE V3 NAVY.jpg', N'Áo thun'),
('HAVENIX GARMENT POLO', 'VN | HAVENIX | Cotton | Regular Fit', 450000, 'AASTU GARMENT POLO  NAVY.jpg', N'Áo polo'),
('HAVENIX FLAG V2 TEE', 'VN | HAVENIX | Cotton | Relax Fit', 380000, 'AASTU FLAG V2 TEE  WHITE.jpg', N'Áo thun'),
('HAVENIX JERSEY TEE', 'VN | HAVENIX | Jersey | Regular Fit', 340000, 'ABA JERSEY TEE  RED.jpg', N'Áo thun'),
('HAVENIX LOGO OVERSIZE T-SHIRT NAVY', 'VN | HAVENIX | Cotton | Oversize Fit', 390000, 'WHENEVER  LOGO OVERSIZE T-SHIRT  NAVY.jpg', N'Áo thun'),
('HAVENIX LOGO OVERSIZE T-SHIRT GREY', 'VN | HAVENIX | Cotton | Oversize Fit', 390000, 'WHENEVER  LOGO OVERSIZE T-SHIRT GREY.jpg', N'Áo thun'),
('HAVENIX LOGO OVERSIZE T-SHIRT RED', 'VN | HAVENIX | Cotton | Oversize Fit', 390000, 'WHENEVER  LOGO OVERSIZE T-SHIRT RED.jpg', N'Áo thun'),
('HAVENIX LOGO OVERSIZE T-SHIRT BLACK', 'VN | HAVENIX | Cotton | Oversize Fit', 390000, 'WHENEVER LOGO OVERSIZE T-SHIRT  BLACK.jpg', N'Áo thun');

-- SẢN PHẨM - ÁO POLO
INSERT INTO products (productname, description, price, imageurl, category) VALUES
('HAVENIX GARMENT LONG SLEEVE POLO BEIGE', 'VN | HAVENIX | Garment | Regular Fit', 520000, 'AASTU GARMENT LONG SLEEVE POLO  BEIGE.jpg', N'Áo polo'),
('HAVENIX GARMENT LONG SLEEVE POLO BROWN', 'VN | HAVENIX | Garment | Regular Fit', 520000, 'AASTU GARMENT LONG SLEEVE POLO  BROWN.jpg', N'Áo polo');

-- SẢN PHẨM - ÁO HOODIE
INSERT INTO products (productname, description, price, imageurl, category) VALUES
('HAVENIX FLAG LOGO HOODIE', 'VN | HAVENIX | Nỉ | Regular Fit', 650000, 'AA FLAG LOGO HOODIE  BLACK.jpg', N'Áo hoodie'),
('HAVENIX LOGO HOODIE ZIP', 'VN | HAVENIX | Nỉ Cotton | Relax Fit', 680000, 'AASTU LOGO HOODIE ZIP  GREY.jpg', N'Áo hoodie')

-- SẢN PHẨM - ÁO KHOÁC
INSERT INTO products (productname, description, price, imageurl, category) VALUES
('HAVENIX SIGNATURE STRIPED DENIM HOODIE', 'VN | HAVENIX | Len | Regular Fit', 650000, 'AASTU SIGNATURE STRIPED DENIM HOODIE.jpg', N'Áo khoác'),
('HAVENIX GARMENT HOODIE ZIP', 'VN | HAVENIX | Cotton | Relax Fit', 690000, 'AASTU GARMENT HOODIE ZIP.jpg', N'Áo khoác');

-- SẢN PHẨM - QUẦN DÀI
INSERT INTO products (productname, description, price, imageurl, category) VALUES
('HAVENIX WOOL PANTS GREY', 'VN | HAVENIX | Wool | Straight Fit', 750000, 'WHENEVER  WOOL PANTS  GREY.jpg', N'Quần dài'),
('HAVENIX WOOL PANTS WHITE', 'VN | HAVENIX | Wool | Regular Fit', 750000, 'WHENEVER WOOL PANTS WHITE.jpg', N'Quần dài'),
('HAVENIX NY SWEATPANTS', 'VN | HAVENIX | Nỉ Cotton | Relax Fit', 480000, 'WHENEVER NY SWEATPANTS BLACK.jpg', N'Quần dài'),
('HAVENIX WA SWEATPANTS BLACK', 'VN | HAVENIX | Cotton | Relax Fit', 460000, 'WHENEVER WA SWEATPANTS  BLACK.jpg', N'Quần dài'),
('HAVENIX WA SWEATPANTS NAVY', 'VN | HAVENIX | Cotton | Relax Fit', 460000, 'WHENEVER WA SWEATPANTS  NAVY.jpg', N'Quần dài');


-- SẢN PHẨM - QUẦN SHORTS & JEANS
INSERT INTO products (productname, description, price, imageurl, category) VALUES
('HAVENIX COACH SWEAT SHORTS', 'VN | HAVENIX | Nỉ Cotton | Regular Fit', 420000, 'SSMA COACH SWEAT SHORTS - BLACK.jpeg', N'Quần shorts'),
('HAVENIX WRINKLED JEANS', 'VN | HAVENIX | Denim | Regular Fit', 620000, 'SSMA WRINKLED JEANS - GRAY.jpeg', N'Quần jeans'),
('HAVENIX FLARE JEANS', 'VN | HAVENIX | Denim | Flare Fit', 580000, 'WHENEVER FLARE JEANS  WASH BLUE.jpg', N'Quần jeans');

-- TỒN KHO MẪU
INSERT INTO inventory (productid, quantity)
SELECT productid, 50 FROM products;

GO

-- ==========================
-- 🔹 LỆNH KIỂM TRA CÁC BẢNG
-- ==========================

-- kiểm tra bảng users
select * from users;

-- kiểm tra bảng userinfo
select * from userinfo;

-- kiểm tra bảng products
select * from products;

-- kiểm tra bảng inventory
select * from inventory;

-- kiểm tra bảng cart
select * from cart;

-- kiểm tra bảng cartitems
select * from cartitems;

-- kiểm tra bảng orders
select * from orders;

-- kiểm tra bảng orderdetails
select * from orderdetails;

-- kiểm tra bảng orderhistory
select * from orderhistory;

-- kiểm tra bảng adminactivitylog
select * from adminactivitylog;



