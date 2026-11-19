using UnityEngine;

namespace Steamblood
{
    public class UpgradeZone : MonoBehaviour
    {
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
            UpgradeUI.Open(motor);
        }

        void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<PlayerMotor>() != null)
                inside = false;
        }
    }
}
