using System.Text;
using FloraKozmetik.Data;
using FloraKozmetik.Models;
using FloraKozmetik.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace FloraKozmetik
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Veritabanı
            builder.Services.AddDbContext<AppDbContext>(options =>
            {
                options.UseSqlServer(builder.Configuration.GetConnectionString("SqlConnection"));
            });

            // Identity ekle
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 6;
                options.SignIn.RequireConfirmedEmail = false;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

            // Giriş/çıkış yönlendirme
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.LogoutPath = "/Account/Logout";
                options.AccessDeniedPath = "/Account/Login";
            });

            // JWT doğrulaması (API için).
            // Site cookie ile çalışmaya devam eder: AddIdentity varsayılan şemayı cookie yaptı, burada onu değiştirmiyoruz.
            // API controller'ları [Authorize(AuthenticationSchemes = "Bearer")] ile JWT'yi seçiyor.
            var jwtKey = builder.Configuration["Jwt:Key"];
            if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
                throw new InvalidOperationException("Jwt:Key ayarı eksik veya 32 karakterden kısa. appsettings.Development.json dosyasını kontrol edin.");

            builder.Services
                .AddAuthentication()
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = builder.Configuration["Jwt:Issuer"],
                        ValidateAudience = true,
                        ValidAudience = builder.Configuration["Jwt:Audience"],
                        ValidateLifetime = true,                 // süresi dolmuş token reddedilir
                        ClockSkew = TimeSpan.FromMinutes(1),     // varsayılan 5 dk tolerans yerine 1 dk
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
                    };
                });

            builder.Services.AddScoped<TokenService>();

            builder.Services.AddControllersWithViews();

            // API dokümantasyonu: Swagger, API endpoint'lerini tarayıp /swagger adresinde
            // test edilebilir bir arayüz oluşturur.
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "Flora Kozmetik API", Version = "v1" });

                // Swagger'da "Authorize" butonu: login'den aldığın token'ı buraya yapıştırınca
                // korumalı endpoint'lere "Authorization: Bearer <token>" header'ı otomatik eklenir.
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Login endpoint'inden aldığın token'ı yapıştır (başına 'Bearer' yazma)."
                });
                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                        },
                        Array.Empty<string>()
                    }
                });

                // Swagger'da sadece /api ile başlayan endpoint'ler görünsün (MVC sayfaları değil)
                options.DocInclusionPredicate((_, api) =>
                    api.RelativePath != null && api.RelativePath.StartsWith("api/"));
            });

            var app = builder.Build();

            // Seed data
            using (var scope = app.Services.CreateScope())
            {
                await SeedData.InitializeAsync(scope.ServiceProvider);
            }

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }
            else
            {
                // Swagger arayüzü sadece geliştirme ortamında açık: https://localhost:xxxx/swagger
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}