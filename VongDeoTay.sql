-- 1. XÓA DB CŨ NẾU ĐÃ TỒN TẠI VÀ TẠO MỚI
USE master;
GO
IF DB_ID('QuanLyBanVongDeoTay') IS NOT NULL
BEGIN
    ALTER DATABASE QuanLyBanVongDeoTay SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE QuanLyBanVongDeoTay;
END
GO

CREATE DATABASE QuanLyBanVongDeoTay;
GO
USE QuanLyBanVongDeoTay;
GO

-- ==========================================
-- TẠO CÁC BẢNG (TABLES)
-- ==========================================

-- 1. Bảng Vai Trò (Phân quyền Admin / User)
CREATE TABLE Roles (
    RoleID INT PRIMARY KEY,
    RoleName VARCHAR(50) NOT NULL
);

-- 2. Bảng Người Dùng (Đã bổ sung cột Username)
CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    Username VARCHAR(50) UNIQUE,  -- Tên tài khoản đăng nhập
    Email VARCHAR(100) UNIQUE NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    FullName NVARCHAR(100) NOT NULL,
    Phone VARCHAR(15),
    Address NVARCHAR(255),
    RoleID INT FOREIGN KEY REFERENCES Roles(RoleID),
    IsActive BIT DEFAULT 1
);

-- 3. BẢNG DANH MỤC (BẢNG MỚI THÊM)
CREATE TABLE Categories (
    CategoryID INT IDENTITY(1,1) PRIMARY KEY,
    CategoryName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(255)
);

-- 4. Bảng Sản Phẩm (Đã bổ sung CategoryID)
CREATE TABLE Products (
    ProductID INT IDENTITY(1,1) PRIMARY KEY,
    CategoryID INT FOREIGN KEY REFERENCES Categories(CategoryID), -- Liên kết danh mục
    ProductName NVARCHAR(200) NOT NULL,
    Description NTEXT,
    Price DECIMAL(18,2) NOT NULL,
    ImageUrl VARCHAR(255),
    StockQuantity INT NOT NULL,
    CreatedAt DATETIME DEFAULT GETDATE()
);

-- 5. Bảng Ảnh Phụ của Sản Phẩm
CREATE TABLE ProductImages (
    ImageId INT PRIMARY KEY IDENTITY(1,1),
    ProductId INT FOREIGN KEY REFERENCES Products(ProductId),
    ImageUrl NVARCHAR(MAX) NOT NULL
);

-- 6. Bảng Đánh Giá (Review)
CREATE TABLE Reviews (
    ReviewID INT IDENTITY(1,1) PRIMARY KEY,
    ProductID INT FOREIGN KEY REFERENCES Products(ProductID),
    UserID INT FOREIGN KEY REFERENCES Users(UserID),
    Rating INT CHECK (Rating >= 1 AND Rating <= 5),
    Comment NVARCHAR(500),
    ReviewDate DATETIME DEFAULT GETDATE()
);

-- 7. Bảng Đơn Hàng
CREATE TABLE Orders (
    OrderID INT IDENTITY(1,1) PRIMARY KEY,
    UserID INT FOREIGN KEY REFERENCES Users(UserID),
    OrderDate DATETIME DEFAULT GETDATE(),
    TotalAmount DECIMAL(18,2) NOT NULL,
    PaymentMethod NVARCHAR(50), -- VD: 'QR Code', 'COD'
    Status NVARCHAR(50) DEFAULT N'Chờ xử lý'
);

-- 8. Bảng Chi Tiết Đơn Hàng
CREATE TABLE OrderDetails (
    OrderDetailID INT IDENTITY(1,1) PRIMARY KEY,
    OrderID INT FOREIGN KEY REFERENCES Orders(OrderID),
    ProductID INT FOREIGN KEY REFERENCES Products(ProductID),
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(18,2) NOT NULL
);

-- 9. Bảng Liên Hệ
CREATE TABLE Contacts (
    ContactID INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(100),
    Email VARCHAR(100),
    Message NTEXT,
    CreatedDate DATETIME DEFAULT GETDATE(),
    IsRead BIT DEFAULT 0
);

-- ==========================================
-- THÊM DỮ LIỆU MẪU (INSERT INTO)
-- ==========================================

-- Thêm quyền
INSERT INTO Roles (RoleID, RoleName) VALUES (1, 'Admin'), (2, 'User');

-- Thêm Users
INSERT INTO Users (Username, Email, PasswordHash, FullName, Phone, Address, RoleID) VALUES 
('admin_loc', 'admin@gmail.com', 'admin123', N'Quản Trị Viên Lộc', '0987654321', N'Cần Thơ', 1),
('khachhang01', 'khachhang@gmail.com', 'user123', N'Nguyễn Văn Khách', '0123456789', N'TP. Hồ Chí Minh', 2);

-- Thêm Danh Mục Mẫu (THÊM MỚI)
INSERT INTO Categories (CategoryName, Description) VALUES 
(N'Vòng tay Bạc', N'Trang sức bạc 925 cao cấp'),
(N'Vòng tay Đá Phong Thủy', N'Đá tự nhiên mang lại may mắn'),
(N'Vòng tay Da', N'Phụ kiện da thật nam tính'),
(N'Vòng tay Trầm Hương', N'Hương thơm thư giãn, tâm linh');

