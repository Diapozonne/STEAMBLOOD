using UnityEngine;
using UnityEngine.InputSystem;

namespace Steamblood
{
    public class PlayerMelee : MonoBehaviour
    {
        public float damage = 15f;
        public float cooldown = 0.5f;
        public float range = 2.4f;
        public float holdTime = 0.35f;

        float gap;
        float held;

        void Update()
        {
            float dt = Time.deltaTime;
            if (gap > 0f)
                gap -= dt;
            if (ArmRipSequence.Playing || FlashbackManager.Cutscene)
            {
                held = 0f;
                return;
            }
            var keyboard = Keyboard.current;
            bool down = keyboard != null && keyboard.eKey.isPressed && Interactable.Focus == null;
            var finisher = GetComponent<FinisherSystem>();
            if (finisher != null && finisher.IsPerforming)
                down = false;
            if (!down)
            {
                held = 0f;
                return;
            }
            held += dt;
            if (held < holdTime || gap > 0f)
                return;
            held = 0f;
            gap = cooldown;
            var upgrades = GetComponent<PlayerUpgrades>();
            if (upgrades != null)
                gap *= upgrades.CooldownMultiplier;
            Kick();
        }

        void Kick()
        {
            var aim = GetComponentInChildren<Camera>();
            Vector3 forward = aim != null ? aim.transform.forward : transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
                forward = transform.forward;
            forward.Normalize();
            EnemyBase best = null;
            float bestDist = range;
            var found = FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude);
            for (int i = 0; i < found.Length; i++)
            {
                var enemy = found[i];
                if (enemy == null || !enemy.IsAlive)
                    continue;
                Vector3 to = enemy.transform.position - transform.position;
                to.y = 0f;
                float dist = to.magnitude;
                if (dist > bestDist || dist < 0.05f)
                    continue;
                if (Vector3.Dot(forward, to.normalized) < 0.2f)
                    continue;
                bestDist = dist;
                best = enemy;
            }
            GearPose.Play(this, "Melee", 0.3f);
            FeelVfx.Sparks(transform.position + forward * 0.8f + Vector3.up);
            if (best == null)
                return;
            float amount = damage;
            var upgrades = GetComponent<PlayerUpgrades>();
            if (upgrades != null)
                amount *= upgrades.DamageMultiplier;
            best.TakeDamage(amount);
            best.Push(forward * 9f);
            best.StunFor(0.2f);
            DamagePopup.Spawn(best.transform.position + Vector3.up * 1.4f, amount);
            AudioManager.Cue(a => a.Punch);
        }
    }
}
