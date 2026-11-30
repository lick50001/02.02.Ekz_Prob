using System;

namespace Common
{
    public class EventItem
    {
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime Date { get; set; }
        public DateTime DateEnd { get; set; }
        public string DateText { get; set; } = "";
        public string City { get; set; } = "";
        public string Source { get; set; } = "";
        public string Link { get; set; } = "";
    }
}
