using CampusEvents.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace CampusEvents.Application
{
    public class EventCard
    {
        public string Title { get; set; }
        public string Location { get; set; }
        public DateTime StartsUtc { get; set; }
        public int SeatsLeft { get; set; }
    }

    public interface IEventReader
    {
        List<EventCard> Read(Expression<Func<Event, bool>> filter,
                             Expression<Func<Event, EventCard>> projection);
    }

    public sealed class EventCatalog
    {
        private readonly IEventReader reader;
        public EventCatalog(IEventReader reader) { this.reader = reader; }

        public List<EventCard> Upcoming(DateTime nowUtc, string title, EventCategory? category)
        {
            string term = (title ?? "").Trim();
            return reader.Read(e => !e.IsCancelled && e.StartsUtc > nowUtc
                && (term == "" || e.Title.Contains(term))
                && (category == null || e.Category == category),
                e => new EventCard
                {
                    Title = e.Title, Location = e.Location, StartsUtc = e.StartsUtc,
                    SeatsLeft = e.Capacity - e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed)
                });
        }
    }
}
