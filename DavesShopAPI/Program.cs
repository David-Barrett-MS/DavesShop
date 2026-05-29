using DavesShopAPI.Data;
using DavesShopAPI.Filters;
using DavesShopAPI.Interfaces;
using DavesShopAPI.Models;
using DavesShopAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Security.Cryptography;
using System.Text;

namespace DavesShopAPI
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            builder.Services.AddDbContext<ShopDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

            // Configure JWT settings
            builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
            var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>();

            // Configure JWT authentication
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
                    ValidIssuer = jwtSettings?.Issuer,
                    ValidAudience = jwtSettings?.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings?.SecretKey ?? ""))
                };
            });

            builder.Services.AddAuthorization();

            builder.Services.AddScoped<IAuthService, LocalAuthService>();
            builder.Services.AddScoped<IRoleService, RoleService>();
            builder.Services.AddScoped<IProductService, ProductService>();
            builder.Services.AddScoped<IOrderService, OrderService>();
            builder.Services.AddScoped<IReportService, ReportService>();

            builder.Services.AddControllers();

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme 
                {
                    In = ParameterLocation.Header,
                    Description = "Please enter token",
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    BearerFormat = "JWT",
                    Scheme = "bearer"
                });

                c.AddSecurityRequirement(doc =>
                {
                    var securityScheme = new OpenApiSecuritySchemeReference("Bearer", doc, null);
                    var securityRequirement = new OpenApiSecurityRequirement
                    {
                        { securityScheme, new List<string>() }
                    };
                    return securityRequirement;
                });
            });

            var app = builder.Build();

            // Initialize default admin user
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;
                InitializeDefaultAdmin(services);
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }

        private static void InitializeDefaultAdmin(IServiceProvider services)
        {
            try
            {
                var context = services.GetRequiredService<ShopDbContext>();
                context.Database.EnsureCreated();

                // Create default category with ID 0 if it doesn't exist
                if (!context.Categories.Any(c => c.Id == 0))
                {
                    // Use raw SQL to insert category with ID 0
                    context.Database.ExecuteSqlRaw(
                        "SET IDENTITY_INSERT Categories ON; " +
                        "INSERT INTO Categories (Id, Name, Description, CreatedAt) VALUES (0, 'Uncategorized', 'Default category for products without a specific category', GETUTCDATE()); " +
                        "SET IDENTITY_INSERT Categories OFF;"
                    );

                    Console.WriteLine("==============================================");
                    Console.WriteLine("DEFAULT CATEGORY CREATED");
                    Console.WriteLine("==============================================");
                    Console.WriteLine("Category ID: 0");
                    Console.WriteLine("Category Name: Uncategorized");
                    Console.WriteLine("==============================================");
                }

                // Check if Dave already exists
                if (context.Users.Any(u => u.Username == "Dave"))
                {
                    return;
                }

                // Generate random password
                string password = GenerateRandomPassword(16);

                // Create Dave admin user
                var daveUser = new User
                {
                    Username = "Dave",
                    Email = "dave@davesshop.com",
                    PasswordHash = HashPassword(password),
                    CreatedAt = DateTime.UtcNow
                };

                context.Users.Add(daveUser);
                context.SaveChanges();

                // Assign Admin role
                var adminRole = context.Roles.FirstOrDefault(r => r.Name == "Admin");
                if (adminRole != null)
                {
                    context.UserRoles.Add(new UserRole
                    {
                        UserId = daveUser.Id,
                        RoleId = adminRole.Id,
                        AssignedAt = DateTime.UtcNow
                    });
                    context.SaveChanges();
                }

                // Write password to console
                Console.WriteLine("==============================================");
                Console.WriteLine("DEFAULT ADMIN ACCOUNT CREATED");
                Console.WriteLine("==============================================");
                Console.WriteLine($"Username: Dave");
                Console.WriteLine($"Password: {password}");
                Console.WriteLine($"Email: dave@davesshop.com");
                Console.WriteLine("==============================================");
                Console.WriteLine("IMPORTANT: Save this password securely!");
                Console.WriteLine("==============================================");
            }
            catch (Exception ex)
            {
                var logger = services.GetRequiredService<ILogger<Program>>();
                logger.LogError(ex, "An error occurred while initializing the default admin user.");
            }
        }

        private static string GenerateRandomPassword(int length)
        {
            const string validChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890!@#$%^&*";
            var password = new char[length];

            for (int i = 0; i < length; i++)
            {
                password[i] = validChars[RandomNumberGenerator.GetInt32(validChars.Length)];
            }

            return new string(password);
        }

        private static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(hashedBytes);
        }
    }
}
