using DavesShopAPI.Data;
using DavesShopAPI.Interfaces;
using DavesShopAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace DavesShopAPI.Services
{
    public class RoleService : IRoleService
    {
        private readonly ShopDbContext _context;

        public RoleService(ShopDbContext context)
        {
            _context = context;
        }

        public async Task<bool> AssignRoleToUserAsync(int userId, string roleName, int adminUserId)
        {
            // Check if the admin user has Admin role
            if (!await IsUserInRoleAsync(adminUserId, "Admin"))
            {
                return false;
            }

            User? user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return false;
            }

            Role? role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
            if (role == null)
            {
                return false;
            }

            // Check if user already has this role
            UserRole? existingUserRole = await _context.UserRoles
                .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == role.Id);

            if (existingUserRole != null)
            {
                return true; // Already has the role
            }

            _context.UserRoles.Add(new UserRole
            {
                UserId = userId,
                RoleId = role.Id,
                AssignedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveRoleFromUserAsync(int userId, string roleName, int adminUserId)
        {
            // Check if the admin user has Admin role
            if (!await IsUserInRoleAsync(adminUserId, "Admin"))
            {
                return false;
            }

            Role? role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
            if (role == null)
            {
                return false;
            }

            UserRole? userRole = await _context.UserRoles
                .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == role.Id);

            if (userRole == null)
            {
                return false;
            }

            _context.UserRoles.Remove(userRole);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<List<string>> GetUserRolesAsync(int userId)
        {
            List<string> roles = await _context.UserRoles
                .Where(ur => ur.UserId == userId)
                .Include(ur => ur.Role)
                .Select(ur => ur.Role.Name)
                .ToListAsync();

            return roles;
        }

        public async Task<bool> IsUserInRoleAsync(int userId, string roleName)
        {
            Role? role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
            if (role == null)
            {
                return false;
            }

            return await _context.UserRoles
                .AnyAsync(ur => ur.UserId == userId && ur.RoleId == role.Id);
        }
    }
}
