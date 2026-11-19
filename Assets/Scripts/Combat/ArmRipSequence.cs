using UnityEngine;

namespace Steamblood
{
    public class ArmRipSequence : MonoBehaviour
    {
        public static bool Disarmed { get; private set; }
        public static bool Playing { get; private set; }
        public static ImplantKind LostKind { get; private set; } = ImplantKind.Fists;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ResetRun()
        {
            Disarmed = false;
            Playing = false;
        }

        BossExecutioner boss;
        PlayerMotor player;
        PlayerCamera eyes;
        Transform stumpL;
        Transform stumpR;
        UnityEngine.UI.Image veil;
        float age;
        bool hid;

        public static void Begin(BossExecutioner boss)
        {
            if (Playing || Disarmed || boss == null)
                return;
            var go = new GameObject("ArmRip");
            var sequence = go.AddComponent<ArmRipSequence>();
            sequence.boss = boss;
            sequence.player = Object.FindAnyObjectByType<PlayerMotor>();
            Playing = true;
            sequence.Boot();
        }

        public static void RestoreArms()
        {
            Disarmed = false;
            var player = Object.FindAnyObjectByType<PlayerMotor>();
            if (player == null)
                return;
            var implants = player.GetComponents<ImplantBase>();
            for (int i = 0; i < implants.Length; i++)
                implants[i].enabled = implants[i].Kind == LostKind;
            player.GetComponent<WeaponManager>()?.ShowCurrent();
        }

        void Boot()
        {
            if (player == null)
            {
                Playing = false;
                Destroy(gameObject);
                return;
            }
            RememberImplant();
            StripArms();
            player.SetLocked(true);
            player.Halt();
            PlayerInputHandler.MenuOpen = true;
            player.GetComponent<PlayerResources>()?.SetMenuLock(true);
            eyes = player.GetComponentInChildren<PlayerCamera>();
            eyes?.Shake(0.8f, 0.22f);
            if (boss != null)
            {
                Vector3 hand = boss.transform.position + Vector3.up * 2f;
                player.PullTo(hand, 0.45f);
            }
            veil = Veil();
            Crackle();
            Blood();
        }

        void Update()
        {
            age += Time.deltaTime;
            if (!hid && age >= 0.65f)
            {
                hid = true;
                eyes?.SetPitch(42f);
                stumpL = Stump(-0.22f);
                stumpR = Stump(0.22f);
                var hud = Object.FindAnyObjectByType<HUDController>();
                hud?.ShowBanner("РУКИ");
            }
            if (veil != null)
            {
                float darkness = 0f;
                if (age > 0.9f && age < 1.5f)
                    darkness = Mathf.InverseLerp(0.9f, 1.35f, age);
                else if (age >= 1.5f)
                    darkness = 1f - Mathf.InverseLerp(1.5f, 2.05f, age);
                veil.color = new Color(0.12f, 0f, 0f, Mathf.Clamp01(darkness));
            }
            if (age < 2.15f)
                return;
            Finish();
        }

        void Finish()
        {
            if (stumpL != null)
                Destroy(stumpL.gameObject);
            if (stumpR != null)
                Destroy(stumpR.gameObject);
            if (veil != null)
                Destroy(veil.transform.root.gameObject);
            eyes?.SetPitch(0f);
            if (player != null)
            {
                player.SetLocked(false);
                player.GetComponent<PlayerResources>()?.SetMenuLock(false);
            }
            PlayerInputHandler.MenuOpen = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Disarmed = true;
            Playing = false;
            var hud = Object.FindAnyObjectByType<HUDController>();
            hud?.ShowBanner("БЕЗ РУК");
            if (player != null && player.GetComponent<BodyMelee>() == null)
                player.gameObject.AddComponent<BodyMelee>();
            Destroy(gameObject);
        }

        void RememberImplant()
        {
            if (PlayerPrefs.HasKey(ImplantSelector.PrefKey))
                LostKind = (ImplantKind)Mathf.Clamp(PlayerPrefs.GetInt(ImplantSelector.PrefKey), 0, 2);
            if (player == null)
                return;
            var implants = player.GetComponents<ImplantBase>();
            for (int i = 0; i < implants.Length; i++)
            {
                if (implants[i] != null && implants[i].enabled)
                    LostKind = implants[i].Kind;
            }
        }

