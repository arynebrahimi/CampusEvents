using CampusEvents.Domain;
using CampusEvents.Application;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.SqlServer;
using System.Linq;
using System.Linq.Expressions;

namespace CampusEvents.Infrastructure
{
    public class SqlConfiguration : DbConfiguration
    {
        public SqlConfiguration() { SetProviderServices("System.Data.SqlClient", SqlProviderServices.Instance); }
    }

    [DbConfigurationType(typeof(SqlConfiguration))]
    public class CampusDb : DbContext, IEventReader, IAccounts
    {
        static CampusDb() { System.Data.Entity.Database.SetInitializer(new DemoInitializer()); }
        public CampusDb() : base("name=CampusDb") { }
        public DbSet<User> Users { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<Registration> Registrations { get; set; }

        protected override void OnModelCreating(DbModelBuilder model)
        {
            model.Entity<User>().Property(u => u.DisplayName).IsRequired().HasMaxLength(100);
            model.Entity<User>().Property(u => u.Email).IsRequired().HasMaxLength(254);
            model.Entity<User>().HasIndex(u => u.Email).IsUnique();
            model.Entity<User>().Property(u => u.PasswordHash).IsRequired().HasMaxLength(256);
            var events = model.Entity<Event>();
            events.Property(e => e.Title).IsRequired().HasMaxLength(180);
            events.Property(e => e.Location).IsRequired().HasMaxLength(200);
            events.HasRequired<User>(e => e.Organizer).WithMany().HasForeignKey(e => e.OrganizerId).WillCascadeOnDelete(false);
            events.HasMany(e => e.Registrations).WithRequired().HasForeignKey(r => r.EventId);
            var registrations = model.Entity<Registration>();
            registrations.HasRequired<User>(r => r.Student).WithMany().HasForeignKey(r => r.StudentId).WillCascadeOnDelete(false);
            registrations.HasIndex(r => new { r.EventId, r.StudentId }).IsUnique();
        }

        public User FindByEmail(string email) => Users.AsNoTracking().SingleOrDefault(u => u.Email == email);
        public User FindById(int id) => Users.AsNoTracking().SingleOrDefault(u => u.Id == id);

        public bool TryInsert(User user)
        {
            Users.Add(user);
            try { SaveChanges(); return true; }
            catch (System.Data.Entity.Infrastructure.DbUpdateException ex)
            {
                var sql = ex.GetBaseException() as System.Data.SqlClient.SqlException;
                if (sql == null || (sql.Number != 2601 && sql.Number != 2627)) throw;
                Entry(user).State = EntityState.Detached;
                return false;
            }
        }

        public List<EventCard> Read(Expression<Func<Event, bool>> filter,
                                    Expression<Func<Event, EventCard>> projection)
        {
            return Events.AsNoTracking().Where(filter).OrderBy(e => e.StartsUtc)
                .ThenBy(e => e.Id).Select(projection).ToList();
        }
    }

    public class DemoInitializer : CreateDatabaseIfNotExists<CampusDb>
    {
        protected override void Seed(CampusDb db)
        {
            var passwords = new Passwords();
            var owner = db.Users.Add(new User { DisplayName = "انجمن علمی", Role = UserRole.Organizer,
                Email = "organizer@example.test", PasswordHash = passwords.Hash("Demo-Organizer-02!") });
            db.Users.Add(new User { DisplayName = "دانشجوی نمونه", Role = UserRole.Student,
                Email = "student@example.test", PasswordHash = passwords.Hash("Demo-Student-02!") });
            db.Users.Add(new User { DisplayName = "مدیر نمونه", Role = UserRole.Admin,
                Email = "admin@example.test", PasswordHash = passwords.Hash("Demo-Admin-02!") });
            db.SaveChanges();
            var start = DateTime.UtcNow.Date.AddDays(7).AddHours(10);
            var titles = new[] { "کارگاه مقدماتی سی‌شارپ", "سمینار معماری نرم‌افزار", "مسابقه برنامه‌نویسی" };
            for (int i = 0; i < titles.Length; i++)
            {
                db.Events.Add(new Event {
                    OrganizerId = owner.Id, Title = titles[i], Category = (EventCategory)i,
                    Location = "دانشکده مهندسی، سالن " + (i + 1), Capacity = 20 + i * 5,
                    StartsUtc = start.AddDays(i), EndsUtc = start.AddDays(i).AddHours(2),
                    Description = "برنامه انجمن علمی دانشکده مهندسی"
                });
            }
            db.SaveChanges();
        }
    }
}
