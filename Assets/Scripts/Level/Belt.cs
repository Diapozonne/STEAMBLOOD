using UnityEngine;

namespace Steamblood
{
    public class Belt : MonoBehaviour
    {
        public Vector3 travel = new Vector3(0f, 0f, 4f);
        public float speed = 1.4f;

        Vector3 home;
        float clock;

        void Awake()
        {
            home = transform.position;
        }

        void LateUpdate()
        {
            clock += Time.deltaTime * speed;
            float along = Mathf.PingPong(clock, 1f);
            Vector3 next = home + travel * along;
            Vector3 delta = next - transform.position;
            transform.position = next;
            if (delta.sqrMagnitude < 0.0000001f)
                return;

            Vector3 half = Vector3.Scale(transform.lossyScale, new Vector3(0.42f, 0.5f, 0.42f));
            half.y = 0.7f;
            Vector3 center = transform.position + Vector3.up * (transform.lossyScale.y * 0.5f + 0.4f);
            var hits = Physics.OverlapBox(center, half, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null || hits[i].transform.IsChildOf(transform))
                    continue;
                var body = hits[i].GetComponentInParent<CharacterController>();
                if (body == null || !body.enabled)
                    continue;
                body.Move(delta);
            }
        }
    }
}
