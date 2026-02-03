using Microsoft.EntityFrameworkCore;
using TelegramReminderBot.Models;

namespace TelegramReminderBot.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Event> Events { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(entity =>
        {
            entity.ToTable("events");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Title).HasColumnName("title").HasMaxLength(255).IsRequired();
            entity.Property(e => e.StartTime).HasColumnName("start_time").IsRequired();
            entity.Property(e => e.NotifyBefore).HasColumnName("notify_before").HasDefaultValue(0);
            entity.Property(e => e.IsNotified).HasColumnName("is_notified").HasDefaultValue(false);
            entity.Property(e => e.CreatedAt).HasColumnName("created_at");
            
            entity.HasIndex(e => e.StartTime);
            entity.HasIndex(e => new { e.IsNotified, e.StartTime });
        });
    }
}
