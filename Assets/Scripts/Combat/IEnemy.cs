using UnityEngine;

namespace Steamblood
{
    public interface IEnemy
    {
        bool IsAlive { get; }
        bool CanFinish { get; }
        Faction Side { get; }
        Transform AimPoint { get; }
        void TakeDamage(float amount);
        void TakeDamage(float amount, RaycastHit hit);
        void BeginFinisher();
        void OnFinisher(PlayerResources resources, MovementSettings settings);
    }

    public static class EnemyQuery
    {
        public static bool IsActor(Collider collider)
        {
            if (collider == null)
                return false;
            return collider.GetComponentInParent<EnemyBase>() != null
                || collider.GetComponentInParent<EnemyDummy>() != null;
        }
    }
}
