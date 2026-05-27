using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.ArchivingServices;
using InventorySystemBackend.Services.EmployeeServices;
using InventorySystemBackend.Services.ProductServices;
using InventorySystemBackend.Services.RequestServices;
using InventorySystemBackend.Services.DeliveryServices;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

using System.Text;

var builder = WebApplication.CreateBuilder(args);


/*
 *  This section is for CORS config to allow frontend to access the backend
 */

builder.Services.AddCors(options =>
{

    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

/*
 *  This section is for the backend-based authorization
 */

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("OwnerOnly", policy =>
        policy.RequireRole("owner"));

    options.AddPolicy("AdminOrAbove", policy =>
        policy.RequireRole("admin", "owner"));

    options.AddPolicy("ManagerOrAbove", policy =>
        policy.RequireRole("manager", "owner"));

    options.AddPolicy("InventoryStaffOrAbove", policy =>
        policy.RequireRole("staff", "manager", "owner"));

    options.AddPolicy("CashierOrAbove", policy =>
        policy.RequireRole("owner", "manager", "cashier"));

    // just in case we need a policy that allows all roles
    options.AddPolicy("AnyRole", policy =>
        policy.RequireRole("owner", "admin", "manager", "staff", "cashier"));
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

/*
 *  Swagger config idk
 */

builder.Services.AddSwaggerGen(options =>
{
    const string schemeId = "Bearer";

    options.AddSecurityDefinition(schemeId, new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter your JWT token only"
    });

    // Reversed back to your original working setup!
    options.AddSecurityRequirement(document =>
    {
        return new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecuritySchemeReference("Bearer", document),
                new List<string>()
            }
        };
    });
});


builder.Services.AddDbContext<DatabaseContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("ConnString")));


/*
 *  This section is for authentication config
 */

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; //gawing true sa final product
    options.SaveToken = true;
    options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
    {
        ValidIssuer = builder.Configuration["JwtConfig:Issuer"],
        ValidAudience = builder.Configuration["JwtConfig:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtConfig:Key"]!)),
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true
    };
});

// --- DEPENDENCY INJECTION SERVICES ---
builder.Services.AddScoped<AccountArchivingService>();
builder.Services.AddScoped<ProductArchivingService>();
builder.Services.AddScoped<EmployeeCreationService>();
builder.Services.AddScoped<EmployeeUpdateAuthService>();
builder.Services.AddScoped<EmployeeUpdateProfileService>();
builder.Services.AddScoped<DiscountApplyingService>();
builder.Services.AddScoped<POSInventoryService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<POSService>();
builder.Services.AddScoped<ProductAddingService>();
builder.Services.AddScoped<ProductUpdatingService>();

// Request & Delivery Services
builder.Services.AddScoped<CreateRequestService>();
builder.Services.AddScoped<RequestApprovalService>();
builder.Services.AddScoped<CreateFromRequestService>();
builder.Services.AddScoped<ReceiveDeliveryService>();
builder.Services.AddScoped<DeliveryDispatchService>();
builder.Services.AddScoped<DeliveryInventoryService>();
builder.Services.AddScoped<CloseRequestService>();

// 🚀 FIXED: Registered the DeliveryService here!
builder.Services.AddScoped<DeliveryService>();

builder.Services.AddScoped<JwtService>();

var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run("http://localhost:5000");