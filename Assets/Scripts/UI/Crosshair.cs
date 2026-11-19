using UnityEngine;
using UnityEngine.UI;

namespace Steamblood
{
    public class Crosshair : MonoBehaviour
    {
        Image[] hairs;
        static readonly Color Idle = new Color(0.25f, 0.95f, 1f, 0.95f);
        static readonly Color Hot = new Color(1f, 0.16f, 0.12f, 0.95f);

        void Awake()
        {
            hairs = GetComponentsInChildren<Image>(true);
        }

        void Update()
        {
            if (hairs == null || hairs.Length == 0)
                hairs = GetComponentsInChildren<Image>(true);
            bool enemy = AimedAtEnemy();
            Color color = enemy ? Hot : Idle;
            for (int i = 0; i < hairs.Length; i++)
            {
                if (hairs[i] != null)
                    hairs[i].color = color;
            }
        }

        static bool AimedAtEnemy()
        {
            var cam = Camera.main;
            if (cam == null)
                return false;
            Vector3 origin = cam.transform.position + cam.transform.forward * 0.45f;
            if (!Physics.Raycast(origin, cam.transform.forward, out var hit, 48f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            return hit.collider != null && hit.collider.GetComponentInParent<EnemyBase>() != null;
        }
    }
}
