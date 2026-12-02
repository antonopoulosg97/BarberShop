using BarberShop.Models;
using Microsoft.EntityFrameworkCore;

namespace BarberShop.Data
{
    public class BarberContext : DbContext
    {
        public BarberContext(DbContextOptions<BarberContext> options) : base(options)
        { }


        public DbSet<Appointment> Appointments { get; set; }
        public DbSet<Barber> Barbers { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<Holiday> Holidays { get; set; }
        public DbSet<ShopHours> ShopHours { get; set; }
        public DbSet<Slot> Slots { get; set; }
        public DbSet<TimeOff> TimeOffs { get; set; }
        public DbSet<Treatment> Treatments { get; set; }
        public DbSet<WorkingHours> WorkingHours { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Appointment>(entity =>
            {
                entity.Property(a => a.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

                entity.HasOne(a => a.Treatment)
                .WithMany(a => a.Appointments)
                .HasForeignKey(a => a.TreatmentId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Appointments_Treatments_TreatmentId");

                entity.HasOne(a => a.Customer)
                .WithMany(a => a.Appointments)
                .HasForeignKey(a => a.CustomerId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Appointments_Customers_CustomerId");

                entity.HasOne(a => a.Barber)
               .WithMany(a => a.Appointments)
               .HasForeignKey(a => a.BarberId)
               .OnDelete(DeleteBehavior.NoAction)
               .HasConstraintName("FK_Appointments_Barbers_BarberId");

                entity.ToTable(t => t.HasCheckConstraint("CK_Appointments_End_Start", "[End] > [Start]"));
            });


            modelBuilder.Entity<Barber>(entity =>
            {
                entity.Property(b => b.Firstname).HasMaxLength(30);
                entity.Property(b => b.Lastname).HasMaxLength(30);

                entity.HasMany(b => b.Treatments)
                   .WithMany(b => b.Barbers)
                   .UsingEntity("BarbersTreatments", j =>
                   {
                       j.Property("BarbersId").HasColumnName("BarberId");
                       j.Property("TreatmentsId").HasColumnName("TreatmentId");

                       j.HasIndex("TreatmentsId").HasDatabaseName("IX_BarbersTreatments_TreatmentId");
                   });
            });


            modelBuilder.Entity<Customer>(entity =>
            {
                entity.Property(c => c.Firstname).HasMaxLength(30);
                entity.Property(c => c.Lastname).HasMaxLength(30);
                entity.Property(c => c.Email).HasMaxLength(254);
                entity.Property(c => c.PhoneNumber).HasMaxLength(10);

                entity.HasIndex(c => c.Email, "UQ_Customers_Email")
                .IsUnique()
                .HasFilter("[IsDeleted] = 0");

            });

            modelBuilder.Entity<Holiday>(entity =>
            {
                entity.Property(h => h.Name).HasMaxLength(50);

                entity.HasIndex(h => new { h.Month, h.Day }, "UQ_Holidays_Month_Day")
                .IsUnique();

                entity.HasData(
                    new Holiday { Id = 1, Name = "Πρωτοχρονιά", Month = 1, Day = 1 },
                    new Holiday { Id = 2, Name = "Θεοφάνεια", Month = 1, Day = 6 },
                    new Holiday { Id = 3, Name = "Ευαγγελισμός της Θεοτόκου", Month = 3, Day = 25 },
                    new Holiday { Id = 4, Name = "Πρωτομαγιά", Month = 5, Day = 1 },
                    new Holiday { Id = 5, Name = "Κοίμηση της Θεοτόκου", Month = 8, Day = 15 },
                    new Holiday { Id = 6, Name = "Επέτειος του Όχι", Month = 10, Day = 28 },
                    new Holiday { Id = 7, Name = "Χριστούγεννα", Month = 12, Day = 25 },
                    new Holiday { Id = 8, Name = "Σύναξη της Θεοτόκου", Month = 12, Day = 26 }
                    );

            });

            modelBuilder.Entity<ShopHours>(entity =>
            {
                

                entity.HasIndex(s => s.DayOfWeek, "UQ_ShopHours_DayOfWeek")
                .IsUnique();

                entity.HasData(
                    new ShopHours { Id = 1, DayOfWeek = DayOfWeek.Tuesday, OpenTime = new TimeOnly(8,0), CloseTime = new TimeOnly(18,0) },
                    new ShopHours { Id = 2, DayOfWeek = DayOfWeek.Wednesday, OpenTime = new TimeOnly(10, 0), CloseTime = new TimeOnly(20, 0) },
                    new ShopHours { Id = 3, DayOfWeek = DayOfWeek.Thursday, OpenTime = new TimeOnly(8, 0), CloseTime = new TimeOnly(18, 0) },
                    new ShopHours { Id = 4, DayOfWeek = DayOfWeek.Friday, OpenTime = new TimeOnly(10, 0), CloseTime = new TimeOnly(20, 0) },
                    new ShopHours { Id = 5, DayOfWeek = DayOfWeek.Saturday, OpenTime = new TimeOnly(8, 0), CloseTime = new TimeOnly(16, 0) },
                    new ShopHours { Id = 6, DayOfWeek = DayOfWeek.Sunday, OpenTime = new TimeOnly(8, 0), CloseTime = new TimeOnly(14, 0) }
                    );

            });

            modelBuilder.Entity<Slot>(entity =>
            {
                entity.HasOne(s => s.Barber)
                .WithMany(s => s.Slots)
                .HasForeignKey(s => s.BarberId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_Slots_Barbers_BarberId");

                entity.HasOne(s => s.Appointment)
                .WithMany(s => s.Slots)
                .HasForeignKey(s => s.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_Slots_Appointments_AppointmentId");

                entity.HasIndex(s => new { s.BarberId, s.Start }, "UQ_Slots_BarberId_Start")
                .IsUnique();
            });


            modelBuilder.Entity<TimeOff>(entity =>
            {
                entity.Property(t => t.Reason).HasMaxLength(200);

                entity.HasOne(t => t.Barber)
                .WithMany(t => t.TimeOffs)
                .HasForeignKey(t => t.BarberId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_TimeOffs_Barbers_BarberId");

                entity.ToTable(t => t.HasCheckConstraint("CK_TimeOffs_EndDate_StartDate", "[EndDate] >= [StartDate]"));

            });

            modelBuilder.Entity<Treatment>(entity =>
            {
                entity.Property(t => t.Name).HasMaxLength(50);
                entity.Property(t => t.Description).HasMaxLength(200);
                entity.Property(t => t.Price).HasPrecision(6, 2);


                entity.ToTable(t =>
                {
                    t.HasCheckConstraint("CK_Treatments_Price", "[Price] > 0");
                    t.HasCheckConstraint("CK_Treatments_DurationMin", "[DurationMin] > 0");
                });
            });


            modelBuilder.Entity<WorkingHours>(entity =>
            {
                entity.HasOne(w => w.Barber)
                .WithMany(w => w.WorkingHours)
                .HasForeignKey(w => w.BarberId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_WorkingHours_Barbers_BarberId");

                entity.HasIndex(w => new { w.BarberId, w.DayOfWeek }, "UQ_WorkingHours_BarberId_DayOfWeek")
                .IsUnique();

                entity.ToTable(t => t.HasCheckConstraint("CK_WorkingHours_EndTime_StartTime", "[EndTime] > [StartTime]"));
            });


        }
        public override int SaveChanges()
        {
            ApplyAuditInfo();
            return base.SaveChanges();
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            ApplyAuditInfo();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            ApplyAuditInfo();
            return base.SaveChangesAsync(ct);
        }

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
        {
            ApplyAuditInfo();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
        }

        private void ApplyAuditInfo()
        {
            var now = DateTime.UtcNow;

            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = now;                    
                        break;

                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = now;
                        break;

                    case EntityState.Deleted:
                        if (entry.Metadata.FindProperty(nameof(Barber.IsDeleted)) is not null)
                        {
                            entry.State = EntityState.Modified;
                            entry.Property(nameof(Barber.IsDeleted)).CurrentValue = true;
                            entry.Entity.UpdatedAt = now;
                        }
                        break;
                }
            }
        }
    }
}
