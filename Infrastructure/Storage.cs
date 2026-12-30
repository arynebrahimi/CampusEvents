using CampusEvents.Application;
using CampusEvents.Domain;
using System;
using System.Data.Entity;
using System.Data.Entity.SqlServer;
using System.Linq;
using System.Security.Cryptography;

namespace CampusEvents.Infrastructure
{
    public sealed class Passwords : IPasswords
    {
        private static byte[] Derive(string password, byte[] salt)
        {
            using (var kdf = new Rfc2898DeriveBytes(password, salt, 600000, HashAlgorithmName.SHA256))
                return kdf.GetBytes(32);
        }

        public string Hash(string password)
        {
            var salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            return Convert.ToBase64String(salt.Concat(Derive(password, salt)).ToArray());
        }

        public bool Verify(string password, string encoded)
        {
            var data = Convert.FromBase64String(encoded);
            if (data.Length != 48) return false;
            var actual = Derive(password, data.Take(16).ToArray());
            int diff = 0;
            for (int i = 0; i < actual.Length; i++) diff |= data[i+16] ^ actual[i];
            return diff == 0;
        }
    }

    public sealed class SqlConfiguration : DbConfiguration
    {
        public SqlConfiguration() { SetProviderServices("System.Data.SqlClient", SqlProviderServices.Instance); }
    }

    [DbConfigurationType(typeof(SqlConfiguration))]
    public class CampusDb : DbContext, IData
    {
        static CampusDb() { System.Data.Entity.Database.SetInitializer(new CreateDatabaseIfNotExists<CampusDb>()); }
        public CampusDb(string connection) : base(connection)
        {
            Configuration.LazyLoadingEnabled = false;
            Configuration.ProxyCreationEnabled = false;
        }
        public DbSet<User> Users { get; set; }
        public DbSet<Event> Events { get; set; }
        public DbSet<Registration> Registrations { get; set; }
        IQueryable<User> IData.Users => Users;
        IQueryable<Event> IData.Events => Events;
        IQueryable<Registration> IData.Registrations => Registrations;
        public void Add(User u) => Users.Add(u);
        public void Add(Event e) => Events.Add(e);
        public void Add(Registration r) => Registrations.Add(r);
        public void Delete(Registration r) => Registrations.Remove(r);

        protected override void OnModelCreating(DbModelBuilder model)
        {
            var u = model.Entity<User>();
            u.Property(x => x.DisplayName).IsRequired().HasMaxLength(100);
            u.Property(x => x.Email).IsRequired().HasMaxLength(254);
            u.HasIndex(x => x.Email).IsUnique();
            u.Property(x => x.PasswordHash).IsRequired().HasMaxLength(256);
            u.Property(x => x.SessionKey).HasMaxLength(32);
            var e = model.Entity<Event>();
            e.Property(x => x.Title).IsRequired().HasMaxLength(180);
            e.Property(x => x.Description).IsRequired().HasMaxLength(4000);
            e.Property(x => x.Location).IsRequired().HasMaxLength(200);
            e.Property(x => x.StartsUtc).HasColumnType("datetime2");
            e.Property(x => x.EndsUtc).HasColumnType("datetime2");
            e.HasRequired(x => x.Organizer).WithMany().HasForeignKey(x => x.OrganizerId).WillCascadeOnDelete(false);
            var r = model.Entity<Registration>();
            r.HasRequired(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).WillCascadeOnDelete(false);
            r.HasRequired(x => x.Event).WithMany().HasForeignKey(x => x.EventId).WillCascadeOnDelete(false);
            r.HasIndex(x => new { x.EventId, x.StudentId }).IsUnique();
        }
    }

    public sealed class SqlStore : IStore
    {
        private readonly string connection;
        public SqlStore(string connection) { this.connection = connection; }
        public T Read<T>(Func<IData,T> query) => Run(query, false);
        public T Write<T>(Func<IData,T> change) => Run(change, true);

        private T Run<T>(Func<IData,T> operation, bool write)
        {
            using (var db = new CampusDb(connection))
            {
                db.Database.Initialize(false);
                using (var tx = db.Database.BeginTransaction())
                {
                    // One database-scoped lock protects reads spanning several queries too.
                    db.Database.ExecuteSqlCommand(@"DECLARE @rc int;
                        EXEC @rc = sys.sp_getapplock @Resource=N'CampusEvents', @LockMode=@p0,
                            @LockOwner='Transaction', @LockTimeout=15000;
                        IF @rc < 0 THROW 51000, 'Campus lock timeout', 1;",
                        write ? "Exclusive" : "Shared");
                    var result = operation(db);
                    if (write) db.SaveChanges();
                    tx.Commit();
                    return result;
                }
            }
        }

        public void SeedDemo()
        {
            if (Read(db => db.Users.Any())) return;
            var passwords = new Passwords();
            var student = passwords.Hash("Demo-Student-02!");
            var owner = passwords.Hash("Demo-Organizer-02!");
            var admin = passwords.Hash("Demo-Admin-02!");
            Write(db => {
                if (db.Users.Any()) return false;
                var host = new User { DisplayName = "انجمن علمی", Email = "organizer@example.test",
                    Role = UserRole.Organizer, PasswordHash = owner };
                db.Add(host);
                db.Add(new User { DisplayName = "مدیر نمونه", Email = "admin@example.test",
                    Role = UserRole.Admin, PasswordHash = admin });
                for (int i = 1; i <= 3; i++)
                    db.Add(new User { DisplayName = "دانشجوی " + i, PasswordHash = student,
                        Email = "student" + (i == 1 ? "" : i.ToString()) + "@example.test" });
                string[] titles = { "کارگاه مقدماتی سی‌شارپ", "معماری نرم‌افزار", "مسابقه برنامه‌نویسی", "بازدید از پارک علم و فناوری" };
                string[] notes = { "با تمرین ساخت یک برنامه کوچک، با کلاس‌ها و اشیای سی‌شارپ آشنا می‌شویم. لپ‌تاپ همراه داشته باشید.",
                    "بررسی مرز لایه‌ها و تست‌پذیری با یک نمونه واقعی از سامانه دانشگاه.",
                    "رقابت تیمی حل مسئله در سه دور. هر تیم یک رایانه در اختیار دارد.",
                    "آشنایی با تیم‌های فناوری دانشگاه. حرکت اتوبوس دقیقاً در ساعت اعلام‌شده است." };
                for (int i = 0; i < titles.Length; i++)
                {
                    var date = DateTime.UtcNow.Date.AddDays(7 + i * 2).AddHours(7.5);
                    db.Add(new Event { Organizer = host, Title = titles[i], Category = (EventCategory)i,
                        StartsUtc = date, EndsUtc = date.AddHours(2), Location = i == 3 ? "در ورودی دانشگاه" : "دانشکده مهندسی، سالن " + (i+1),
                        Capacity = i == 0 ? 1 : 15 + i * 5, Description = notes[i] });
                }
                return true;
            });
        }
    }
}
