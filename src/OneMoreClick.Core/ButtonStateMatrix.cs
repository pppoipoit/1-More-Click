using System;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Pure enable-state matrix for the ForegroundTab action bar (ADD / REMOVE / SAVE /
    /// RABBIT_RUN / SNAIL_TURBO). Zero I/O, no UI dependencies — unit-test friendly.
    /// </summary>
    public static class ButtonStateMatrix
    {
        /// <summary>Computed enable states for the five action-bar buttons.</summary>
        public struct ButtonStates
        {
            public bool Add;
            public bool Remove;
            public bool Save;
            public bool Rabbit;
            public bool Snail;
        }

        /// <summary>
        /// Exact enable conditions (Flow v2 spec):
        ///   ADD     = srcSelectedCount > 0 && !running
        ///   REMOVE  = plSelectedCount > 0 && !running
        ///   SAVE    = plCount > 0 && dirty && !running
        ///   RABBIT  = saved && plCount > 0 && !running
        ///   SNAIL   = saved && plCount > 0 && !running
        /// </summary>
        public static ButtonStates Compute(int srcSelectedCount, int plSelectedCount, int plCount,
            bool dirty, bool saved, bool running)
        {
            bool notRunning = !running;
            return new ButtonStates
            {
                Add    = srcSelectedCount > 0 && notRunning,
                Remove = plSelectedCount > 0 && notRunning,
                Save   = plCount > 0 && dirty  && notRunning,
                Rabbit = saved  && plCount > 0 && notRunning,
                Snail  = saved  && plCount > 0 && notRunning,
            };
        }
    }
}