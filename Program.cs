using BasicAPI.Data;
using BasicAPI.Repositories;
using BasicAPI.Services;
using Microsoft.EntityFrameworkCore;
using BasicAPI.Middleware;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// Swagger UI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add DbContext with PostgreSQL connection string
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"));
});

// Add repository
builder.Services.AddScoped<IProductRepository, ProductRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

// Add service
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<AuthService>();

// add controllers
builder.Services.AddControllers();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
     app.UseSwagger();
    app.UseSwaggerUI();
    
}

app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    Console.WriteLine($"[API Request] {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC - {context.Request.Method} {context.Request.Path}");

    await next();

    Console.WriteLine($"[API Response] {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC - {context.Request.Method} {context.Request.Path} - StatusCode: {context.Response.StatusCode}");
});

app.UseMiddleware<GlobalExceptionMiddleware>();
app.MapControllers();
app.Run();

