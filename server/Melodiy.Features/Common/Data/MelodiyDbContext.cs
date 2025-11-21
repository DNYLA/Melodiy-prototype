namespace Melodiy.Features.Common.Data;

using Melodiy.Features.Authentication.Entities;
using Melodiy.Features.Common.Data.Entities;
using Melodiy.Features.User.Entities;

using Microsoft.EntityFrameworkCore;

public class MelodiyDbContext(DbContextOptions<MelodiyDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    
    public DbSet<AuthenticationDetails> AuthenticationDetails => Set<AuthenticationDetails>();
    
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User -> AuthenticationDetails (1:1)
        modelBuilder.Entity<User>()
            .HasOne(u => u.AuthenticationDetails)
            .WithOne(a => a.User)
            .HasForeignKey<AuthenticationDetails>(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Configure User -> RefreshTokens (1:Many)
        modelBuilder.Entity<User>()
            .HasMany(u => u.RefreshTokens)
            .WithOne(rt => rt.User)
            .HasForeignKey(rt => rt.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Auto-discover entity configurations from assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MelodiyDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries()
                                   .Where(e => e is { Entity: BaseEntity, State: EntityState.Added or EntityState.Modified });

        foreach (var entry in entries)
        {
            var entity = (BaseEntity)entry.Entity;

            if (entry.State == EntityState.Added)
            {
                entity.CreatedAt = DateTime.UtcNow;
            }

            entity.UpdatedAt = DateTime.UtcNow;
        }
    }
}
