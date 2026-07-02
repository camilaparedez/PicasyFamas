using Microsoft.EntityFrameworkCore;
using NumberGuessGameApi.Models;

namespace NumberGuessGameApi.Data
{
    public class GameDbContext : DbContext
    {
        public GameDbContext(DbContextOptions<GameDbContext> options) : base(options)
        {
        }

        public DbSet<Player> Players => Set<Player>();
        public DbSet<Game> Games => Set<Game>();
        public DbSet<Attempt> Attempts => Set<Attempt>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Player
            modelBuilder.Entity<Player>(entity =>
            {
                entity.HasKey(p => p.Id);
                entity.HasIndex(p => p.Correo).IsUnique();
                entity.Property(p => p.Nombre).IsRequired();
                entity.Property(p => p.Apellido).IsRequired();
                entity.Property(p => p.Correo).IsRequired();
                entity.Property(p => p.Contraseña).IsRequired();
            });

            // Configure Game
            modelBuilder.Entity<Game>(entity =>
            {
                entity.HasKey(g => g.Id);
                entity.Property(g => g.NumeroSecreto).IsRequired().HasMaxLength(4);
                entity.Property(g => g.Estado).IsRequired();

                entity.HasOne(g => g.Player)
                      .WithMany(p => p.Games)
                      .HasForeignKey(g => g.PlayerId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Attempt
            modelBuilder.Entity<Attempt>(entity =>
            {
                entity.HasKey(a => a.Id);
                entity.Property(a => a.NumeroIntentado).IsRequired().HasMaxLength(4);

                entity.HasOne(a => a.Game)
                      .WithMany(g => g.Attempts)
                      .HasForeignKey(a => a.GameId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