-- Thêm Sản phẩm (Đã map đúng CategoryID: 1-Bạc, 2-Đá, 3-Da, 4-Trầm Hương)
INSERT INTO Products (CategoryID, ProductName, Description, Price, ImageUrl, StockQuantity) VALUES 
(1, N'Vòng tay Bạc Sterling 925 Nam Tính', N'Vòng tay bạc nguyên chất, thiết kế mắc xích Cuba cực kỳ nam tính và sang trọng.', 650000, '/images/products/vong-bac.jpg', 50),
(2, N'Vòng tay Đá Phong Thủy Mắt Hổ', N'Sợi vòng làm từ đá mắt hổ tự nhiên, mang lại may mắn, bình an và tài lộc cho chủ nhân.', 350000, '/images/products/vong-da.jpg', 30),
(3, N'Vòng tay Da Bò Thật Khóa Thép', N'Chất liệu da bò tự nhiên 100% kết hợp khóa thép không gỉ sành điệu, phong cách bụi bặm.', 250000, '/images/products/vong-da-bo.jpg', 100),
(4, N'Vòng tay Trầm Hương Tự Nhiên', N'Hương thơm dịu nhẹ, giúp tinh thần thư giãn, giảm stress hiệu quả.', 850000, '/images/products/vong-tram.jpg', 20);

-- Thêm ảnh phụ cho các sản phẩm
INSERT INTO ProductImages (ProductId, ImageUrl) VALUES 
(1, '/images/products/vong1_detail1.jpg'),
(1, '/images/products/vong1_detail2.jpg'),
(1, '/images/products/vong1_detail3.jpg'),
(2, '/images/products/vong-da-detail1.jpg'),
(2, '/images/products/vong-da-detail2.jpg'),
(3, '/images/products/vong-da-bo-detail1.jpg'),
(3, '/images/products/vong-da-bo-detail2.jpg'),
(4, '/images/products/vong-tram-detail1.jpg'),
(4, '/images/products/vong-tram-detail2.jpg');

-- Thêm Đánh giá mẫu
INSERT INTO Reviews (ProductID, UserID, Rating, Comment) VALUES 
(1, 2, 5, N'Vòng rất đẹp, sáng bóng, đúng như hình quảng cáo!'),
(2, 2, 4, N'Đá mát lạnh, đeo vừa tay, shop giao hàng nhanh.');

-- Thêm Đơn hàng mẫu
INSERT INTO Orders (UserID, OrderDate, TotalAmount, PaymentMethod, Status) VALUES 
(2, DATEADD(DAY, -2, GETDATE()), 1000000, 'QR Code', N'Đã thanh toán');

-- Thêm Chi tiết đơn hàng
INSERT INTO OrderDetails (OrderID, ProductID, Quantity, UnitPrice) VALUES 
(1, 1, 1, 650000),
(1, 2, 1, 350000);

GO

USE QuanLyBanVongDeoTay;
GO

-- 1. THÊM 4 SẢN PHẨM HIỆN ĐẠI MỚI (CategoryID: 1-Bạc, 3-Da)
-- Chúng ta sẽ lấy ID vừa chèn để insert vào bảng ProductImages
DECLARE @ID5 INT, @ID6 INT, @ID7 INT, @ID8 INT;

INSERT INTO Products (CategoryID, ProductName, Description, Price, ImageUrl, StockQuantity) 
VALUES (1, N'Vòng Cuff Bạc Minimalist', N'Thiết kế dạng hở (cuff) tối giản, bạc Ý cao cấp mài mờ, phù hợp phối với đồng hồ.', 590000, '/images/products/silver-cuff.jpg', 25);
SET @ID5 = SCOPE_IDENTITY();

INSERT INTO Products (CategoryID, ProductName, Description, Price, ImageUrl, StockQuantity) 
VALUES (3, N'Vòng Da Đan Handmade Urban', N'Sợi da lộn đan ba lớp chắc chắn, phối charm kim loại đen mờ phong cách đường phố.', 320000, '/images/products/urban-leather.jpg', 40);
SET @ID6 = SCOPE_IDENTITY();

INSERT INTO Products (CategoryID, ProductName, Description, Price, ImageUrl, StockQuantity) 
VALUES (1, N'Vòng Tay Cuban Link Bạc', N'Mắt xích Cuban bản lớn, được đánh bóng thủ công tạo độ phản chiếu cực sang trọng.', 750000, '/images/products/cuban-link.jpg', 15);
SET @ID7 = SCOPE_IDENTITY();

INSERT INTO Products (CategoryID, ProductName, Description, Price, ImageUrl, StockQuantity) 
VALUES (3, N'Vòng Da Phối Khóa Nam Châm', N'Da bò thật 100%, khóa nam châm thông minh bằng thép y tế cực kỳ bền bỉ và hiện đại.', 450000, '/images/products/magnetic-leather.jpg', 20);
SET @ID8 = SCOPE_IDENTITY();

-- 2. THÊM 3 ẢNH CHI TIẾT CHO MỖI SẢN PHẨM MỚI
INSERT INTO ProductImages (ProductId, ImageUrl) VALUES 
-- Ảnh chi tiết cho Vòng Cuff Bạc
(@ID5, '/images/products/cuff-detail-1.jpg'),
(@ID5, '/images/products/cuff-detail-2.jpg'),
(@ID5, '/images/products/cuff-detail-3.jpg'),

-- Ảnh chi tiết cho Vòng Da Urban
(@ID6, '/images/products/urban-detail-1.jpg'),
(@ID6, '/images/products/urban-detail-2.jpg'),
(@ID6, '/images/products/urban-detail-3.jpg'),

-- Ảnh chi tiết cho Dây Cuban
(@ID7, '/images/products/cuban-detail-1.jpg'),
(@ID7, '/images/products/cuban-detail-2.jpg'),
(@ID7, '/images/products/cuban-detail-3.jpg'),

-- Ảnh chi tiết cho Vòng Da Khóa Nam Châm
(@ID8, '/images/products/magnetic-detail-1.jpg'),
(@ID8, '/images/products/magnetic-detail-2.jpg'),
(@ID8, '/images/products/magnetic-detail-3.jpg');

GO