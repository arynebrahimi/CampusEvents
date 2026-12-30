using CampusEvents.Application;
using CampusEvents.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace CampusEvents.Tests
{
    internal class CatalogTests : IEventReader
    {
        private readonly List<Event> rows = new List<Event>();
        public List<EventCard> Read(Expression<Func<Event, bool>> filter,
                                    Expression<Func<Event, EventCard>> projection)
        {
            return rows.Where(filter.Compile()).OrderBy(e => e.StartsUtc).Select(projection.Compile()).ToList();
        }

        private static void Check(bool condition, string name)
        {
            if (!condition) throw new Exception(name);
            Console.WriteLine("PASS " + name);
        }

        public static void Main()
        {
            AccountTests.Run(Check);
            var data = new CatalogTests();
            var catalog = new EventCatalog(data);
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var e = new Event { Title = "C# basics", StartsUtc = now.AddDays(1), Capacity = 2 };
            data.rows.Add(e);
            e.IsCancelled = true;
            Check(!catalog.Upcoming(now, null, null).Any(), "R7 public cancellation");
            e.IsCancelled = false;
            Check(!catalog.Upcoming(e.StartsUtc, "", null).Any(), "start boundary");
            e.Registrations.Add(new Registration { Status = RegistrationStatus.Confirmed });
            e.Registrations.Add(new Registration { Status = RegistrationStatus.Waitlisted });
            Check(catalog.Upcoming(now, "", null).Single().SeatsLeft == 1, "confirmed count");
            data.rows.Add(new Event { Title = "C# advanced", StartsUtc = now.AddDays(2), Category = EventCategory.Seminar });
            Check(catalog.Upcoming(now, " C# ", EventCategory.Seminar).Single().Title == "C# advanced", "category");
            Check(catalog.Upcoming(now, "basic", null).Single().Title == e.Title, "partial title");
        }
    }
}
