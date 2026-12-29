using System;

namespace RaccoonRush.Core
{
    /// <summary>One match setup a day, the same for everyone: house, loot, gadgets, twist and bots.</summary>
    public static class DailyHouse
    {
        static readonly DateTime First = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>Changes at midnight UTC everywhere at once. Day 1 is 1 January 2027; test days before it count down.</summary>
        public static int Number(DateTime utc) => (int)Math.Floor((utc - First).TotalDays) + 1;
        public static ulong Seed(int number) => new Rng(0xDA11UL + (ulong)(long)number).Next();
        public static TimeSpan UntilNext(DateTime utc) => utc.Date.AddDays(1) - utc;
    }
}
