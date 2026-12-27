using System.Net.Http.Headers;
using System.Text.Json;

namespace SalesClient.Services;

public record Product(int id, string name, string? description, decimal price, decimal? cost, int quantity);
public record OrderItem(int ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal TotalPrice);
public record Order(int Id, string CustomerName, string CustomerEmail, decimal TotalAmount, string Status, List<OrderItem> Items);
public record OrderReport(int OrderId, decimal TotalRevenue, decimal TotalCost, decimal TotalProfit);
public record ProductReport(int ProductId, int TotalSold, decimal Revenue, decimal Cost, decimal Profit, int StockQuantity);
public record LoginResult(string UserName, string Token);
public record Line(int ProductId, int Quantity);

/// Nơi DUY NHẤT gọi sang các dịch vụ khác. Địa chỉ nằm trong appsettings.json.
public class ApiClient(IConfiguration config)
{
    static readonly HttpClient Http = new(new HttpClientHandler
    {   // chỉ dùng cho localhost với chứng chỉ dev
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    });
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    string? token;
    public List<string> Log { get; } = [];

    async Task<string> Send(HttpMethod method, string service, string path, object? body = null)
    {
        var url = config[$"Services:{service}"] + path;
        using var req = new HttpRequestMessage(method, url);
        if (body != null) req.Content = JsonContent.Create(body);
        if (token != null) req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        HttpResponseMessage res;
        try { res = await Http.SendAsync(req); }
        catch (HttpRequestException) { throw new Exception($"Không kết nối được {url}. Dịch vụ đã chạy chưa?"); }
        Log.Insert(0, $"{method} {url} → {(int)res.StatusCode}");
        var text = await res.Content.ReadAsStringAsync();
        if (!res.IsSuccessStatusCode)
            throw new Exception((int)res.StatusCode == 401 ? "Sai tài khoản hoặc phiên đăng nhập đã hết hạn." : $"Lỗi {(int)res.StatusCode}: {text}");
        return text;
    }
    async Task<T> Get<T>(string service, string path) => JsonSerializer.Deserialize<T>(await Send(HttpMethod.Get, service, path), Json)!;

    // ---- AuthService ----
    public async Task<string> Login(string userName, string password)          // POST /api/auth/login
    {
        var r = JsonSerializer.Deserialize<LoginResult>(await Send(HttpMethod.Post, "Auth", "api/auth/login", new { userName, password }), Json)!;
        token = r.Token;
        return r.UserName;
    }

    // ---- ProductService ----
    public Task<List<Product>> GetProducts() => Get<List<Product>>("Product", "products");                 // GET /products
    public async Task ChangeStock(int id, int delta)                                                      // GET + PUT /products/{id}
    {
        var p = await Get<Product>("Product", $"products/{id}");
        await Send(HttpMethod.Put, "Product", $"products/{id}", p with { quantity = p.quantity + delta });
    }

    // ---- OrderManagementService ----
    public Task<List<Order>> GetOrders() => Get<List<Order>>("Order", "orders");                           // GET /orders
    public async Task<Order> CreateOrder(string customerName, string customerEmail, Line first) =>         // POST /orders
        JsonSerializer.Deserialize<Order>(await Send(HttpMethod.Post, "Order", "orders",
            new { customerName, customerEmail, items = new[] { first } }), Json)!;
    public Task AddItem(int orderId, Line l) =>                                                           // POST /order_items
        Send(HttpMethod.Post, "Order", "order_items", new { orderId, l.ProductId, l.Quantity });
    public Task SetStatus(int id, string status) => Send(HttpMethod.Put, "Order", $"orders/{id}", new { status }); // PUT /orders/{id}

    // ---- ReportingService ----
    public async Task GenerateReports()
    {
        await Send(HttpMethod.Post, "Report", "reports/orders");     // phải tạo trước
        await Send(HttpMethod.Post, "Report", "reports/products");
    }
    public Task<List<OrderReport>> OrderReports() => Get<List<OrderReport>>("Report", "reports/orders");
    public Task<OrderReport> OrderReport(int id) => Get<OrderReport>("Report", $"reports/orders/{id}");
    public Task<List<ProductReport>> ProductReports() => Get<List<ProductReport>>("Report", "reports/products");
    public Task<ProductReport> ProductReport(int id) => Get<ProductReport>("Report", $"reports/products/{id}");
}
