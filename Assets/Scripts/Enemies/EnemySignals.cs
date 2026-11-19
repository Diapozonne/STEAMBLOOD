using System;
using UnityEngine;

namespace Steamblood
{
    public static class EnemySignals
    {
        public static event Action<Vector3, Vector3> Gunshot;
        public static event Action<Vector3> Reload;
        public static event Action<Vector3> Ultimate;
        public static event Action<Vector3, Vector3> Dash;
        public static event Action<Vector3> Noise;

        public static void RaiseGunshot(Vector3 origin, Vector3 direction)
        {
            Gunshot?.Invoke(origin, direction);
            Noise?.Invoke(origin);
        }

        public static void RaiseReload(Vector3 position)
        {
            Reload?.Invoke(position);
        }

        public static void RaiseUltimate(Vector3 position)
        {
            Ultimate?.Invoke(position);
            Noise?.Invoke(position);
        }

        public static void RaiseDash(Vector3 position, Vector3 direction)
        {
            Dash?.Invoke(position, direction);
            Noise?.Invoke(position);
        }

        public static void RaiseNoise(Vector3 position)
        {
            Noise?.Invoke(position);
        }
    }
}
