using CampusEvents.Domain;
using System;
using System.Linq;
using System.Collections.Generic;

namespace CampusEvents.Application
{
    public sealed partial class Campus
    {
        private static Event Find(IData db, int id)
        {
            var item = db.Events.SingleOrDefault(x => x.Id == id);
            Require(item != null, "رویداد پیدا نشد.");
            return item;
        }

        private static void Own(Event item, User user)
        {
            Require(user.Role == UserRole.Organizer && item.OrganizerId == user.Id,
                "فقط برگزارکننده همین رویداد دسترسی دارد.");
        }

        private static void Open(Event item, DateTime now)
        {
            Require(!item.IsCancelled, "رویداد لغو شده است.");
            Require(item.StartsUtc > now, "زمان شروع رویداد فرا رسیده است."); // R5
        }

        // IDs are allocated by SQL only after the writer lock is acquired.
        private static List<Registration> Entries(IData db, int id)
        {
            return db.Registrations.Where(x => x.EventId == id).OrderBy(x => x.Id).ToList();
        }

        private static int Count(IEnumerable<Registration> entries)
        {
            return entries.Count(r => r.Status == RegistrationStatus.Confirmed);
        }

        private static void Fill(List<Registration> entries, int capacity)
        {
            foreach (var r in entries.Where(x => x.Status == RegistrationStatus.Waitlisted)
                .Take(capacity - Count(entries)).ToList())
                r.Status = RegistrationStatus.Confirmed;
        }

        public void Save(string key, int id, EventInput input)
        {
            store.Write(db => {
                var user = Actor(db, key, UserRole.Organizer);
                var item = id == 0 ? new Event { OrganizerId = user.Id } : Find(db, id);
                Own(item, user);
                var now = clock();
                if (id != 0) Open(item, now);
                Require(!string.IsNullOrWhiteSpace(input.Title) && input.Title.Length <= 180 &&
                    !string.IsNullOrWhiteSpace(input.Location) && input.Location.Length <= 200 &&
                    !string.IsNullOrWhiteSpace(input.Description) && input.Description.Length <= 4000,
                    "عنوان، مکان و توضیحات را کامل کنید.");
                Require(Enum.IsDefined(typeof(EventCategory), input.Category), "دسته‌بندی معتبر نیست.");
                Require(input.Start > now && input.End > input.Start, "شروع باید در آینده و پایان بعد از شروع باشد.");
                var entries = id == 0 ? new List<Registration>() : Entries(db, id);
                Require(input.Capacity > 0 && input.Capacity >= Count(entries),
                    "ظرفیت باید مثبت و حداقل برابر تعداد ثبت‌نام‌های قطعی باشد."); // R6
                item.Title = input.Title.Trim();
                item.Description = input.Description.Trim();
                item.Location = input.Location.Trim();
                item.Category = input.Category;
                item.StartsUtc = input.Start;
                item.EndsUtc = input.End;
                item.Capacity = input.Capacity;
                if (id == 0) db.Add(item);
                else Fill(entries, item.Capacity);
                return true;
            });
        }

        public void CancelEvent(string key, int id)
        {
            store.Write(db => {
                var user = Actor(db, key, UserRole.Organizer);
                var item = Find(db, id);
                Own(item, user);
                Require(!item.IsCancelled, "رویداد قبلاً لغو شده است.");
                item.IsCancelled = true; // R7: preserve history
                return true;
            });
        }

        public void Register(string key, int id)
        {
            store.Write(db => {
                var user = Actor(db, key, UserRole.Student);
                var item = Find(db, id);
                var entries = Entries(db, id);
                var now = clock();
                Open(item, now);
                Require(!entries.Any(x => x.StudentId == user.Id), "قبلاً ثبت‌نام کرده‌اید."); // R4
                db.Add(new Registration {
                    StudentId = user.Id, EventId = id, JoinedUtc = now,
                    Status = Count(entries) < item.Capacity ? RegistrationStatus.Confirmed
                        : RegistrationStatus.Waitlisted // R1, R2
                });
                return true;
            });
        }

