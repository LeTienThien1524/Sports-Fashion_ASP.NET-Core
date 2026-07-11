# SportsFashion - Website bán quần áo thể thao

SportsFashion là website bán quần áo thể thao được xây dựng bằng ASP.NET Core MVC và Entity Framework Core theo mô hình MVC (Model - View - Controller). Dự án cho phép khách hàng xem sản phẩm, thêm vào giỏ hàng, đặt hàng và thanh toán trực tuyến, đồng thời hỗ trợ quản trị viên quản lý sản phẩm, đơn hàng và danh mục thông qua trang quản trị.

## Tính năng chính

### Khách hàng

* Đăng ký và đăng nhập tài khoản
* Đăng nhập bằng Google
* Xem danh sách sản phẩm theo danh mục
* Xem chi tiết sản phẩm
* Thêm sản phẩm vào giỏ hàng
* Cập nhật số lượng sản phẩm trong giỏ hàng
* Đặt hàng trực tuyến
* Thanh toán bằng VNPay
* Xem lịch sử đơn hàng

### Quản trị viên

* Quản lý sản phẩm (Thêm, sửa, xóa)
* Quản lý danh mục sản phẩm
* Quản lý đơn hàng
* Quản lý người dùng
* Theo dõi doanh thu và thống kê cơ bản

## Công nghệ sử dụng

### Backend

* ASP.NET Core MVC (.NET 8)
* Entity Framework Core (Code First)
* SQL Server

### Frontend

* HTML5
* CSS3
* JavaScript
* Bootstrap 5

### Xác thực và thanh toán

* Google OAuth 2.0
* VNPay Payment Gateway

### Công cụ phát triển

* Visual Studio 2026
* Git & GitHub
* Docker (đang nghiên cứu và triển khai)

## Cấu trúc dự án

```text
SportsFashion/
│
├── Controllers/
├── Models/
├── Views/
├── Data/
├── Migrations/
├── wwwroot/
├── appsettings.json
└── Program.cs
```

## Hướng dẫn cài đặt

### 1. Clone dự án

```bash
git clone https://github.com/LeTienThien1524/Sports-Fashion_ASP.NET-Core.git
```

### 2. Di chuyển vào thư mục dự án

```bash
cd Sports-Fashion_ASP.NET-Core
```

### 3. Cấu hình chuỗi kết nối cơ sở dữ liệu

Mở file `appsettings.json` và chỉnh sửa:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=DESKTOP-6ME8KSM;Database=SportsFashionDB;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

### 4. Cập nhật cơ sở dữ liệu

```bash
dotnet ef database update
```

### 5. Chạy ứng dụng

```bash
dotnet run
```

Ứng dụng sẽ chạy tại địa chỉ:

```text
http://localhost:5154
```

## Hình ảnh giao diện
## Trang chủ

![Trang chủ](SportsFashion/docs/images/home.png)

## Chi tiết sản phẩm

![Chi tiết sản phẩm](SportsFashion/docs/images/product_detail.png)

## Giỏ hàng

![Giỏ hàng](SportsFashion/docs/images/cart.png)

## Thanh toán VNPay

![VNPay](SportsFashion/docs/images/checkout_vnpay.png)

## Trang quản trị

![Dashboard Admin](SportsFashion/docs/images/dashboard_1.png)
![Dashboard Admin](SportsFashion/docs/images/dashboard_2.png)

## Hướng phát triển trong tương lai

* Đóng gói ứng dụng bằng Docker
* Triển khai lên môi trường thực tế
* Bổ sung chức năng tìm kiếm và lọc sản phẩm
* Đánh giá và bình luận sản phẩm
* Gửi email xác nhận đơn hàng
* Xây dựng REST API phục vụ ứng dụng di động
* Tích hợp CI/CD

## Tác giả

**Lê Tiến Thiên**

* GitHub: https://github.com/LeTienThien1524
* LinkedIn: https://www.linkedin.com/in/ltthien1524

## Mục đích dự án

Dự án được xây dựng nhằm mục đích học tập, thực hành phát triển ứng dụng web bằng ASP.NET Core MVC và sử dụng làm dự án cá nhân trong hồ sơ xin thực tập vị trí .NET Developer.
