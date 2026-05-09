namespace SocietiesManagementSystem.Infrastructure
{
    internal sealed class Session
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Role { get; set; }
    }
}
