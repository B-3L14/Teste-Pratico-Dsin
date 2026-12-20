using Microsoft.EntityFrameworkCore;
using Teste_Pratico.Domain.Enums;

namespace Teste_Pratico.Infrastructure.Data
{
    public class Context : DbContext
    {
        public Context(DbContextOptions<Context> options) : base(options)
        {
        }

        public DbSet<Domain.Entities.User> Users { get; set; } 
        public DbSet<Domain.Entities.Treatment> Treatments { get; set; }
        public DbSet<Domain.Entities.Appointment> Appointments { get; set; }
        public DbSet<Domain.Entities.AppointmentItem> AppointmentItems { get; set; }
        public DbSet<Domain.Entities.BusinessHour> BusinessHours { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Domain.Entities.User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<Domain.Entities.User>()
                .HasMany(u => u.Appointments)
                .WithOne(a => a.User)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Domain.Entities.Appointment>()
                .HasMany(a => a.AppointmentItems)
                .WithOne(ai => ai.Appointment)
                .HasForeignKey(ai => ai.AppointmentId);

            modelBuilder.Entity<Domain.Entities.AppointmentItem>()
                .HasOne(ai => ai.Treatment)
                .WithMany()
                .HasForeignKey(ai => ai.TreatmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Domain.Entities.Treatment>()
                .Property(t => t.Price)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Domain.Entities.AppointmentItem>()
                .Property(ai => ai.PriceSnapshot)
                .HasPrecision(10, 2);

            modelBuilder.Entity<Domain.Entities.Appointment>()
                .Property(a => a.Status)
                .HasDefaultValue(AppointmentStatus.Pending);

            modelBuilder.Entity<Domain.Entities.AppointmentItem>()
                .Property(ai => ai.Status)
                .HasDefaultValue(ItemStatus.Scheduled);

            modelBuilder.Entity<Domain.Entities.BusinessHour>()
                .HasIndex(bh => new { bh.DayOfWeek, bh.StartTime });
        }
    }
}
