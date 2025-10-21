using WebApplication1.Models;
using WebApplication1.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();

// JWT Authentication (giữ nguyên từ TH2)
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", options =>
    {
        options.TokenValidationParameters = WebApplication1.Services.JwtService.GetValidationParameters();
    });

builder.Services.AddAuthorization();

// Configure Databases - DÙNG CÙNG DATABASE test2
builder.Services.AddDbContext<ProductDbContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("DefaultConnection"), // Dùng cùng connection string
        ServerVersion.AutoDetect(builder.Configuration.GetConnectionString("DefaultConnection"))
    ));

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// ==================== AUTH APIs (Bài TH2 - Giữ nguyên) ====================
app.MapPost("/login", (LoginRequest login) =>
{
    if (login.UserName == "root" && login.Password == "Dai-1234")
    {
        var token = WebApplication1.Services.JwtService.GenerateJwtToken(login.UserName);
        return Results.Json(new { token });
    }
    return Results.Unauthorized();
});

app.MapGet("/hello", () =>
{
    return "Xin chào, API đang chạy!";
});

app.MapGet("/auth", [Authorize] (HttpContext context) =>
{
    return $"This Successfully verified! Welcome back {context.User.Identity?.Name}";
});

// ==================== PRODUCT APIs (Bài TH3 - THÊM MỚI) ====================

// GET /products - Lấy danh sách sản phẩm
app.MapGet("/products", [Authorize] async (ProductDbContext context) =>
{
    var products = await context.Products.OrderByDescending(p => p.CreatedAt).ToListAsync();
    return Results.Ok(products);
});

// GET /products/{id} - Lấy thông tin chi tiết sản phẩm
app.MapGet("/products/{id}", [Authorize] async (int id, ProductDbContext context) =>
{
    var product = await context.Products.FindAsync(id);
    if (product == null) 
        return Results.NotFound(new { error = "Product not found" });
    return Results.Ok(product);
});

// POST /products - Thêm sản phẩm mới
app.MapPost("/products", [Authorize] async (Product product, ProductDbContext context) =>
{
    // Validation
    if (string.IsNullOrEmpty(product.Name) || product.Price < 0)
    {
        return Results.BadRequest(new { error = "Name and valid price are required" });
    }

    product.CreatedAt = DateTime.UtcNow;
    product.UpdatedAt = DateTime.UtcNow;

    context.Products.Add(product);
    await context.SaveChangesAsync();

    return Results.Created($"/products/{product.Id}", product);
});

// PUT /products/{id} - Cập nhật sản phẩm
app.MapPut("/products/{id}", [Authorize] async (int id, Product productUpdate, ProductDbContext context) =>
{
    if (id != productUpdate.Id) 
        return Results.BadRequest(new { error = "ID mismatch" });

    var existingProduct = await context.Products.FindAsync(id);
    if (existingProduct == null) 
        return Results.NotFound(new { error = "Product not found" });

    // Update fields
    existingProduct.Name = productUpdate.Name ?? existingProduct.Name;
    existingProduct.Description = productUpdate.Description ?? existingProduct.Description;
    existingProduct.Price = productUpdate.Price;
    existingProduct.Quantity = productUpdate.Quantity;
    existingProduct.UpdatedAt = DateTime.UtcNow;

    await context.SaveChangesAsync();
    return Results.NoContent();
});

// DELETE /products/{id} - Xóa sản phẩm
app.MapDelete("/products/{id}", [Authorize] async (int id, ProductDbContext context) =>
{
    var product = await context.Products.FindAsync(id);
    if (product == null) 
        return Results.NotFound(new { error = "Product not found" });

    context.Products.Remove(product);
    await context.SaveChangesAsync();

    return Results.NoContent();
});

app.Run("http://localhost:5170");