using System;
using UnityEngine;

namespace Steamblood
{
    public class UpgradePoints : MonoBehaviour
    {
        public static UpgradePoints Instance { get; private set; }

        public int Points { get; private set; }
        public event Action<int> OnPointsChanged;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void AddPoints(int amount)
        {
            if (amount <= 0)
                return;
            Points += amount;
            OnPointsChanged?.Invoke(Points);
        }

        public bool SpendPoints(int amount)
        {
            if (amount <= 0 || Points < amount)
                return false;
            Points -= amount;
            OnPointsChanged?.Invoke(Points);
            return true;
        }

        public void SetPoints(int value)
        {
            Points = Mathf.Max(0, value);
            OnPointsChanged?.Invoke(Points);
        }
    }
}
