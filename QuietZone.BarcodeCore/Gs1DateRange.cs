using System;

namespace QuietZone
{
    /// <summary>One date or a range of dates (AI 7007).</summary>
    public readonly struct Gs1DateRange
    {
        internal Gs1DateRange(DateTime start, DateTime end)
        {
            Start = start;
            End = end;
        }

        /// <summary>The first day.</summary>
        public DateTime Start { get; }

        /// <summary>The last day. The same as <see cref="Start"/> when the data has only one date.</summary>
        public DateTime End { get; }
    }
}
