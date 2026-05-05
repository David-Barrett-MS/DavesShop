using DavesShopAPI.Data;
using DavesShopAPI.Interfaces;
using DavesShopAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace DavesShopAPI.Services
{
    public class LocalAuthService : IAuthService
    {
        private readonly ShopDbContext _context;
        private readonly JwtSettings _jwtSettings;

        public LocalAuthService(ShopDbContext context, IOptions<JwtSettings> jwtSettings)
        {
            _context = context;
            _jwtSettings = jwtSettings.Value;
        }

        public async Task<AuthResponse?> RegisterAsync(RegisterRequest request)
        {
            if (await _context.Users.AnyAsync(u => u.Username == request.Username))
            {
                return null;
            }

            if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            {
                return null;
            }

            User user = new User
            {
                Username = request.Username,
                Email = request.Email,
                PasswordHash = HashPassword(request.Password),
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Assign default "User" role
            Role? userRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == "User");
            if (userRole != null)
            {
                _context.UserRoles.Add(new UserRole
                {
                    UserId = user.Id,
                    RoleId = userRole.Id,
                    AssignedAt = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
            }

            // Load roles for response
            await _context.Entry(user).Collection(u => u.UserRoles).LoadAsync();
            foreach (var ur in user.UserRoles)
            {
                await _context.Entry(ur).Reference(x => x.Role).LoadAsync();
            }
            List<string> roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();

            return new AuthResponse
            {
                UserId = user.Id,
                Username = user.Username,
                Email = user.Email,
                Token = GenerateToken(user, roles),
                Roles = roles
            };
        }

        public async Task<AuthResponse?> LoginAsync(LoginRequest request)
        {
            User? user = await _context.Users
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Username == request.Username);

            if (user == null || !VerifyPassword(request.Password, user.PasswordHash))
            {
                return null;
            }

            user.LastLoginAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            List<string> roles = user.UserRoles.Select(ur => ur.Role.Name).ToList();

            return new AuthResponse
            {
                UserId = user.Id,
                Username = user.Username,
                Email = user.Email,
                Token = GenerateToken(user, roles),
                Roles = roles
            };
        }

        public async Task<bool> LogoutAsync(int userId)
        {
            User? user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return false;
            }

            return true;
        }

        public async Task<bool> DeleteUserAsync(int userId)
        {
            User? user = await _context.Users
                .Include(u => u.UserRoles)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return false;
            }

            // Remove user roles first
            _context.UserRoles.RemoveRange(user.UserRoles);

            // Delete any orders associated with the user
            List<Order> orders = await _context.Orders.Where(o => o.UserId == userId).ToListAsync();
            foreach (Order order in orders)
            {
                List<OrderItem> orderItems = await _context.OrderItems.Where(oi => oi.OrderId == order.Id).ToListAsync();
                _context.OrderItems.RemoveRange(orderItems);
            }
            _context.Orders.RemoveRange(orders);

            // Delete the user
            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return true;
        }

        private static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(hashedBytes);
        }

        private static bool VerifyPassword(string password, string hash)
        {
            var hashedInput = HashPassword(password);
            return hashedInput == hash;
        }

        private string GenerateToken(User user, List<string> roles)
        {
            SymmetricSecurityKey securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
            SigningCredentials credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            List<Claim> claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email)
            };

            foreach (string role in roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            JwtSecurityToken token = new JwtSecurityToken(
                issuer: _jwtSettings.Issuer,
                audience: _jwtSettings.Audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
