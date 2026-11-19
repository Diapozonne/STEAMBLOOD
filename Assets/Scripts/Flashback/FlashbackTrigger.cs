using UnityEngine;

namespace Steamblood
{
    public class FlashbackTrigger : MonoBehaviour
    {
        public int flashbackId = 1;
        public bool photo;
        public bool triggered;

        PlayerMotor walker;

        void Reset()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null)
                box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (other == null)
                return;
            bool body = other.GetComponentInParent<PlayerMotor>() != null;
            bool memoryBody = other.GetComponentInParent<FlashbackWalker>() != null;
            if (photo)
            {
                if ((memoryBody || body) && FlashbackManager.InMemory)
                    FlashbackManager.Instance.EndFlashback();
                return;
            }

            if (triggered || !body || FlashbackManager.InMemory)
                return;
            triggered = true;
            walker = other.GetComponentInParent<PlayerMotor>();
            FlashbackManager.Instance?.PlayFlashback(flashbackId);
        }

        void OnTriggerExit(Collider other)
        {
            TryFinish(other != null ? other.GetComponentInParent<PlayerMotor>() : null);
        }

        void Update()
        {
            TryFinish(walker);
        }

        void TryFinish(PlayerMotor motor)
        {
            if (photo || !triggered || motor == null || !FlashbackManager.InMemory)
                return;
            var box = GetComponent<BoxCollider>();
            if (box == null || Mathf.Max(box.size.x, box.size.z) < 6f)
                return;
            if (Contains(box, motor.transform.position + Vector3.up * 0.9f))
                return;
            walker = null;
            FlashbackManager.Instance.EndFlashback();
        }

        bool Contains(BoxCollider box, Vector3 world)
        {
            Vector3 local = transform.InverseTransformPoint(world) - box.center;
            Vector3 half = box.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }
    }
}
