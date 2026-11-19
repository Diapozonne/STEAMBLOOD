using UnityEngine;

namespace Steamblood
{
    public class CheckpointZone : MonoBehaviour
    {
        public CombatZone nextFight;
        public BossArena nextBoss;
        bool inside;

        void Reset()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null)
                box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (inside || FlashbackManager.Cutscene)
                return;
            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor == null)
                return;
            inside = true;
            Commit(motor);
        }

        public void Commit(PlayerMotor motor)
        {
            if (motor == null || FlashbackManager.Cutscene)
                return;
            Checkpoint.Save(motor);
            if (name.IndexOf("Blockpost", System.StringComparison.OrdinalIgnoreCase) >= 0)
                Pistol.ClearChapter();
            if (nextFight != null && !nextFight.Completed)
                nextFight.ResetEncounter();
            if (nextBoss != null && !nextBoss.Completed)
                nextBoss.ResetEncounter();
        }

        void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerMotor>() != null)
                inside = false;
        }
    }
}
