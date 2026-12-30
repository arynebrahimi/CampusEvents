using CampusEvents.Application;
using CampusEvents.Domain;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CampusEvents.Tests
{
    internal sealed class Memory : IStore, IData
    {
        private readonly List<User> users = new List<User>();
        private readonly List<Event> events = new List<Event>();
        private readonly List<Registration> rows = new List<Registration>();
        private int sequence;
        private readonly object gate = new object();
        public IQueryable<User> Users => users.AsQueryable();
        public IQueryable<Event> Events => events.AsQueryable();
        public IQueryable<Registration> Registrations => rows.AsQueryable();
        public void Add(User item) { item.Id = users.Count + 1; users.Add(item); }
        public void Add(Event item) { item.Id = events.Count + 1; events.Add(item); }
        public void Add(Registration item) { item.Id = ++sequence; rows.Add(item); }
        public void Delete(Registration item) => rows.Remove(item);
        public T Read<T>(Func<IData,T> f) { lock (gate) return f(this); }
        public T Write<T>(Func<IData,T> f) { lock (gate) return f(this); }
    }

    internal sealed class FastPasswords : IPasswords
    {
        public string Hash(string password) => "test-only:" + password;
        public bool Verify(string password, string encoded) => encoded == Hash(password);
    }
}
