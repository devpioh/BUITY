using System;

namespace Buity.Core
{
    public static class ManualTicker
    {
        public static void Tick(ITickable target, float deltaSeconds)
        {
            if (target is null)
                throw new ArgumentNullException(nameof(target));

            if (deltaSeconds < 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds,
                    "Delta time must be finite and non-negative.");

            target.Tick(deltaSeconds);
        }
    }
}
