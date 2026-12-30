using CampusEvents.Application;
using CampusEvents.Domain;
using CampusEvents.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CampusEvents.Tests
{
    internal sealed class AccountTests : IAccounts
    {
        private readonly List<User> users = new List<User>();
        public User FindByEmail(string email) => users.SingleOrDefault(u => u.Email == email);
        public User FindById(int id) => users.SingleOrDefault(u => u.Id == id);
        public bool TryInsert(User user)
        {
            if (FindByEmail(user.Email) != null) return false;
            user.Id = users.Count + 1;
            users.Add(user);
            return true;
        }

        public static void Run(Action<bool, string> check)
        {
            var service = new Accounts(new AccountTests(), new Passwords());
            const string email = "test@example.test";
            const string password = "Local-Test-12345";
            check(service.Register("Student", "invalid", password) == null, "invalid email");
            check(service.Register("Student", email, "short") == null, "short password");
            var user = service.Register("Student", " Test@Example.test ", password);
            check(user != null && user.Role == UserRole.Student, "student by default");
            check(user.Email == email && user.PasswordHash != password, "normalized email and hashed password");
            check(service.Register("Another", email, password) == null, "duplicate address");
            check(service.Login(email, password) == user, "valid login");
            check(service.Login(email, password + "!") == null, "incorrect password");
            check(service.Current(null) == null && service.Current("admin") == null, "anonymous identity");
            check(service.Current(user.Id.ToString()) == user, "account lookup");
        }
    }
}