        public void Withdraw(string key, int id)
        {
            store.Write(db => {
                var user = Actor(db, key, UserRole.Student);
                var item = Find(db, id);
                var entries = Entries(db, id);
                Open(item, clock());
                var entry = entries.SingleOrDefault(x => x.StudentId == user.Id);
                Require(entry != null, "ثبت‌نامی برای لغو وجود ندارد.");
                entries.Remove(entry);
                db.Delete(entry);
                if (entry.Status == RegistrationStatus.Confirmed) Fill(entries, item.Capacity); // R3
                return true;
            });
        }

        public List<Card> List(string key, bool mine, string title, EventCategory? category)
        {
            return store.Read(db => {
                var now = clock();
                var user = mine || !string.IsNullOrEmpty(key) ? Actor(db, key) : null;
                var query = db.Events;
                if (!mine) query = query.Where(e => !e.IsCancelled && e.StartsUtc > now);
                else if (user.Role == UserRole.Organizer) query = query.Where(e => e.OrganizerId == user.Id);
                else
                {
                    Require(user.Role == UserRole.Student, "این صفحه برای دانشجو و برگزارکننده است.");
                    var ids = db.Registrations.Where(x => x.StudentId == user.Id).Select(x => x.EventId);
                    query = query.Where(e => ids.Contains(e.Id));
                }
                if (!string.IsNullOrWhiteSpace(title))
                {
                    var term = title.Trim();
                    query = query.Where(e => e.Title.Contains(term));
                }
                if (category.HasValue)
                {
                    var value = category.Value;
                    query = query.Where(e => e.Category == value);
                }
                var items = query.OrderBy(e => e.StartsUtc).ThenBy(e => e.Id).ToList();
                var eventIds = items.Select(e => e.Id).ToList();
                if (eventIds.Count == 0) return new List<Card>();
                var rows = db.Registrations.Where(r => eventIds.Contains(r.EventId))
                    .OrderBy(r => r.Id).ToList().ToLookup(r => r.EventId);
                return items.Select(e => Describe(e, user, rows[e.Id].ToList(), now)).ToList();
            });
        }

        private static Card Describe(Event item, User user, List<Registration> entries, DateTime now)
        {
            var c = new Card { Item = item, Confirmed = Count(entries) };
            c.Free = item.Capacity - c.Confirmed;
            c.Waiting = entries.Count - c.Confirmed;
            var own = user == null ? null : entries.SingleOrDefault(r => r.StudentId == user.Id);
            bool active = !item.IsCancelled && item.StartsUtc > now;
            bool student = user != null && user.Role == UserRole.Student;
            c.Manage = user != null && user.Role == UserRole.Organizer && item.OrganizerId == user.Id;
            c.Edit = c.Manage && active;
            c.Join = active && student && own == null;
            c.Leave = active && student && own != null;
            if (item.IsCancelled) c.Status = "لغوشده";
            else if (own != null)
                c.Status = own.Status == RegistrationStatus.Confirmed ? "ثبت‌نام قطعی" :
                    "صف انتظار • نفر " + (1 + entries.Count(r => r.Status == RegistrationStatus.Waitlisted && r.Id < own.Id));
            else if (!active) c.Status = "شروع شده";
            else c.Status = student ? "ثبت‌نام نکرده‌اید" : "پیش رو";
            return c;
        }

        public Card Details(string key, int id, bool management = false)
        {
            return store.Read(db => {
                var user = string.IsNullOrEmpty(key) ? null : Actor(db, key);
                var item = Find(db, id);
                var entries = Entries(db, id);
                var card = Describe(item, user, entries, clock());
                if (management) { Require(user != null, "ابتدا وارد شوید."); Own(item, user); }
                Require(!item.IsCancelled || card.Manage || (user != null && entries.Any(r => r.StudentId == user.Id)),
                    "رویداد در دسترس نیست.");
                card.Owner = db.Users.Where(u => u.Id == item.OrganizerId).Select(u => u.DisplayName).Single();
                if (card.Manage)
                {
                    var ids = entries.Select(r => r.StudentId).ToList();
                    var people = db.Users.Where(u => ids.Contains(u.Id)).ToList().ToDictionary(u => u.Id);
                    card.Participants = new List<Person>();
                    card.Queue = new List<Person>();
                    foreach (var r in entries)
                    {
                        var list = r.Status == RegistrationStatus.Confirmed ? card.Participants : card.Queue;
                        var person = Profile(people[r.StudentId]);
                        person.Position = list.Count + 1;
                        list.Add(person);
                    }
                }
                return card;
            });
        }
    }
}
