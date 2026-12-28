using System.Text.Json.Serialization;
using BugProject.Application;
using BugProject.Infrastructure;
using BugProject.Infrastructure.Persistence;
using BugProject.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<StockFlowDbContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("StockFlow")
    ?? throw new InvalidOperationException("Connection string 'StockFlow' is required.")));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IReportService, ReportService>();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "StockFlow API v1");
        options.RoutePrefix = "swagger";
    });
}
app.UseHttpsRedirection();
app.MapControllers();
app.MapGet("/health/live", () => Results.Ok(new { status = "Healthy" })).ExcludeFromDescription();
app.MapGet("/health/ready", async (StockFlowDbContext db, CancellationToken cancellationToken) =>
{
    await db.Categories.AsNoTracking().Select(category => category.Id).Take(1).ToListAsync(cancellationToken);
    return Results.Ok(new { status = "Ready" });
}).ExcludeFromDescription();
app.Run();

public partial class Program;
