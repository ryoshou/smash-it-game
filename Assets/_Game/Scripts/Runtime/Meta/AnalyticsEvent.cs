using System;
using System.Collections.Generic;

namespace Game.Meta
{
    /// <summary>One play event for the analytics service: a Firebase-safe name and its parameters.</summary>
    public readonly struct AnalyticsEvent
    {
        private static readonly IReadOnlyList<(string key, long value)> NoInts = Array.Empty<(string, long)>();
        private static readonly IReadOnlyList<(string key, string value)> NoStrings = Array.Empty<(string, string)>();

        public AnalyticsEvent(string name, IReadOnlyList<(string key, long value)> ints = null,
            IReadOnlyList<(string key, string value)> strings = null)
        {
            Name = name;
            Ints = ints ?? NoInts;
            Strings = strings ?? NoStrings;
        }

        public string Name { get; }
        public IReadOnlyList<(string key, long value)> Ints { get; }
        public IReadOnlyList<(string key, string value)> Strings { get; }

        public override string ToString()
        {
            var parts = new List<string>();
            foreach (var (key, value) in Ints) parts.Add($"{key}={value}");
            foreach (var (key, value) in Strings) parts.Add($"{key}={value}");
            return $"{Name} {{{string.Join(", ", parts)}}}";
        }
    }
}
