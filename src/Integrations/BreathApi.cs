using System;
using System.Reflection;

namespace Siren
{
    // Optional seconds-based providers. Never bind a private field by a guessed name.
    internal sealed class BreathApi<T>
    {
        readonly Func<T, float> maximum;
        readonly Func<T, bool> infinite;
        readonly Action<T, float> drain;
        readonly Func<bool> enabled;

        internal BreathApi(Type api, Type plugin = null)
        {
            Delegate Bind(string name, Type signature, params Type[] args)
            {
                var method =
                    api.GetMethod(name, BindingFlags.Static | BindingFlags.Public, null, args, null)
                    ?? throw new MissingMethodException(api.FullName, name);
                return method.CreateDelegate(signature);
            }
            maximum = (Func<T, float>)Bind("GetMaxBreath", typeof(Func<T, float>), typeof(T));
            infinite = (Func<T, bool>)Bind("HasInfiniteBreath", typeof(Func<T, bool>), typeof(T));
            drain =
                (Action<T, float>)
                    Bind("DrainBreath", typeof(Action<T, float>), typeof(T), typeof(float));
            var check = plugin?.GetMethod(
                "IsEnabled",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                Type.EmptyTypes,
                null
            );
            if (check != null)
                enabled = (Func<bool>)check.CreateDelegate(typeof(Func<bool>));
        }

        internal Action<float> Begin(T player, float percent)
        {
            if (enabled != null && !enabled())
                return null;
            if (infinite(player))
                return _ => { };
            float seconds = maximum(player);
            if (!(seconds > 0) || float.IsInfinity(seconds))
                return null;
            float cost = seconds * Math.Min(100, Math.Max(0, percent)) * .01f;
            float left = 1;
            return fraction =>
            {
                if (!(fraction > 0) || left <= 0 || cost <= 0)
                    return;
                float part = Math.Min(left, fraction);
                left -= part;
                if ((enabled == null || enabled()) && !infinite(player))
                    drain(player, cost * part);
            };
        }
    }
}
