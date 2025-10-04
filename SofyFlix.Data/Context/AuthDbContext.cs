using Microsoft.EntityFrameworkCore;
using SofyFlix.Data.Models;

namespace SofyFlix.Data.Context;

public class AuthDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    
    public DbSet<Role> Roles { get; set; }
    
    public DbSet<UserRole> UserRoles { get; set; }
    
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options) { }
}