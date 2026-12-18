
using System;
using System.Collections.Generic;
using DormMatePH.Models;

namespace DormMatePH.ViewModels
{
    public class PresenceTrackerViewModel
    {
        
        public int Id { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Reason { get; set; }

        public string CurrentUserId { get; set; } = string.Empty;
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthLabel { get; set; } = string.Empty;

        public List<PresenceRecord> Records { get; set; }
            = new List<PresenceRecord>();

        public List<List<PresenceCalendarDayViewModel>> CalendarWeeks
            { get; set; }
            = new List<List<PresenceCalendarDayViewModel>>();
    }

    public class PresenceCalendarDayViewModel
    {
        public DateTime Date { get; set; }
        public bool IsCurrentMonth { get; set; }
        public bool IsToday { get; set; }
        public bool IsAway { get; set; }
        public string? Reason { get; set; }
    }
}

