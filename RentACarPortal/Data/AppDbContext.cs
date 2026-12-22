using Microsoft.EntityFrameworkCore;
using RentACarPortal.Models;

namespace RentACarPortal.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Client> Clients { get; set; }
        public DbSet<Company> Companies { get; set; }
        public DbSet<Vehicle> Vehicles { get; set; }
        public DbSet<Contract> Contracts { get; set; }
        public DbSet<VehicleMake> VehicleMake { get; set; }
        public DbSet<VehicleModel> VehicleModel { get; set; }
        public DbSet<VehicleType> VehicleType { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Contract>()
                .HasOne(c => c.Client)
                .WithMany(u => u.Contracts)
                .HasForeignKey(c => c.ClientId);

            //last line of defence: if a duplicate gets past the checks, the database says no
            modelBuilder.Entity<Company>().HasIndex(c => c.Username).IsUnique();
            modelBuilder.Entity<Client>().HasIndex(c => c.Username).IsUnique();
            modelBuilder.Entity<Company>().HasIndex(c => c.Email).IsUnique();
            modelBuilder.Entity<Client>().HasIndex(c => c.Email).IsUnique();
            modelBuilder.Entity<Vehicle>().HasIndex(v => v.RegisterNumberOfVehicle).IsUnique();

            //saved as text, so the database shows Diesel and not 2
            modelBuilder.Entity<Vehicle>(vehicle =>
            {
                vehicle.Property(v => v.FuelType).HasConversion<string>();
                vehicle.Property(v => v.Transmission).HasConversion<string>();
                vehicle.Property(v => v.DriveTerrain).HasConversion<string>();
                vehicle.Property(v => v.BootSpace).HasConversion<string>();
                vehicle.Property(v => v.ACtype).HasConversion<string>();
            });

            VehicleMakeSeed.SeedMakes(modelBuilder);
            VehicleModelSeed.SeedModels(modelBuilder);
            VehicleTypeSeed.SeedVehicleTypes(modelBuilder);
        }
    }
}
