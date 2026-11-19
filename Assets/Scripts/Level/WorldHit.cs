using System.Collections.Generic;
using UnityEngine;

namespace Steamblood
{
    public static class WorldHit
    {
        public static void DamageProps(Vector3 origin, float radius, float damage)
        {
            if (damage <= 0f || radius <= 0f)
                return;
            var hits = Physics.OverlapSphere(origin, radius, ~0, QueryTriggerInteraction.Ignore);
            var seen = new List<Destructible>();
            for (int i = 0; i < hits.Length; i++)
            {
                var prop = hits[i].GetComponentInParent<Destructible>();
                if (prop == null || seen.Contains(prop))
                    continue;
                seen.Add(prop);
                prop.TakeDamage(damage);
            }
        }

        public static void Blast(Vector3 origin, float radius, float damage)
        {
            FeelVfx.Bang(origin, false);
            AudioManager.Cue(a => a.Explosion, 0.08f, "blast");
            var hits = Physics.OverlapSphere(origin, radius, ~0, QueryTriggerInteraction.Collide);
            var enemies = new List<EnemyBase>();
            var props = new List<Destructible>();
            bool player = false;
            for (int i = 0; i < hits.Length; i++)
            {
                var prop = hits[i].GetComponentInParent<Destructible>();
                if (prop != null && !props.Contains(prop))
                {
                    props.Add(prop);
                    prop.TakeDamage(damage);
                }
                var enemy = hits[i].GetComponentInParent<EnemyBase>();
                if (enemy != null && enemy.IsAlive && !enemies.Contains(enemy))
                {
                    enemies.Add(enemy);
                    enemy.TakeDamage(damage);
                }
                if (!player)
                {
                    var body = hits[i].GetComponentInParent<PlayerMotor>();
                    if (body != null)
                    {
                        player = true;
                        EnemyBase.DamagePlayer(body.GetComponent<PlayerResources>(), damage);
                    }
                }
            }
        }
    }
}
