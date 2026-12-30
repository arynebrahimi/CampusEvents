using System;
using System.Collections.Generic;
using System.Linq;
using CampusEvents.Domain;

namespace CampusEvents.Application
{
    public interface IData
    {
        IQueryable<User> Users { get; }
        IQueryable<Event> Events { get; }
        IQueryable<Registration> Registrations { get; }
        void Add(User user);
        void Add(Event item);
        void Add(Registration entry);
        void Delete(Registration entry);
    }

    public interface IStore
    {
        T Read<T>(Func<IData,T> query);
        T Write<T>(Func<IData,T> change);
    }

    public interface IPasswords
    {
        string Hash(string password);
        bool Verify(string password, string encoded);
    }

    public sealed class RuleException : Exception
    {
        public RuleException(string message) : base(message) { }
    }

    public sealed class EventInput
    {
        public string Title, Location, Description;
        public EventCategory Category;
        public DateTime Start, End;
        public int Capacity;
    }

    public sealed class Person
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public UserRole Role { get; set; }
        public bool Disabled { get; set; }
        public int Position { get; set; }
        public bool CanPromote { get; set; }
        public bool CanToggle { get; set; }
    }

    public sealed class Card
    {
        public Event Item { get; set; }
        public string Owner { get; set; }
        public int Free { get; set; }
        public int Confirmed { get; set; }
        public int Waiting { get; set; }
        public string Status { get; set; }
        public bool Join { get; set; }
        public bool Leave { get; set; }
        public bool Manage { get; set; }
        public bool Edit { get; set; }
        public List<Person> Participants { get; set; }
        public List<Person> Queue { get; set; }
    }
}
