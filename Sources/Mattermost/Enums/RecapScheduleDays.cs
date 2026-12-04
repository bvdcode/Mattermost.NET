using System;

namespace Mattermost.Enums
{
    /// <summary>Days on which a recap schedule can run.</summary>
    [Flags]
    public enum RecapScheduleDays
    {
        /// <summary>No days selected.</summary>
        None = 0,

        /// <summary>Sunday.</summary>
        Sunday = 1 << 0,

        /// <summary>Monday.</summary>
        Monday = 1 << 1,

        /// <summary>Tuesday.</summary>
        Tuesday = 1 << 2,

        /// <summary>Wednesday.</summary>
        Wednesday = 1 << 3,

        /// <summary>Thursday.</summary>
        Thursday = 1 << 4,

        /// <summary>Friday.</summary>
        Friday = 1 << 5,

        /// <summary>Saturday.</summary>
        Saturday = 1 << 6,

        /// <summary>Monday through Friday.</summary>
        Weekdays = Monday | Tuesday | Wednesday | Thursday | Friday,

        /// <summary>All seven days.</summary>
        EveryDay = Weekdays | Saturday | Sunday
    }
}
