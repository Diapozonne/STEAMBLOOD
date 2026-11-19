using UnityEngine;

namespace Steamblood
{
    public class SteamWorker : EnemyBase
    {
        Transform pipe;

        protected override void Awake()
        {
            dodgeChance = 0.2f;
            maxHealth = 70f;
            damage = 12f;
            moveSpeed = 3.5f;
            attackRange = 2f;
            attackCooldown = 1.5f;
            detectionRange = 14f;
            finisherWater = 24;
            base.Awake();
            var boiler = GetComponentInChildren<BoilerPoint>();
            if (boiler != null && boiler.transform.parent == transform)
                boiler.transform.localPosition = new Vector3(0f, 1.15f, 0.7f);
        }

        protected override void BuildVisuals()
        {
            if (BlockoutVisual.Attach(transform, "SteamWorker") != null)
            {
                var boilerGo = new GameObject("Boiler");
                boilerGo.transform.SetParent(transform, false);
                boilerGo.transform.localPosition = new Vector3(0f, 1.15f, 0.35f);
                var box = boilerGo.AddComponent<BoxCollider>();
                box.size = new Vector3(0.4f, 0.4f, 0.35f);
                boilerGo.AddComponent<BoilerPoint>();
                try { boilerGo.tag = "Boiler"; } catch { /* тег появится вместе с TagManager */ }
                BlockoutVisual.Puff(transform, new Vector3(0f, 1.55f, 0.15f), new Color(1f, 0.72f, 0.4f, 0.7f), 10f);
                var character = gameObject.AddComponent<CharacterController>();
                character.height = 1.9f;
                character.radius = 0.4f;
                character.center = new Vector3(0f, 0.95f, 0f);
                character.stepOffset = 0.3f;
                return;
            }

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.85f, 0.7f);
            var bodyCol = body.GetComponent<Collider>();
            if (bodyCol != null)
                Strip(bodyCol);
            Paint(body, new Color(0.45f, 0.28f, 0.16f), false);

            var boiler = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boiler.name = "Boiler";
            boiler.transform.SetParent(transform, false);
            boiler.transform.localPosition = new Vector3(0f, 1.15f, 0.7f);
            boiler.transform.localScale = new Vector3(0.38f, 0.38f, 0.28f);
            boiler.AddComponent<BoilerPoint>();
            try { boiler.tag = "Boiler"; } catch { /* тег появится вместе с TagManager */ }
            Paint(boiler, new Color(1f, 0.45f, 0.12f), true);

            pipe = Cylinder("Pipe", new Vector3(0.42f, 1.05f, 0.35f), new Vector3(0.08f, 0.42f, 0.08f), new Color(0.55f, 0.42f, 0.24f));
            Cylinder("ArmL", new Vector3(-0.42f, 1.15f, 0.1f), new Vector3(0.1f, 0.28f, 0.1f), new Color(0.4f, 0.26f, 0.16f));
            Cylinder("ArmR", new Vector3(0.42f, 1.15f, 0.1f), new Vector3(0.1f, 0.28f, 0.1f), new Color(0.4f, 0.26f, 0.16f));
            Cube("EyeL", new Vector3(-0.12f, 1.55f, 0.28f), Vector3.one * 0.08f, new Color(1f, 0.72f, 0.3f));
            Cube("EyeR", new Vector3(0.12f, 1.55f, 0.28f), Vector3.one * 0.08f, new Color(1f, 0.72f, 0.3f));

            var cc = gameObject.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.4f;
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.stepOffset = 0.3f;
        }

        protected override void OnAttack()
        {
            if (pipe != null)
                pipe.localRotation = Quaternion.Euler(70f, 0f, 0f);
        }

        protected override void Update()
        {
            base.Update();
            if (pipe != null && attackTimer < attackCooldown - 0.25f)
                pipe.localRotation = Quaternion.identity;
        }

        protected override float DamageMultiplier(RaycastHit hit)
        {
            if (hit.collider != null && hit.collider.GetComponent<BoilerPoint>() != null)
                return 2f;
            return 1f;
        }

        protected override void SpawnDeath()
        {
            Burst(new Color(1f, 0.55f, 0.25f), 36);
        }

        Transform Cylinder(string objectName, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = objectName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null && objectName != "Boiler")
                Strip(col);
            Paint(go, color, objectName.StartsWith("Eye"));
            return go.transform;
        }

        void Cube(string objectName, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objectName;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null)
                Strip(col);
            Paint(go, color, true);
        }
    }
}
