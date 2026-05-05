namespace DavesShopAPI.Interfaces
{
    public interface IRoleService
    {
        Task<bool> AssignRoleToUserAsync(int userId, string roleName, int adminUserId);
        Task<bool> RemoveRoleFromUserAsync(int userId, string roleName, int adminUserId);
        Task<List<string>> GetUserRolesAsync(int userId);
        Task<bool> IsUserInRoleAsync(int userId, string roleName);
    }
}
