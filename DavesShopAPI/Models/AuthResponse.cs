namespace DavesShopAPI.Models
{
    public class AuthResponse
    {
        public int UserId { get; set; }
        public required string Username { get; set; }
        public required string Email { get; set; }
        public required string Token { get; set; }
        public List<string> Roles { get; set; } = new List<string>();
    }
}
