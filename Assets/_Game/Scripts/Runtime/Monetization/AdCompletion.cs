using System;

namespace Game.Monetization
{
    /// <summary>
    /// IAdService's promise for one full-screen ad: a Show made while one is pending is refused, and the caller hears back
    /// exactly once, however many close / fail events the SDK raises.
    /// </summary>
    public sealed class AdCompletion
    {
        private static readonly Action<bool> Ignore = _ => { };
        private Action<bool> pending;

        public bool IsPending => pending != null;

        /// <summary>False (and the callback is dropped) while another ad is pending.</summary>
        public bool Begin(Action<bool> finished)
        {
            if (IsPending) return false;
            pending = finished ?? Ignore;
            return true;
        }

        public void Finish(bool result)
        {
            var callback = pending;
            pending = null;
            callback?.Invoke(result);
        }
    }
}
