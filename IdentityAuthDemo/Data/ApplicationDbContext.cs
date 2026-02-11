using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IdentityAuthDemo.Data;

/// <summary>
/// EF Core context backed by the InMemory provider.
/// Inherits all Identity tables (Users, Roles, Claims, etc.) from IdentityDbContext.
/// </summary>
public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
}
