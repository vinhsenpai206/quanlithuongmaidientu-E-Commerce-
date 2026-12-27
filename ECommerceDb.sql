-- Database E-Commerce (SQL Server 2022) - một file duy nhất cho toàn dự án
-- Cách chạy: mở trong SSMS, kết nối localhost, nhấn F5 (chạy toàn bộ file)
IF DB_ID(N'ECommerceDb') IS NULL
    CREATE DATABASE ECommerceDb;
GO
USE ECommerceDb;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
IF OBJECT_ID(N'dbo.users', N'U') IS NOT NULL
    THROW 50001, N'CSDL đã có bảng users. Không chạy lại để tránh trùng dữ liệu.', 1;

BEGIN TRANSACTION;

-- PHẦN 1: BẢNG
CREATE TABLE users (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  email VARCHAR(255) NOT NULL UNIQUE,
  password_hash VARCHAR(255) NOT NULL,
  full_name NVARCHAR(150) NOT NULL,
  phone VARCHAR(20),
  role VARCHAR(20) NOT NULL DEFAULT 'USER' CHECK (role IN ('ADMIN','TECH','USER')),
  is_active BIT NOT NULL DEFAULT 1,
  token_version INT NOT NULL DEFAULT 0,
  created_at DATETIMEOFFSET(0) NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

-- Refresh token: chỉ lưu bản hash, không lưu token gốc
CREATE TABLE refresh_tokens (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  user_id BIGINT NOT NULL REFERENCES users(id) ON DELETE CASCADE,
  token_hash VARCHAR(128) NOT NULL UNIQUE,
  expires_at DATETIMEOFFSET(0) NOT NULL,
  revoked_at DATETIMEOFFSET(0),
  created_at DATETIMEOFFSET(0) NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE categories (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  parent_id BIGINT REFERENCES categories(id),
  name NVARCHAR(150) NOT NULL,
  slug VARCHAR(180) NOT NULL UNIQUE,
  is_active BIT NOT NULL DEFAULT 1
);

CREATE TABLE products (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  category_id BIGINT NOT NULL REFERENCES categories(id),
  name NVARCHAR(255) NOT NULL,
  slug VARCHAR(280) NOT NULL UNIQUE,
  description NVARCHAR(MAX),
  is_active BIT NOT NULL DEFAULT 1,
  created_at DATETIMEOFFSET(0) NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE product_variants (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  product_id BIGINT NOT NULL REFERENCES products(id),
  sku VARCHAR(60) NOT NULL UNIQUE,
  size NVARCHAR(20),
  color NVARCHAR(40),
  price DECIMAL(14,2) NOT NULL CHECK (price >= 0),
  is_active BIT NOT NULL DEFAULT 1
);

CREATE TABLE product_images (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  product_id BIGINT NOT NULL REFERENCES products(id) ON DELETE CASCADE,
  url NVARCHAR(500) NOT NULL,
  sort_order INT NOT NULL DEFAULT 0
);

CREATE TABLE inventories (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  variant_id BIGINT NOT NULL UNIQUE REFERENCES product_variants(id),
  quantity INT NOT NULL DEFAULT 0 CHECK (quantity >= 0),
  reserved INT NOT NULL DEFAULT 0 CHECK (reserved >= 0),
  low_stock_threshold INT NOT NULL DEFAULT 5,
  CHECK (reserved <= quantity)
);

CREATE TABLE carts (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  user_id BIGINT REFERENCES users(id),
  session_id VARCHAR(100),
  created_at DATETIMEOFFSET(0) NOT NULL DEFAULT SYSDATETIMEOFFSET(),
  CHECK (user_id IS NOT NULL OR session_id IS NOT NULL)
);

CREATE TABLE cart_items (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  cart_id BIGINT NOT NULL REFERENCES carts(id) ON DELETE CASCADE,
  variant_id BIGINT NOT NULL REFERENCES product_variants(id),
  quantity INT NOT NULL CHECK (quantity > 0),
  UNIQUE (cart_id, variant_id)
);

CREATE TABLE promotions (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  code VARCHAR(40) NOT NULL UNIQUE,
  discount_type VARCHAR(20) NOT NULL DEFAULT 'PERCENT' CHECK (discount_type IN ('PERCENT','AMOUNT')),
  discount_value DECIMAL(14,2) NOT NULL CHECK (discount_value >= 0),
  min_order_amount DECIMAL(14,2) NOT NULL DEFAULT 0 CHECK (min_order_amount >= 0),
  usage_limit INT CHECK (usage_limit > 0),
  used_count INT NOT NULL DEFAULT 0,
  starts_at DATETIMEOFFSET(0) NOT NULL,
  ends_at DATETIMEOFFSET(0) NOT NULL,
  CHECK (ends_at > starts_at),
  CHECK (discount_type <> 'PERCENT' OR discount_value <= 100),
  CHECK (usage_limit IS NULL OR used_count <= usage_limit)
);

CREATE TABLE flash_sales (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  name NVARCHAR(150) NOT NULL,
  starts_at DATETIMEOFFSET(0) NOT NULL,
  ends_at DATETIMEOFFSET(0) NOT NULL,
  CHECK (ends_at > starts_at)
);

CREATE TABLE flash_sale_items (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  flash_sale_id BIGINT NOT NULL REFERENCES flash_sales(id),
  variant_id BIGINT NOT NULL REFERENCES product_variants(id),
  sale_price DECIMAL(14,2) NOT NULL CHECK (sale_price >= 0),
  quantity_limit INT NOT NULL CHECK (quantity_limit > 0),
  sold_count INT NOT NULL DEFAULT 0,
  UNIQUE (flash_sale_id, variant_id),
  CHECK (sold_count <= quantity_limit)
);

CREATE TABLE orders (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  user_id BIGINT NOT NULL REFERENCES users(id),
  promotion_id BIGINT REFERENCES promotions(id),
  status VARCHAR(20) NOT NULL DEFAULT 'PENDING'
    CHECK (status IN ('PENDING','CONFIRMED','PACKING','SHIPPING','COMPLETED','CANCELLED','RETURNED')),
  subtotal DECIMAL(14,2) NOT NULL CHECK (subtotal >= 0),
  discount_amount DECIMAL(14,2) NOT NULL DEFAULT 0 CHECK (discount_amount >= 0),
  shipping_fee DECIMAL(14,2) NOT NULL DEFAULT 0 CHECK (shipping_fee >= 0),
  total_amount DECIMAL(14,2) NOT NULL CHECK (total_amount >= 0),
  receiver_name NVARCHAR(150) NOT NULL,
  receiver_phone VARCHAR(20) NOT NULL,
  shipping_address NVARCHAR(MAX) NOT NULL,
  created_at DATETIMEOFFSET(0) NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE order_items (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  order_id BIGINT NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
  variant_id BIGINT NOT NULL REFERENCES product_variants(id),
  unit_price DECIMAL(14,2) NOT NULL CHECK (unit_price >= 0),
  quantity INT NOT NULL CHECK (quantity > 0),
  UNIQUE (order_id, variant_id)
);

CREATE TABLE payments (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  order_id BIGINT NOT NULL REFERENCES orders(id),
  method VARCHAR(20) NOT NULL DEFAULT 'COD' CHECK (method IN ('COD','GATEWAY')),
  status VARCHAR(20) NOT NULL DEFAULT 'PENDING'
    CHECK (status IN ('PENDING','SUCCESS','FAILED','TIMEOUT','REFUNDED')),
  amount DECIMAL(14,2) NOT NULL CHECK (amount >= 0),
  transaction_code VARCHAR(80),
  created_at DATETIMEOFFSET(0) NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE shipments (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  order_id BIGINT NOT NULL UNIQUE REFERENCES orders(id),
  carrier NVARCHAR(80) NOT NULL,
  tracking_code VARCHAR(80),
  fee DECIMAL(14,2) NOT NULL DEFAULT 0 CHECK (fee >= 0),
  status VARCHAR(20) NOT NULL DEFAULT 'PREPARING'
    CHECK (status IN ('PREPARING','SHIPPING','DELIVERED','FAILED')),
  delivered_at DATETIMEOFFSET(0)
);

CREATE TABLE return_requests (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  order_id BIGINT NOT NULL UNIQUE REFERENCES orders(id),
  reason NVARCHAR(MAX) NOT NULL,
  status VARCHAR(20) NOT NULL DEFAULT 'REQUESTED'
    CHECK (status IN ('REQUESTED','APPROVED','REJECTED','REFUNDED')),
  refund_amount DECIMAL(14,2) NOT NULL DEFAULT 0 CHECK (refund_amount >= 0),
  created_at DATETIMEOFFSET(0) NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

CREATE TABLE reviews (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  order_item_id BIGINT NOT NULL UNIQUE REFERENCES order_items(id),
  user_id BIGINT NOT NULL REFERENCES users(id),
  product_id BIGINT NOT NULL REFERENCES products(id),
  rating SMALLINT NOT NULL CHECK (rating BETWEEN 1 AND 5),
  comment NVARCHAR(MAX),
  is_visible BIT NOT NULL DEFAULT 1,
  created_at DATETIMEOFFSET(0) NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

-- Lịch sử biến động kho
CREATE TABLE inventory_transactions (
  id BIGINT IDENTITY(1,1) PRIMARY KEY,
  variant_id BIGINT NOT NULL REFERENCES product_variants(id),
  order_id BIGINT REFERENCES orders(id),
  type VARCHAR(20) NOT NULL CHECK (type IN ('IMPORT','EXPORT','RESERVE','RELEASE','RETURN')),
  quantity INT NOT NULL CHECK (quantity > 0),
  created_by BIGINT REFERENCES users(id),
  created_at DATETIMEOFFSET(0) NOT NULL DEFAULT SYSDATETIMEOFFSET()
);

-- PHẦN 2: INDEX
-- SQL Server chỉ cho 1 giá trị NULL trong UNIQUE, nên dùng index có điều kiện
CREATE UNIQUE INDEX ux_carts_user_id ON carts(user_id) WHERE user_id IS NOT NULL;
CREATE UNIQUE INDEX ux_carts_session_id ON carts(session_id) WHERE session_id IS NOT NULL;
CREATE UNIQUE INDEX ux_payments_transaction_code ON payments(transaction_code) WHERE transaction_code IS NOT NULL;
CREATE UNIQUE INDEX ux_shipments_tracking_code ON shipments(tracking_code) WHERE tracking_code IS NOT NULL;
-- Một đơn chỉ được thanh toán thành công một lần
CREATE UNIQUE INDEX ux_payments_one_success ON payments(order_id) WHERE status = 'SUCCESS';

CREATE INDEX idx_refresh_tokens_user_id ON refresh_tokens(user_id);
CREATE INDEX idx_categories_parent_id ON categories(parent_id);
CREATE INDEX idx_products_category_id ON products(category_id);
CREATE INDEX idx_product_variants_product_id ON product_variants(product_id);
CREATE INDEX idx_product_images_product_id ON product_images(product_id);
CREATE INDEX idx_cart_items_variant_id ON cart_items(variant_id);
CREATE INDEX idx_flash_sale_items_variant_id ON flash_sale_items(variant_id);
CREATE INDEX idx_orders_user_id ON orders(user_id);
CREATE INDEX idx_orders_status ON orders(status);
CREATE INDEX idx_orders_created_at ON orders(created_at);
CREATE INDEX idx_order_items_variant_id ON order_items(variant_id);
CREATE INDEX idx_payments_order_id ON payments(order_id);
CREATE INDEX idx_reviews_product_id ON reviews(product_id);
CREATE INDEX idx_reviews_user_id ON reviews(user_id);
CREATE INDEX idx_inventory_tx_variant_id ON inventory_transactions(variant_id);

-- PHẦN 3: DỮ LIỆU MẪU (mật khẩu mọi tài khoản mẫu: matkhau123, chỉ để demo)
INSERT INTO users(email,password_hash,full_name,phone,role)
SELECT v.email,'$2b$10$tN1ZhhcJ2CBLlBvfGuO8VOCjXuA6jndx5iFgomjwl2YHeBuFyB/AG',v.name,v.phone,v.role FROM (VALUES
 ('admin@shop.test',N'Quản trị viên','0900000001','ADMIN'),
 ('kythuat@shop.test',N'Nhân viên kỹ thuật','0900000002','TECH'),
 ('an@shop.test',N'Nguyễn Văn An','0900000003','USER'),
 ('binh@shop.test',N'Trần Thị Bình','0900000004','USER'),
 ('chi@shop.test',N'Lê Minh Chi','0900000005','USER')) v(email,name,phone,role);

INSERT INTO categories(name,slug) VALUES
 (N'Điện thoại','dien-thoai'),(N'Laptop','laptop'),(N'Phụ kiện','phu-kien');
INSERT INTO categories(parent_id,name,slug)
SELECT c.id,v.name,v.slug FROM (VALUES
 ('phu-kien',N'Tai nghe','tai-nghe'),('phu-kien',N'Sạc và cáp','sac-va-cap')) v(parent,name,slug)
JOIN categories c ON c.slug=v.parent;

INSERT INTO products(category_id,name,slug,description)
SELECT c.id,v.name,v.slug,N'Sản phẩm mẫu' FROM (VALUES
 ('dien-thoai',N'Điện thoại Alpha A1','alpha-a1'),('dien-thoai',N'Điện thoại Alpha Pro','alpha-pro'),
 ('laptop',N'Laptop Beta 14','beta-14'),('laptop',N'Laptop Beta 16','beta-16'),
 ('tai-nghe',N'Tai nghe Gamma','gamma'),('sac-va-cap',N'Sạc nhanh Delta 33W','delta-33w')) v(cat,name,slug)
JOIN categories c ON c.slug=v.cat;

INSERT INTO product_variants(product_id,sku,size,color,price)
SELECT p.id,v.sku,v.size,v.color,v.price FROM (VALUES
 ('alpha-a1','A1-128-DEN',N'128GB',N'Đen',4990000),('alpha-a1','A1-256-XANH',N'256GB',N'Xanh',5790000),
 ('alpha-pro','AP-256-BAC',N'256GB',N'Bạc',12990000),('beta-14','B14-8-BAC',N'8GB',N'Bạc',15490000),
 ('beta-16','B16-16-XAM',N'16GB',N'Xám',21990000),('gamma','GM-DEN',NULL,N'Đen',690000),
 ('gamma','GM-TRANG',NULL,N'Trắng',690000),('delta-33w','DT-33W',NULL,N'Trắng',250000)) v(slug,sku,size,color,price)
JOIN products p ON p.slug=v.slug;

INSERT INTO product_images(product_id,url) SELECT id, CONCAT(N'/uploads/',slug,N'.jpg') FROM products;
INSERT INTO inventories(variant_id,quantity)
SELECT id, CASE sku WHEN 'B16-16-XAM' THEN 3 ELSE 50 END FROM product_variants;
INSERT INTO inventory_transactions(variant_id,type,quantity)
SELECT variant_id,'IMPORT',quantity FROM inventories;

INSERT INTO promotions(code,discount_type,discount_value,min_order_amount,usage_limit,starts_at,ends_at) VALUES
 ('GIAM10','PERCENT',10,500000,100,'2026-01-01 00:00:00 +07:00','2027-12-31 23:59:59 +07:00'),
 ('GIAM50K','AMOUNT',50000,200000,50,'2026-01-01 00:00:00 +07:00','2027-12-31 23:59:59 +07:00');
INSERT INTO flash_sales(name,starts_at,ends_at)
VALUES (N'Sale cuối năm','2026-12-25 00:00:00 +07:00','2027-01-05 23:59:59 +07:00');
INSERT INTO flash_sale_items(flash_sale_id,variant_id,sale_price,quantity_limit)
SELECT f.id, v.id, ROUND(v.price*0.8,0), 10
FROM flash_sales f CROSS JOIN product_variants v WHERE v.sku IN ('GM-DEN','DT-33W');

INSERT INTO carts(user_id) SELECT id FROM users WHERE email='an@shop.test';
INSERT INTO cart_items(cart_id,variant_id,quantity)
SELECT c.id,v.id,2 FROM carts c CROSS JOIN product_variants v WHERE v.sku='DT-33W';

-- 24 đơn trải từ tháng 7 đến tháng 12/2026, mỗi đơn một sản phẩm
DECLARE @i INT = 1, @vid BIGINT, @pid BIGINT, @price DECIMAL(14,2), @uid BIGINT,
        @oid BIGINT, @item BIGINT, @qty INT, @stt VARCHAR(20), @total DECIMAL(14,2),
        @t DATETIMEOFFSET(0), @start DATETIMEOFFSET(0) = '2026-07-03 10:00:00 +07:00';
WHILE @i <= 24
BEGIN
  SELECT @vid=id, @pid=product_id, @price=price FROM product_variants
  ORDER BY id OFFSET (@i % 8) ROWS FETCH NEXT 1 ROWS ONLY;
  SELECT @uid=id FROM users WHERE role='USER'
  ORDER BY id OFFSET (@i % 3) ROWS FETCH NEXT 1 ROWS ONLY;

  SET @qty = 1 + @i % 2;
  SET @stt = CASE @i WHEN 5 THEN 'CANCELLED' WHEN 10 THEN 'RETURNED' WHEN 21 THEN 'SHIPPING'
                     WHEN 22 THEN 'PACKING' WHEN 23 THEN 'CONFIRMED' WHEN 24 THEN 'PENDING'
                     ELSE 'COMPLETED' END;
  SET @t = DATEADD(DAY, (@i-1)*7, @start);
  SET @total = @price * @qty + 30000;

  INSERT INTO orders(user_id,status,subtotal,shipping_fee,total_amount,receiver_name,receiver_phone,shipping_address,created_at)
  SELECT @uid,@stt,@price*@qty,30000,@total,full_name,phone,N'Hà Nội',@t FROM users WHERE id=@uid;
  SET @oid = SCOPE_IDENTITY();

  INSERT INTO order_items(order_id,variant_id,unit_price,quantity) VALUES (@oid,@vid,@price,@qty);
  SET @item = SCOPE_IDENTITY();

  INSERT INTO payments(order_id,method,status,amount,created_at) VALUES (@oid,'COD',
    CASE @stt WHEN 'COMPLETED' THEN 'SUCCESS' WHEN 'RETURNED' THEN 'REFUNDED'
              WHEN 'CANCELLED' THEN 'FAILED' ELSE 'PENDING' END, @total, @t);

  IF @stt IN ('SHIPPING','COMPLETED','RETURNED')
    INSERT INTO shipments(order_id,carrier,tracking_code,fee,status,delivered_at)
    VALUES (@oid, N'Giao Hàng Demo', CONCAT('VD', RIGHT(CONCAT('00000',@i),5)), 30000,
      CASE @stt WHEN 'SHIPPING' THEN 'SHIPPING' ELSE 'DELIVERED' END,
      CASE WHEN @stt <> 'SHIPPING' THEN DATEADD(DAY,3,@t) END);

  IF @stt IN ('PENDING','CONFIRMED','PACKING')
  BEGIN
    UPDATE inventories SET reserved = reserved + @qty WHERE variant_id=@vid;
    INSERT INTO inventory_transactions(variant_id,order_id,type,quantity,created_at)
    VALUES (@vid,@oid,'RESERVE',@qty,@t);
  END;

  IF @stt = 'RETURNED'
    INSERT INTO return_requests(order_id,reason,status,refund_amount)
    VALUES (@oid,N'Sản phẩm lỗi','REFUNDED',@price*@qty);

  IF @stt = 'COMPLETED' AND @i % 3 = 0
    INSERT INTO reviews(order_item_id,user_id,product_id,rating,comment)
    VALUES (@item,@uid,@pid,4 + @i % 2,N'Hàng tốt');

  SET @i += 1;
END;

-- PHẦN 4: VIEW BÁO CÁO
EXEC(N'CREATE VIEW v_doanh_thu_thang AS
SELECT CONVERT(CHAR(7), SWITCHOFFSET(created_at, ''+07:00''), 126) AS thang,
       COUNT(*) AS so_don, SUM(total_amount) AS doanh_thu
FROM orders WHERE status=''COMPLETED''
GROUP BY CONVERT(CHAR(7), SWITCHOFFSET(created_at, ''+07:00''), 126);');

EXEC(N'CREATE VIEW v_san_pham_ban_chay AS
SELECT p.id, p.name, SUM(oi.quantity) AS da_ban, SUM(oi.quantity*oi.unit_price) AS doanh_thu
FROM order_items oi
JOIN orders o ON o.id=oi.order_id AND o.status=''COMPLETED''
JOIN product_variants v ON v.id=oi.variant_id
JOIN products p ON p.id=v.product_id
GROUP BY p.id, p.name;');

EXEC(N'CREATE VIEW v_ton_kho_thap AS
SELECT v.sku, p.name, i.quantity - i.reserved AS con_ban_duoc, i.low_stock_threshold
FROM inventories i
JOIN product_variants v ON v.id=i.variant_id
JOIN products p ON p.id=v.product_id
WHERE i.quantity - i.reserved <= i.low_stock_threshold;');

EXEC(N'CREATE VIEW v_don_theo_trang_thai AS
SELECT status, COUNT(*) AS so_don, SUM(total_amount) AS tong_tien
FROM orders GROUP BY status;');

COMMIT TRANSACTION;
PRINT N'Tạo CSDL thành công.';
END TRY
BEGIN CATCH
  IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
  THROW;
END CATCH;
GO

-- KIỂM TRA
SELECT COUNT(*) AS so_bang FROM sys.tables;            -- kết quả: 19
SELECT * FROM v_doanh_thu_thang ORDER BY thang;
SELECT * FROM v_san_pham_ban_chay ORDER BY da_ban DESC, doanh_thu DESC;
