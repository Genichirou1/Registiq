using Registiq.Entities;

namespace Registiq.Services
{
    public static class UserSession
    {
        public static User? CurrentUser { get; set; }
    }
}
