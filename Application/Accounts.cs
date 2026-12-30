using System;
using System.Linq;
using System.Net.Mail;
using System.Collections.Generic;
using CampusEvents.Domain;

namespace CampusEvents.Application
{
    public sealed partial class Campus
    {
        private readonly IStore store;
        private readonly IPasswords passwords;
        private readonly Func<DateTime> clock;
        public Campus(IStore store, IPasswords passwords, Func<DateTime> clock)
        {
            this.store = store;
            this.passwords = passwords;
            this.clock = clock;
        }

        private static void Require(bool ok, string error)
        {
            if (!ok) throw new RuleException(error);
        }

        private static User Actor(IData db, string key, UserRole? role = null)
        {
            var user = string.IsNullOrEmpty(key) ? null :
                db.Users.SingleOrDefault(u => u.SessionKey == key && !u.Disabled);
            Require(user != null && (!role.HasValue || user.Role == role), "دسترسی مجاز نیست. حساب خود را بررسی کنید.");
            return user;
        }

        private static Person Profile(User user)
        {
            return new Person { Id = user.Id, Name = user.DisplayName, Email = user.Email,
                Role = user.Role, Disabled = user.Disabled };
        }

        public Person Current(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            return store.Read(db => {
                var u = db.Users.SingleOrDefault(x => x.SessionKey == key && !x.Disabled);
                return u == null ? null : Profile(u);
            });
        }

        private static string Normalize(string email)
        {
            email = (email ?? "").Trim().ToLowerInvariant();
            Require(email.Length > 0 && email.Length <= 254, "ایمیل معتبر وارد کنید.");
            try { Require(new MailAddress(email).Address == email, "ایمیل معتبر وارد کنید."); }
            catch (FormatException) { throw new RuleException("ایمیل معتبر وارد کنید."); }
            return email;
        }

        public string SignUp(string name, string email, string password)
        {
            name = (name ?? "").Trim();
            email = Normalize(email);
            Require(name.Length > 0 && name.Length <= 100, "نام را وارد کنید.");
            Require(!string.IsNullOrWhiteSpace(password) && password.Length >= 12 && password.Length <= 128,
                "رمز باید بین ۱۲ و ۱۲۸ کاراکتر باشد.");
            var hash = passwords.Hash(password);
            return store.Write(db => {
                Require(!db.Users.Any(x => x.Email == email), "این ایمیل قبلاً ثبت شده است.");
                var key = Guid.NewGuid().ToString("N");
                db.Add(new User { DisplayName = name, Email = email, PasswordHash = hash,
                    Role = UserRole.Student, SessionKey = key });
                return key;
            });
        }

        public string Login(string email, string password)
        {
            email = Normalize(email);
            const string error = "ایمیل یا رمز درست نیست یا دسترسی حساب محدود شده است.";
            Require(!string.IsNullOrEmpty(password) && password.Length <= 128, error);
            var account = store.Read(db => db.Users.SingleOrDefault(x => x.Email == email));
            if (account == null) { passwords.Hash(password); throw new RuleException(error); }
            Require(!account.Disabled && !(account.BlockedUntil > clock()), error);
            bool valid = passwords.Verify(password, account.PasswordHash);
            var key = store.Write(db => {
                var u = db.Users.Single(x => x.Id == account.Id);
                Require(!u.Disabled && !(u.BlockedUntil > clock()) && u.PasswordHash == account.PasswordHash, error);
                if (!valid)
                {
                    if (++u.Failures >= 5) { u.BlockedUntil = clock().AddMinutes(5); u.Failures = 0; }
                    return null;
                }
                u.Failures = 0;
                u.BlockedUntil = null;
                return u.SessionKey = Guid.NewGuid().ToString("N");
            });
            Require(key != null, error);
            return key;
        }

        public void Logout(string key)
        {
            store.Write(db => { Actor(db, key).SessionKey = null; return true; });
        }

        public List<Person> Users(string key)
        {
            return store.Read(db => {
                Actor(db, key, UserRole.Admin);
                var registered = new HashSet<int>(db.Registrations.Select(r => r.StudentId));
                return db.Users.OrderBy(u => u.Id).ToList().Select(u => {
                    var p = Profile(u);
                    p.CanToggle = u.Role != UserRole.Admin;
                    p.CanPromote = u.Role == UserRole.Student && !u.Disabled && !registered.Contains(u.Id);
                    return p;
                }).ToList();
            });
        }

        public void ManageUser(string key, int id, bool promote)
        {
            store.Write(db => {
                Actor(db, key, UserRole.Admin);
                var target = db.Users.SingleOrDefault(x => x.Id == id);
                Require(target != null && target.Role != UserRole.Admin, "این حساب قابل تغییر نیست.");
                if (promote)
                {
                    Require(!target.Disabled && target.Role == UserRole.Student &&
                        !db.Registrations.Any(r => r.StudentId == id),
                        "برای حفظ سابقه دانشجو از حساب بدون ثبت‌نام استفاده کنید.");
                    target.Role = UserRole.Organizer;
                }
                else target.Disabled = !target.Disabled;
                target.SessionKey = null;
                return true;
            });
        }
    }
}
