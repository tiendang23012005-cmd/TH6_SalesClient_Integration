# TH6 – Kết nối quy trình và kiểm thử dịch vụ

Client bán hàng viết bằng **Blazor Server (.NET 8)**, kết nối 4 dịch vụ đã làm ở các bài trước.

Quy trình: đăng nhập → chọn sản phẩm → đặt hàng → cập nhật tồn kho → hoàn thành hoặc hủy đơn → báo cáo.

## Các dịch vụ cần chạy (profile https)

| Dịch vụ | Địa chỉ | Mã nguồn |
|---|---|---|
| Auth | https://localhost:7016 | [AuthService](https://github.com/tiendang23012005-cmd/AuthService) |
| Product | https://localhost:7059 | [ProductServiceTH3](https://github.com/tiendang23012005-cmd/ProductServiceTH3) |
| Order | https://localhost:7072 | [OrderManagementService](https://github.com/tiendang23012005-cmd/OrderManagementService_TH4_SOA) |
| Report | https://localhost:7005 | [ReportingService](https://github.com/tiendang23012005-cmd/ReportingService_TH5_SOA) |

## Yêu cầu với ProductService
ReportingService cần giá gốc `cost` của sản phẩm.

1. Chạy trong SQL Server:
```sql
USE ProductDB;
ALTER TABLE Products ADD cost DECIMAL(10,2) NULL;
GO
UPDATE Products SET cost = ROUND(price * 0.7, 2);  -- giá gốc mẫu
```
2. `Models/Product.cs`: thêm `public decimal? cost { get; set; }`
3. `Data/ProductDbContext.cs`, trong `OnModelCreating`: thêm `modelBuilder.Entity<Product>().Property(x => x.cost).HasColumnType("decimal(10,2)");`
4. `Controllers/ProductsController.cs`, hàm `UpdateProduct`: thêm `product.cost = request.cost ?? product.cost;`

## Chạy client
```bash
dotnet dev-certs https --trust
dotnet run
```
Mở http://localhost:5500 và đăng nhập bằng tài khoản trong AuthDB. Địa chỉ dịch vụ sửa trong `appsettings.json`.

## API được gọi (xem `Services/ApiClient.cs`)

| Chức năng | API |
|---|---|
| Đăng nhập | `POST /api/auth/login` |
| Sản phẩm | `GET /products`, `GET /products/{id}`, `PUT /products/{id}` |
| Đơn hàng | `GET /orders`, `POST /orders`, `POST /order_items`, `PUT /orders/{id}` |
| Tạo báo cáo | `POST /reports/orders`, `POST /reports/products` |
| Thống kê | `GET /reports/orders[/{id}]`, `GET /reports/products[/{id}]` |
