using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Models;

namespace SmartPlantApi.Data
{
    public class SmartPlantDbContext : DbContext
    {
        public SmartPlantDbContext(
            DbContextOptions<SmartPlantDbContext> options)
            : base(options)
        {
        }

        public DbSet<SensorReading> SensorReadings { get; set; }
        public DbSet<Plant> Plants { get; set; }
        public DbSet<PlantSettings> PlantSettings { get; set; }
        public DbSet<WateringEvent> WateringEvents { get; set; }
        public DbSet<WateringCommand> WateringCommands { get; set; }
        public DbSet<DeviceStatus> DeviceStatuses { get; set; }

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Sensor readings
            modelBuilder.Entity<SensorReading>()
                .Property(s => s.SensorType)
                .HasConversion<string>();

            modelBuilder.Entity<SensorReading>()
                .HasIndex(s => new
                {
                    s.SensorType,
                    s.RecordedAt
                });

            // Plants
            modelBuilder.Entity<Plant>()
                .Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(200);

            modelBuilder.Entity<Plant>()
                .Property(p => p.ExternalPlantId)
                .IsRequired()
                .HasMaxLength(100);

            modelBuilder.Entity<Plant>()
                .Property(p => p.WateringNeeds)
                .IsRequired();

            modelBuilder.Entity<Plant>()
                .Property(p => p.LightNeeds)
                .IsRequired();

            modelBuilder.Entity<Plant>()
                .HasIndex(p => p.IsActive)
                .IsUnique()
                .HasFilter("[IsActive] = 1");

            // Plant settings
            modelBuilder.Entity<PlantSettings>()
                .HasOne(s => s.Plant)
                .WithOne()
                .HasForeignKey<PlantSettings>(s => s.PlantId)
                .OnDelete(DeleteBehavior.NoAction);

            // Watering events
            modelBuilder.Entity<WateringEvent>()
                .HasOne(w => w.Plant)
                .WithMany()
                .HasForeignKey(w => w.PlantId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<WateringEvent>()
                .Property(w => w.WateringType)
                .HasConversion<string>();

            modelBuilder.Entity<WateringEvent>()
                .HasIndex(w => new
                {
                    w.PlantId,
                    w.WateredAt
                });

            // Watering commands
            modelBuilder.Entity<WateringCommand>()
                .HasOne(c => c.Plant)
                .WithMany()
                .HasForeignKey(c => c.PlantId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<WateringCommand>()
                .Property(c => c.Status)
                .HasConversion<string>();

            modelBuilder.Entity<WateringCommand>()
                .HasIndex(c => new
                {
                    c.Status,
                    c.RequestedAt
                });

            // Watering event and command relationship
            modelBuilder.Entity<WateringEvent>()
                .HasOne(w => w.Command)
                .WithOne()
                .HasForeignKey<WateringEvent>(w => w.CommandId)
                .OnDelete(DeleteBehavior.NoAction);

            // Device status
            modelBuilder.Entity<DeviceStatus>()
                .HasIndex(d => d.UpdatedAt);
        }
    }
}