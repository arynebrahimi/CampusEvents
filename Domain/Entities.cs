using System;

namespace CampusEvents.Domain
{
    public enum UserRole { Student, Organizer, Admin }
    public enum EventCategory { Workshop, Seminar, Competition, Trip, Other }
    public enum RegistrationStatus { Confirmed, Waitlisted }

    public class User
    {
        public int Id { get; set; }
        public string DisplayName { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public UserRole Role { get; set; }
        public bool Disabled { get; set; }
        public int Failures { get; set; }
        public DateTime? BlockedUntil { get; set; }
        public string SessionKey { get; set; }
    }

    public class Event
    {
        public int Id { get; set; }
        public int OrganizerId { get; set; }
        public User Organizer { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public EventCategory Category { get; set; }
        public DateTime StartsUtc { get; set; }
        public DateTime EndsUtc { get; set; }
        public string Location { get; set; }
        public int Capacity { get; set; }
        public bool IsCancelled { get; set; }
    }

    public class Registration
    {
        public int Id { get; set; }
        public int EventId { get; set; }
        public Event Event { get; set; }
        public int StudentId { get; set; }
        public User Student { get; set; }
        public RegistrationStatus Status { get; set; }
        public DateTime JoinedUtc { get; set; }
    }
}
