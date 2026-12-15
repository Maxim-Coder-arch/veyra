using System.Security.Cryptography.X509Certificates;
using Backend.Models;
using Microsoft.EntityFrameworkCore;
namespace Backend.ApplicationContext;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) {  }

    public DbSet<User> User { get; set; }
    public DbSet<Channel> Channels { get; set; }
    public DbSet<Video> Videos { get; set; }
    public DbSet<Category> Categories { get; set; }

}

