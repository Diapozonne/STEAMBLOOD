using UnityEngine;

namespace Steamblood
{
    public class FlashbackWalker : MonoBehaviour
    {
        public float speed = 2.6f;

        CharacterController controller;
        PlayerInputHandler input;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (controller == null)
            {
                controller = gameObject.AddComponent<CharacterController>();
                controller.height = 1.8f;
                controller.radius = 0.3f;
                controller.center = new Vector3(0f, 0.9f, 0f);
            }
        }

        public void Activate(Vector3 position, Quaternion rotation)
        {
            if (controller != null)
                controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            if (controller != null)
                controller.enabled = true;
            enabled = true;
        }

        public void Deactivate()
        {
            enabled = false;
            if (controller != null)
                controller.enabled = false;
        }

        void Update()
        {
            input ??= FindAnyObjectByType<PlayerInputHandler>();
            Vector2 move = input != null ? input.Move : Vector2.zero;
            Vector3 wish = transform.forward * move.y + transform.right * move.x;
            if (wish.sqrMagnitude > 1f)
                wish.Normalize();
            Vector3 step = wish * speed;
            step.y = -4f;
            if (controller != null && controller.enabled)
                controller.Move(step * Time.deltaTime);
        }
    }
}
