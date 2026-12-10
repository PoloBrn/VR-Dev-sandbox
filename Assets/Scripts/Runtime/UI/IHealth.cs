using System;

namespace Sandbox.Runtime.Health
{
    /// <summary>
    /// Defines the common health information required by a health bar.
    /// </summary>
    public interface IHealth
    {
        event Action<float, float> HealthChanged;

        float CurrentHealth { get; }
        float MaxHealth { get; }
        float Normalized { get; }
        bool IsDead { get; }
    }
}
