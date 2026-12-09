using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SIMS.API.Middlewares;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Application.Services;
using SIMS.Application.Validators;
using SIMS.Core.Interfaces;
using SIMS.Infrastructure.Data;
using SIMS.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

// 1. Database Context
builder.Services.AddSingleton(TimeProvider.System);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<SIMSDbContext>(options =>
    options.UseSqlServer(connectionString));

// 2. Repositories (DIP)
builder.Services.AddScoped<IStudentRepository, SqlServerStudentRepository>();
builder.Services.AddScoped<ICourseRepository, SqlServerCourseRepository>();
builder.Services.AddScoped<ILecturerRepository, SqlServerLecturerRepository>();
builder.Services.AddScoped<IEnrollmentRepository, SqlServerEnrollmentRepository>();
builder.Services.AddScoped<ISemesterRepository, SqlServerSemesterRepository>();
builder.Services.AddScoped<IDashboardRepository, SqlServerDashboardRepository>();
builder.Services.AddScoped<IAcademicRecordRepository, SqlServerAcademicRecordRepository>();
builder.Services.AddScoped<IUserAccountRepository, SqlServerUserAccountRepository>();
builder.Services.AddScoped<IClassRepository, SqlServerClassRepository>();

// 3. Validators (SRP)
builder.Services.AddScoped<IValidator<CreateStudentDto>, StudentValidator>();
builder.Services.AddScoped<IValidator<CreateCourseDto>, CourseValidator>();
builder.Services.AddScoped<IValidator<CreateLecturerDto>, LecturerValidator>();
builder.Services.AddScoped<IValidator<CreateEnrollmentDto>, EnrollmentValidator>();
builder.Services.AddScoped<IValidator<CreateSemesterDto>, SemesterValidator>();

// 4. Security & Authentication Services
builder.Services.AddScoped<IPasswordHasherService, PasswordHasherService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

// 5. Action Services
builder.Services.AddScoped<IAdminActions, AdminService>();
builder.Services.AddScoped<ILecturerActions, LecturerService>();
builder.Services.AddScoped<IStudentActions, StudentService>();

// 6. JWT Bearer Authentication Configuration
var jwtKey = builder.Configuration["Jwt:Key"] 
    ?? "SIMS_SuperSecretKey_ForAcademicDemonstration_2026_KeyMustBeLongEnough!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "SIMS.API";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "SIMS.Client";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// 7. CORS Configuration for React Client
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReactApp", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// 8. Web API & Swagger with Bearer Support
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "SIMS API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Enter the JWT token in the following format: Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Automatically seed initial accounts on startup
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<SIMSDbContext>();
    if (!app.Environment.IsEnvironment("Testing"))
        await dbContext.Database.MigrateAsync();
    await StartupDataTranslator.TranslateLegacyValuesAsync(dbContext);

    var authService = scope.ServiceProvider.GetRequiredService<IAuthService>();
    await authService.EnsureSeedDataAsync();
    await TimetableDataSeeder.SeedSampleSchedulesAsync(dbContext);
}

// Global Exception Middleware
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors("AllowReactApp");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Make Program accessible for WebApplicationFactory in integration tests
public partial class Program { }
