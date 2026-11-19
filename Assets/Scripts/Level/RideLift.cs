using UnityEngine;

namespace Steamblood
{
    public class RideLift : MonoBehaviour
    {
        public float travel = 8f;
        public float speed = 2.6f;

        public float Travel => travel;

        Transform deck;
        float homeY;
        float goalY;
        int riders;

        void Awake()
        {
            deck = transform.parent != null ? transform.parent : transform;
            homeY = deck.position.y;
            goalY = homeY;
        }

        void OnTriggerEnter(Collider other)
        {
            if (!IsRider(other))
                return;
            riders++;
            if (riders != 1)
                return;
            bool atBottom = Mathf.Abs(deck.position.y - homeY) < 0.3f;
            goalY = atBottom ? homeY + travel : homeY;
        }

        void OnTriggerExit(Collider other)
        {
            if (!IsRider(other))
                return;
            riders = Mathf.Max(0, riders - 1);
        }

        void LateUpdate()
        {
            if (deck == null)
                return;
            float next = Mathf.MoveTowards(deck.position.y, goalY, speed * Time.deltaTime);
            float dy = next - deck.position.y;
            var pos = deck.position;
            pos.y = next;
            deck.position = pos;
            if (Mathf.Abs(dy) < 0.00001f)
                return;
            var hits = Physics.OverlapBox(deck.position + Vector3.up * 1.1f, new Vector3(1.35f, 1.1f, 1.35f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null || hits[i].transform.IsChildOf(deck))
                    continue;
                var body = hits[i].GetComponentInParent<CharacterController>();
                if (body == null || !body.enabled)
                    continue;
                body.Move(new Vector3(0f, dy, 0f));
            }
        }

        static bool IsRider(Collider other)
        {
            return other != null && other.GetComponentInParent<PlayerMotor>() != null;
        }
    }
}
