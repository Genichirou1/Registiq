using System;
using System.Collections.Generic;

namespace Registiq.Entities;

public partial class User
{
    public int UserId { get; set; }

    public string? Username { get; set; }

    public string? PasswordHash { get; set; }

    public string? Role { get; set; }

    public virtual ICollection<Log> Logs { get; set; } = new List<Log>();
}
