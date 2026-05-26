using HairSalonVN.API.Helpers;
using HairSalonVN.API.Middleware;
using HairSalonVN.API.Services;
using HairSalonVN.API.Services.Interfaces;
using HairSalonVN.API.Services.Repositories;
using HairSalonVN.API.Services.Repositories.Interfaces;
using HairSalonVN.Database;
using HairSalonVN.Database.Constants;
using HairSalonVN.Database.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddDbContext<SalonDbContext>(opt =>
    opt.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sql => sql.EnableRetryOnFailure(3)));
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAppointmentService>(sp =>
{
    var ctx = sp.GetRequiredService<SalonDbContext>();
    var email = sp.GetRequiredService<EmailService>();
    return new AppointmentService(
        sp.GetRequiredService<IRepository<Appointment>>(),
        sp.GetRequiredService<IRepository<Service>>(),
        sp.GetRequiredService<IRepository<WorkingHour>>(),
        sp.GetRequiredService<IRepository<Staff>>(),
        ctx,
        email);
});
builder.Services.AddScoped<IServiceService, ServiceService>();
builder.Services.AddScoped<IStaffService, HairSalonVN.API.Services.StaffService>();
builder.Services.AddScoped<JwtHelper>();
builder.Services.AddScoped<EmailService>();


var jwt = builder.Configuration.GetSection("JwtSettings");
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.Zero,  
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt["SecretKey"]!)),
        };
    });

builder.Services.AddAuthorization(opt =>
{
    opt.AddPolicy("AdminOnly",
        p => p.RequireRole(Roles.Admin));
    opt.AddPolicy("StaffOnly",
        p => p.RequireRole(Roles.Staff));
    opt.AddPolicy("StaffAdmin",
        p => p.RequireRole(Roles.Admin, Roles.Staff));
    opt.AddPolicy("CustomerOnly",
        p => p.RequireRole(Roles.Customer));
});

builder.Services.AddCors(opt =>
{
    opt.AddDefaultPolicy(p =>
        p.SetIsOriginAllowed(_ => true)
         .AllowAnyHeader()
         .AllowAnyMethod()
         .AllowCredentials());
    opt.AddPolicy("AllowMVC", p =>
        p.SetIsOriginAllowed(_ => true)
         .AllowAnyHeader()
         .AllowAnyMethod()
         .AllowCredentials());
});

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "LUXE Hair Salon API",
        Version = "v1",
        Description = "REST API cho hệ thống đặt lịch salon tóc cao cấp LUXE Hair Salon"
    });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Nhập JWT token (không cần prefix Bearer)"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement {{
        new OpenApiSecurityScheme {
            Reference = new OpenApiReference
                { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
        },
        Array.Empty<string>()
    }});
});

builder.Services.AddResponseCompression(o => o.EnableForHttps = true);

builder.Services.AddControllers()
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNamingPolicy =
            System.Text.Json.JsonNamingPolicy.CamelCase;
    });

var app = builder.Build();

// Áp dụng migration khi khởi động API (đồng bộ schema + seed mới)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
    
    // Kiểm tra xem bảng Services đã tồn tại chưa (database đã được setup)
    var result = db.Database.SqlQueryRaw<int>(
        @"IF OBJECT_ID('dbo.Services', 'U') IS NOT NULL SELECT 1 ELSE SELECT 0").AsEnumerable().FirstOrDefault();
    var tablesAlreadyExist = result == 1;
    
    if (tablesAlreadyExist)
    {
        // Database đã được setup - đánh dấu tất cả pending migrations là đã apply
        var pendingMigrations = db.Database.GetPendingMigrations().ToList();
        foreach (var migration in pendingMigrations)
        {
            db.Database.ExecuteSqlRaw(
                $@"IF NOT EXISTS (SELECT 1 FROM __EFMigrationsHistory WHERE MigrationId = '{migration}')
                   INSERT INTO __EFMigrationsHistory (MigrationId, ProductVersion) VALUES ('{migration}', '8.0.0')");
        }
        Console.WriteLine("Database already initialized, skipping migrations.");
    }
    else
    {
        // Chưa có bảng - chạy migrate bình thường
        db.Database.Migrate();
        Console.WriteLine("Database migrations applied successfully.");
    }
}

app.UseMiddleware<ExceptionMiddleware>();  // 1. Bắt mọi exception
if (app.Environment.IsDevelopment())
{ app.UseSwagger(); app.UseSwaggerUI(); }
app.UseCors("AllowMVC");             // 2. CORS - phải TRƯỚC Auth
app.UseHttpsRedirection();           // 3. Redirect HTTP → HTTPS
app.UseResponseCompression();         // 4. Nén response
app.UseAuthentication();              // 5. Xử lý JWT
app.UseAuthorization();               // 6. Kiểm tra Policy
app.MapControllers();
app.Run();
