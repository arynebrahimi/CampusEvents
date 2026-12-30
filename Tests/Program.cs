using CampusEvents.Application;
using CampusEvents.Domain;
using CampusEvents.Infrastructure;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CampusEvents.Tests
{
    internal static class Program
    {
        private static int count;
        private static void Check(bool success, string label)
        {
            if (!success) throw new Exception("FAIL " + label);
            Console.WriteLine("PASS " + label);
            count++;
        }

        private static void Deny(Action op, string label)
        {
            try { op(); }
            catch (RuleException) { Check(true, label); return; }
            throw new Exception("Not rejected: " + label);
        }

        private static void Main(string[] args)
        {
            var passwords = new Passwords();
            var hash = passwords.Hash("actual password");
            Check(passwords.Verify("actual password",hash) && !passwords.Verify("other",hash), "PBKDF2");
            Exercise(new Memory());
            if (args.Contains("--sql"))
            {
                string cs = @"Data Source=(localdb)\MSSQLLocalDB;Integrated Security=True;Initial Catalog=CampusTest_" +
                    Guid.NewGuid().ToString("N");
                try { Exercise(new SqlStore(cs)); }
                finally { using (var db = new CampusDb(cs)) db.Database.Delete(); }
            }
            Console.WriteLine("Passed: " + count);
        }

        private static void Exercise(IStore store)
        {
            var now = new DateTime(2030, 1, 1, 8, 0, 0, DateTimeKind.Utc);
            var app = new Campus(store, new FastPasswords(), () => now);
            store.Write(db => {
                foreach (var k in new[] { "owner", "other", "admin" })
                    db.Add(new User { DisplayName = k, Email = k + "@test.local", SessionKey = k,
                        PasswordHash = "unused", Role = k == "admin" ? UserRole.Admin : UserRole.Organizer });
                return true;
            });
            const string pwd = "example-test-123";
            Deny(() => app.SignUp("X", "invalid", pwd), "invalid email");
            Deny(() => app.SignUp("X", "x@example.test", "abc"), "short password");
            var a = app.SignUp("A", " A@example.test ", pwd);
            Check(app.Current(a).Role == UserRole.Student, "student by default");
            Deny(() => app.SignUp("A", "a@example.test", pwd), "duplicate email");
            app.Logout(a);
            Check(app.Current(a) == null, "logout revokes key");
            Deny(() => app.Login("a@example.test", "bad"), "wrong password");
            a = app.Login("A@example.test", pwd);
            Check(app.Current(a).Name == "A", "login");
            var b = app.SignUp("B", "b@example.test", pwd);
            var c = app.SignUp("C", "c@example.test", pwd);
            var d = app.SignUp("D", "d@example.test", pwd);
            var idD = app.Current(d).Id;
            Deny(() => app.Users(a), "student cannot manage users");
            Deny(() => app.Users("owner"), "organizer cannot manage users");
            Deny(() => app.ManageUser(a,idD,true), "no self escalation");
            app.ManageUser("admin",idD,false);
            Check(app.Current(d) == null, "disable revokes sessions");
            Deny(() => app.Login("d@example.test",pwd), "disabled user");
            app.ManageUser("admin",idD,false);
            app.ManageUser("admin",idD,true);
            Check(app.Current(app.Login("d@example.test",pwd)).Role == UserRole.Organizer, "promotion");
            var input = new EventInput { Title = "C# intro", Location = "Hall", Description = "Workshop",
                Start = now.AddDays(1), End = now.AddDays(2), Capacity = 1 };
            Deny(() => app.Save(a,0,input), "student cannot create");
            Deny(() => app.Save("admin",0,input), "admin cannot create");
            app.Save("owner",0,input);
            int id = app.List(null,false,"intro",EventCategory.Workshop).Single().Item.Id;
            Check(app.List(null,false,"intro",EventCategory.Trip).Count == 0, "filter");
            Check(app.List(null,false,"absent",null).Count == 0, "search");
            Deny(() => app.Save("other",id,input), "edit ownership");
            Deny(() => app.CancelEvent("other",id), "cancel ownership");
            Deny(() => app.Details("other",id,true), "participant ownership");
            Deny(() => app.Register("owner",id), "role check");
            Deny(() => app.Register(null,id), "anonymous rejected");
            app.Register(a,id);
            app.Register(b,id);
            app.Register(c,id);
            var card = app.Details("owner",id);
            Check(card.Confirmed == 1 && card.Free == 0, "R1 capacity");
            Check(card.Queue.Select(x=>x.Name).SequenceEqual(new[]{"B","C"}), "R2 FIFO");
            Check(app.List(c,true,"",null).Single().Status.EndsWith("2"), "position");
            Check(app.Details(a,id).Participants == null, "student privacy");
            Deny(() => app.Register(a,id), "R4 confirmed");
            Deny(() => app.Register(b,id), "R4 waitlist");
            app.Withdraw(a,id);
            Check(app.Details("owner",id).Participants.Single().Name == "B", "R3 promote first");
            app.Withdraw(c,id);
            Check(app.Details("owner",id).Waiting == 0, "withdraw from queue");
            app.Register(c,id);
            input.Capacity = 2;
            app.Save("owner",id,input);
            Check(app.Details("owner",id).Confirmed == 2, "capacity increase");
            input.Capacity = 1;
            Deny(() => app.Save("owner",id,input), "R6 reducing capacity");
            now = input.Start;
            Deny(() => app.Register(a,id), "R5 join at start");
            Deny(() => app.Withdraw(b,id), "R5 withdraw at start");
            Check(!app.List(null,false,"",null).Any(), "past hidden");
            now = now.AddHours(-1);
            app.CancelEvent("owner",id);
            Check(!app.List(null,false,"",null).Any() &&
                app.List(c,true,"",null).Single().Status == "لغوشده", "R7 retained cancellation");
            Deny(() => app.Register(a,id), "cancelled event closed");
            app.Save("owner",0,input);
            var raceId = app.List(null,false,"",null).Single().Item.Id;
            var keys = new[] { a,b,c };
            using (var barrier = new Barrier(keys.Length))
            {
                Task.WaitAll(keys.Select(k => Task.Factory.StartNew(() => {
                    barrier.SignalAndWait();
                    app.Register(k,raceId);
                },TaskCreationOptions.LongRunning)).ToArray());
            }
            card = app.Details("owner",raceId);
            Check(card.Confirmed == 1 && card.Waiting == 2, "R1 concurrent last seat");
            var winner = keys.Single(k => app.Current(k).Name == card.Participants[0].Name);
            app.Withdraw(winner,raceId);
            Check(app.Details("owner",raceId).Participants.Single().Id == card.Queue[0].Id, "R3 after race");
        }
    }
}
