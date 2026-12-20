using System;
using System.Collections.Generic;

namespace Game.Meta
{
    /// <summary>One local notification to schedule: when (device local time) and what it says.</summary>
    public readonly struct Reminder
    {
        public readonly DateTime FireAt;
        public readonly string Text;

        public Reminder(DateTime fireAt, string text)
        {
            FireAt = fireAt;
            Text = text;
        }
    }

    /// <summary>What the plan needs to know about the app right now.</summary>
    public struct ReminderContext
    {
        public bool IsOn;
        public bool IsAllowed;
        /// <summary>A full-screen ad is up: its pause is not the player leaving, so nothing is planned.</summary>
        public bool IsAdShowing;
        /// <summary>Closet item the player is closest to afford; empty when none.</summary>
        public string NearItemName;
        public int StarsShort;
    }

    /// <summary>Which reminders to schedule after a session, when (quiet hours respected) and with what text.</summary>
    public static class ReminderPlan
    {
        private static readonly IReadOnlyList<Reminder> None = Array.Empty<Reminder>();

        public static IReadOnlyList<Reminder> Build(DateTime nowLocal, ReminderContext ctx, AppConfig cfg, UiStrings s)
        {
            if (!ctx.IsOn || !ctx.IsAllowed || ctx.IsAdShowing) return None;
            if (cfg.reminderDelayHours == null || cfg.reminderDelayHours.Length == 0) return None;

            var result = new List<Reminder>(cfg.reminderDelayHours.Length);
            foreach (int hours in cfg.reminderDelayHours)
            {
                DateTime fireAt = AvoidQuietHours(nowLocal.AddHours(hours), cfg);
                if (result.Count > 0 && result[result.Count - 1].FireAt.Date == fireAt.Date) continue;
                result.Add(new Reminder(fireAt, TextFor(fireAt, ctx, cfg, s)));
            }
            result.Sort((a, b) => a.FireAt.CompareTo(b.FireAt));
            return result;
        }

        private static DateTime AvoidQuietHours(DateTime t, AppConfig cfg)
        {
            if (t.Hour >= cfg.quietStartHour) return t.Date.AddDays(1).AddHours(cfg.quietMoveToHour);
            if (t.Hour < cfg.quietEndHour) return t.Date.AddHours(cfg.quietMoveToHour);
            return t;
        }

        private static string TextFor(DateTime fireAt, ReminderContext ctx, AppConfig cfg, UiStrings s)
        {
            bool isNear = !string.IsNullOrEmpty(ctx.NearItemName) && ctx.StarsShort > 0 && ctx.StarsShort <= cfg.reminderReachStars;
            if (isNear) return string.Format(s.reminderNearItemFormat, ctx.StarsShort, ctx.NearItemName);
            if (s.reminderCatLines == null || s.reminderCatLines.Length == 0) return s.reminderTitle;
            return s.reminderCatLines[fireAt.DayOfYear % s.reminderCatLines.Length];
        }
    }
}
