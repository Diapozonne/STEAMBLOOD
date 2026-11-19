using System;
using UnityEngine;

namespace Steamblood
{
    [Serializable]
    public class FloorSpan
    {
        public float y;
        public float z0;
        public float z1;
        public float sideY = 1.2f;
        public bool sides = true;
    }

    [Serializable]
    public class LineProbe
    {
        public Vector3 origin;
        public Vector3 direction;
        public float distance = 3f;
        public bool expectHit = true;
    }

    public class CampaignRouteCheck : MonoBehaviour
    {
        public FloorSpan[] spans;
        public Vector3[] samples;
        public LineProbe[] lines;
        public int neon;
        public int drones;
        public int dischargers;
        public int giants;
        public int hybrids;
        public int allies;
        public int secrets = 1;
        public int lifts;
        public int electric;
        public int presses;
        public int shredders;
        public int doors;
        public bool generator;
        public bool executioner;
        public bool almight;

        void Start()
        {
            StartCoroutine(Run());
        }

        System.Collections.IEnumerator Run()
        {
            yield return null;
            yield return new WaitForFixedUpdate();
            Physics.SyncTransforms();

            int holes = 0;
            int blocks = 0;
            int open = 0;
            string where = "";
            string gaps = "";
            if (spans != null)
            {
                for (int s = 0; s < spans.Length; s++)
                {
                    var span = spans[s];
                    if (span == null)
                        continue;
                    for (float z = span.z0; z <= span.z1; z += 2f)
                    {
                        var feet = new Vector3(0f, span.y, z);
                        if (!Physics.Raycast(feet + Vector3.up * 3f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            holes++;
                            if (holes <= 10)
                                where += "h" + z.ToString("0") + " ";
                        }
                        var hit = Blocker(feet);
                        if (hit != null)
                        {
                            blocks++;
                            if (blocks <= 10)
                                where += z.ToString("0") + ":" + hit.name + " ";
                        }
                        if (!span.sides)
                            continue;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            if (Physics.Raycast(new Vector3(0f, span.sideY, z), Vector3.right * side, 28f, ~0, QueryTriggerInteraction.Ignore))
                                continue;
                            open++;
                            if (open <= 8)
                                gaps += side + "@" + z.ToString("0") + " ";
                        }
                    }
                }
            }

            if (samples != null)
            {
                for (int i = 0; i < samples.Length; i++)
                {
                    var feet = samples[i];
                    if (Physics.Raycast(feet + Vector3.up * 2f, Vector3.down, 4f, ~0, QueryTriggerInteraction.Ignore))
                        continue;
                    holes++;
                    if (holes <= 12)
                        where += "s" + feet.z.ToString("0") + " ";
                }
            }

            int missed = 0;
            string bad = "";
            if (lines != null)
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    var line = lines[i];
                    if (line == null)
                        continue;
                    bool hit = Physics.Raycast(line.origin, line.direction.normalized, line.distance, ~0, QueryTriggerInteraction.Ignore);
                    if (hit == line.expectHit)
                        continue;
                    missed++;
                    if (missed <= 8)
                        bad += (line.expectHit ? "open " : "blocked ") + line.origin.z.ToString("0") + " ";
                }
            }

            int stuck = 0;
            string who = "";
            var enemies = FindObjectsByType<EnemyBase>(FindObjectsInactive.Include);
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (enemy == null)
                    continue;
                var hit = Blocker(enemy.transform.position);
                if (hit == null)
                    continue;
                stuck++;
                if (stuck <= 8)
                    who += enemy.name + "@" + hit.name + " ";
            }

            string actors = ActorLine(enemies);
            Debug.Log($"CampaignRoute {gameObject.scene.name} holes {holes} blocks {blocks} [{where}] side {open} [{gaps}] probes {missed} [{bad}] stuck {stuck} [{who}] {actors}");
        }

        string ActorLine(EnemyBase[] enemies)
        {
            int neonN = 0;
            int droneN = 0;
            int dischargeN = 0;
            int giantN = 0;
            int hybridN = 0;
            bool gen = false;
            bool exe = false;
            bool alm = false;
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (enemy is NeonSoldier) neonN++;
                else if (enemy is SparkDrone) droneN++;
                else if (enemy is Discharger) dischargeN++;
                else if (enemy is GiantAutomaton) giantN++;
                else if (enemy is HybridEnemy) hybridN++;
                else if (enemy is BossGenerator) gen = true;
                else if (enemy is BossExecutioner) exe = true;
                else if (enemy is BossAlmight) alm = true;
            }

            int allyN = FindObjectsByType<AllyHybrid>(FindObjectsInactive.Include).Length;
            int secretN = FindObjectsByType<SecretZone>(FindObjectsInactive.Include).Length;
            int liftN = FindObjectsByType<RideLift>(FindObjectsInactive.Include).Length;
            int floorN = FindObjectsByType<ElectricFloor>(FindObjectsInactive.Include).Length;
            int pressN = FindObjectsByType<Press>(FindObjectsInactive.Include).Length;
            int shredN = FindObjectsByType<Shredder>(FindObjectsInactive.Include).Length;
            int doorN = FindObjectsByType<Door>(FindObjectsInactive.Include).Length;
            string fail = "";
            if (neonN < neon) fail += "neon ";
            if (droneN < drones) fail += "drones ";
            if (dischargeN < dischargers) fail += "dischargers ";
            if (giantN < giants) fail += "giants ";
            if (hybridN < hybrids) fail += "hybrids ";
            if (allyN < allies) fail += "allies ";
            if (secretN < secrets) fail += "secrets ";
            if (liftN < lifts) fail += "lifts ";
            if (floorN < electric) fail += "electric ";
            if (pressN < presses) fail += "press ";
            if (shredN < shredders) fail += "shredder ";
            if (doorN < doors) fail += "doors ";
            if (generator && !gen) fail += "generator ";
            if (executioner && !exe) fail += "executioner ";
            if (almight && !alm) fail += "almight ";
            if (fail.Length == 0)
                fail = "ok";
            return $"cast neon {neonN} drone {droneN} discharge {dischargeN} giant {giantN} hybrid {hybridN} ally {allyN} secret {secretN} lift {liftN} floor {floorN} press {pressN} shred {shredN} door {doorN} missing [{fail}]";
        }

        static Collider Blocker(Vector3 feet)
        {
            var hits = Physics.OverlapCapsule(feet + Vector3.up * 0.45f, feet + Vector3.up * 1.45f, 0.34f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                if (hit == null || hit.isTrigger)
                    continue;
                if (hit.GetComponentInParent<PlayerMotor>() != null)
                    continue;
                if (hit.GetComponentInParent<EnemyBase>() != null)
                    continue;
                if (hit.GetComponentInParent<AllyHybrid>() != null)
                    continue;
                if (hit.bounds.max.y < feet.y + 0.28f)
                    continue;
                return hit;
            }
            return null;
        }
    }
}
