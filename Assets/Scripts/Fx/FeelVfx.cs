using UnityEngine;

namespace Steamblood
{
    public static class FeelVfx
    {
        public static void Feet(Vector3 position)
        {
            Burst(position + Vector3.up * 0.08f, new Color(0.85f, 0.82f, 0.78f, 0.7f), 10, 1.4f, 0.16f);
        }

        public static void Dust(Vector3 position)
        {
            Burst(position + Vector3.up * 0.05f, new Color(0.55f, 0.48f, 0.4f, 0.75f), 14, 2f, 0.18f);
        }

        public static void Sparks(Vector3 position)
        {
            Burst(position, new Color(1f, 0.78f, 0.35f, 1f), 8, 3.2f, 0.06f);
        }

        public static void Blood(Vector3 position)
        {
            Burst(position, new Color(0.45f, 0.05f, 0.06f, 0.9f), 7, 2.2f, 0.08f);
        }

        public static void Steam(Vector3 position)
        {
            Burst(position, new Color(0.9f, 0.9f, 0.92f, 0.65f), 16, 1.6f, 0.2f);
        }

        public static void Muzzle(Vector3 position)
        {
            Burst(position, new Color(1f, 0.9f, 0.55f, 1f), 6, 2.4f, 0.07f);
        }

        public static void Tracer(Vector3 from, Vector3 to, Color color)
        {
            var go = new GameObject("Tracer");
            var line = go.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.startWidth = 0.025f;
            line.endWidth = 0.008f;
            line.material = PrototypeAssets.Unlit(color);
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, 0f);
            Object.Destroy(go, 0.07f);
        }

        public static void Bang(Vector3 position, bool boss)
        {
            int count = boss ? 48 : 18;
            Burst(position + Vector3.up, new Color(1f, 0.72f, 0.35f, 1f), count, boss ? 6f : 3.5f, boss ? 0.22f : 0.12f);
            Burst(position + Vector3.up * 0.6f, new Color(0.75f, 0.78f, 0.8f, 0.7f), count / 2, 2f, boss ? 0.35f : 0.2f);
            Burst(position + Vector3.up * 0.4f, new Color(0.25f, 0.22f, 0.2f, 0.55f), count / 3, 1.2f, boss ? 0.45f : 0.25f);
            EnemySignals.RaiseNoise(position);
            var view = Object.FindAnyObjectByType<PlayerCamera>();
            var body = Object.FindAnyObjectByType<PlayerMotor>();
            if (view == null || body == null)
                return;
            float dist = Vector3.Distance(body.transform.position, position);
            float reach = boss ? 36f : 10f;
            if (dist > reach)
                return;
            float near = 1f - dist / reach;
            view.Shake(boss ? 0.45f : 0.18f, (boss ? 0.28f : 0.08f) * near);
        }

        public static void Burst(Vector3 position, Color color, int count, float speed, float size)
        {
            var go = new GameObject("FeelFx");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.45f;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            ps.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);
            ps.Emit(count);
            Object.Destroy(go, 1.2f);
        }
    }
}