        void StripArms()
        {
            if (player == null)
                return;
            var implants = player.GetComponents<ImplantBase>();
            for (int i = 0; i < implants.Length; i++)
            {
                if (implants[i] != null)
                    implants[i].enabled = false;
            }
            player.GetComponent<WeaponManager>()?.ShowCurrent();
            var view = player.GetComponentInChildren<WeaponView>();
            view?.SetShown(false);
        }

        Transform Stump(float x)
        {
            var cam = eyes != null ? eyes.transform : null;
            if (cam == null)
                return null;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Stump";
            go.transform.SetParent(cam, false);
            go.transform.localPosition = new Vector3(x, -0.22f, 0.55f);
            go.transform.localRotation = Quaternion.Euler(80f, 0f, 0f);
            go.transform.localScale = new Vector3(0.08f, 0.12f, 0.08f);
            var col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            EnemyBase.Paint(go, new Color(0.55f, 0.12f, 0.1f), false);
            return go.transform;
        }

        UnityEngine.UI.Image Veil()
        {
            var canvas = StationWidgets.Canvas("RipVeil");
            canvas.GetComponent<Canvas>().sortingOrder = 40;
            var go = new GameObject("Dim", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var image = go.AddComponent<UnityEngine.UI.Image>();
            image.sprite = PrototypeAssets.White;
            image.color = new Color(0.12f, 0f, 0f, 0f);
            image.raycastTarget = false;
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return image;
        }

        void Blood()
        {
            if (player == null)
                return;
            var go = new GameObject("RipBlood");
            go.transform.position = player.transform.position + Vector3.up * 1.3f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.45f;
            main.startSpeed = 3.5f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.7f, 0.05f, 0.05f);
            ps.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);
            ps.Emit(48);
            Destroy(go, 1.2f);
        }

        void Crackle()
        {
            if (player == null)
                return;
            const int rate = 8000;
            var clip = AudioClip.Create("RipStub", rate, 1, rate, false);
            var data = new float[rate];
            for (int i = 0; i < data.Length; i++)
            {
                float fade = 1f - i / (float)data.Length;
                data[i] = (Mathf.Sin(i * 0.37f) * 0.5f + (i % 17) / 34f - 0.25f) * fade;
            }
            clip.SetData(data, 0);
            AudioSource.PlayClipAtPoint(clip, player.transform.position, 0.7f);
        }
    }

    public class BodyMelee : MonoBehaviour
    {
        public float range = 2.6f;
        public float damage = 18f;
        public float cooldown = 0.45f;

        PlayerInputHandler input;
        PlayerMotor motor;
        float gap;
        bool shoved;

        void Awake()
        {
            input = GetComponent<PlayerInputHandler>();
            motor = GetComponent<PlayerMotor>();
        }

        void Update()
        {
            if (!ArmRipSequence.Disarmed || ArmRipSequence.Playing)
                return;
            float dt = Time.deltaTime;
            if (gap > 0f)
                gap -= dt;
            bool dashing = motor != null && motor.IsDashing;
            if (!dashing)
                shoved = false;
            if (input != null && input.FirePressed && gap <= 0f)
            {
                gap = cooldown;
                Kick();
            }
            if (dashing && !shoved)
                shoved = Shove();
        }

        void Kick()
        {
            var enemy = Nearest();
            if (enemy == null)
                return;
            float amount = damage;
            if (enemy is BossExecutioner executioner && executioner.FromBehind(transform.position))
                amount *= 1.5f;
            enemy.TakeDamage(amount);
            DamagePopup.Spawn(enemy.transform.position + Vector3.up * 2f, amount);
        }

        bool Shove()
        {
            var enemy = Nearest();
            if (enemy is not BossExecutioner executioner)
                return false;
            Vector3 dir = transform.forward;
            var cam = GetComponentInChildren<Camera>();
            if (cam != null)
                dir = cam.transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f)
                dir = transform.forward;
            executioner.Shove(dir.normalized * 16f);
            executioner.TakeDamage(12f);
            return true;
        }

        EnemyBase Nearest()
        {
            EnemyBase best = null;
            float bestDist = range;
            var found = FindObjectsByType<EnemyBase>(FindObjectsInactive.Exclude);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] == null || !found[i].IsAlive)
                    continue;
                float dist = Vector3.Distance(transform.position, found[i].transform.position);
                if (dist > bestDist)
                    continue;
                bestDist = dist;
                best = found[i];
            }
            return best;
        }
    }
}
