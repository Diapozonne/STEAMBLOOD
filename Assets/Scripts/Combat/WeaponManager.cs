using UnityEngine;

namespace Steamblood
{
    [DefaultExecutionOrder(40)]
    public class WeaponManager : MonoBehaviour
    {
        public WeaponBase[] slots = new WeaponBase[5];
        public int Index { get; private set; }

        readonly bool[] owned = new bool[5];
        PlayerInputHandler input;
        WeaponView view;
        float scrollCarry;

        public bool Owns(int index) => index >= 0 && index < owned.Length && owned[index];

        public int OwnedMask()
        {
            int mask = 0;
            for (int i = 0; i < 3; i++)
            {
                if (owned[i])
                    mask |= 1 << i;
            }
            if (owned.Length > 4 && owned[4])
                mask |= 1 << 3;
            return mask;
        }

        static int MaskFromProgress(float z)
        {
            int mask = 0;
            if (z > -14f)
                mask |= 1;
            if (z > 36f)
                mask |= 2;
            if (z > 194f)
                mask |= 4;
            return mask;
        }

        public void ApplyMask(int mask)
        {
            for (int i = 0; i < 3 && i < slots.Length; i++)
            {
                owned[i] = (mask & (1 << i)) != 0;
                if (slots[i] != null && i != Index)
                    slots[i].gameObject.SetActive(false);
            }
            owned[3] = true;
            if (owned.Length > 4)
                owned[4] = (mask & (1 << 3)) != 0;
        }

        public bool Grant(int index)
        {
            if (slots == null || index < 0 || index == 3 || index >= slots.Length || slots[index] == null)
                return false;
            bool fresh = !owned[index];
            owned[index] = true;
            if (fresh && index == 0)
                slots[0].SetAmmo(8, 36);
            Equip(index);
            return fresh;
        }

        public WeaponBase Current => slots != null && Index >= 0 && Index < slots.Length ? slots[Index] : null;

        void Awake()
        {
            BlockoutVisual.AttachPlayer(transform);
            input = GetComponent<PlayerInputHandler>();
            var stub = GetComponent<WeaponStub>();
            if (stub != null)
                stub.enabled = false;
            if (slots == null || slots.Length != 5 || slots[0] == null)
                BuildDefaultLoadout();
            if (GetComponent<PlayerMelee>() == null)
                gameObject.AddComponent<PlayerMelee>();
            owned[3] = true;
            if (PlayerPrefs.HasKey("sb.guns"))
                ApplyMask(PlayerPrefs.GetInt("sb.guns"));
            else if (Checkpoint.Has)
                ApplyMask(MaskFromProgress(PlayerPrefs.GetFloat("sb.z")));
            else
                ApplyMask(0);
            Equip(owned[0] ? 0 : 3);
            var cam = GetComponentInChildren<Camera>();
            if (cam != null)
            {
                view = cam.GetComponent<WeaponView>();
                if (view == null)
                    view = cam.gameObject.AddComponent<WeaponView>();
                view.Show(Index);
            }
        }

        void Update()
        {
            if (input == null || FlashbackManager.Cutscene)
                return;
            if (ArmRipSequence.Disarmed || ArmRipSequence.Playing)
            {
                view?.SetShown(false);
                return;
            }

            for (int i = 0; i < 4; i++)
            {
                if (input.WeaponSlotPressed(i))
                    Equip(i);
            }
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
                Equip(4);

            float scroll = input.WeaponScroll;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                scrollCarry += scroll;
                if (Mathf.Abs(scrollCarry) >= 0.5f)
                {
                    int step = scrollCarry > 0f ? -1 : 1;
                    scrollCarry = 0f;
                    Equip(NextOwned(step));
                }
            }

            var gun = Current;
            if (gun == null)
                return;
            if (input.ReloadPressed)
                gun.Reload();
            var implant = ImplantBase.Current(this);
            if (input.AltFirePressed && (implant == null || !implant.BlockedAlt))
                gun.AltFire();
            if (implant != null && implant.BlockedFire)
                return;
            if (gun.Automatic)
            {
                if (input.FireHeld)
                    gun.Fire();
            }
            else if (input.FirePressed)
                gun.Fire();
        }

        public void Equip(int index)
        {
            index = Mathf.Clamp(index, 0, slots != null ? slots.Length - 1 : 0);
            if (!Owns(index))
                return;
            Index = index;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                    slots[i].gameObject.SetActive(i == Index);
            }
            view?.Show(Index);
        }

        int NextOwned(int step)
        {
            int next = Index;
            int count = slots != null ? slots.Length : 4;
            for (int n = 0; n < count; n++)
            {
                next = (next + step + count) % count;
                if (Owns(next))
                    return next;
            }
            return Index;
        }

        public void ShowCurrent()
        {
            view?.Show(Index);
        }

        public void AddReserve(int amount)
        {
            Current?.AddReserve(amount);
        }

        void BuildDefaultLoadout()
        {
            slots = new WeaponBase[5];
            slots[0] = Create<Pistol>("Pistol");
            slots[1] = Create<SteamRifle>("SteamRifle");
            slots[2] = Create<ShotgunRailgun>("Shotgun");
            slots[3] = Create<EmptyHolster>("Empty");
            slots[4] = Create<RocketLauncher>("RocketLauncher");
        }

        T Create<T>(string objectName) where T : WeaponBase
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }

    public class EmptyHolster : WeaponBase
    {
        protected override void Awake()
        {
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<WeaponData>();
                data.weaponName = "Пусто";
                data.ammoMax = 0;
                data.ammoCurrent = 0;
            }
            base.Awake();
        }

        public override bool CanFire() => false;
    }

    public class WeaponView : MonoBehaviour
    {
        Transform model;
        ParticleSystem flash;
        int shownIndex = -1;
        Vector3 modelRest;
        Quaternion modelRestRot;
        float kick;
        float reloadTilt;
        static readonly Color[] colors =
        {
            new Color(0.72f, 0.55f, 0.28f),
            new Color(0.55f, 0.32f, 0.16f),
            new Color(0.25f, 0.55f, 0.62f),
            new Color(0.2f, 0.2f, 0.2f, 0f)
        };

        public void Show(int index)
        {
            EnsureFlash();
            if (shownIndex == index && model != null)
                return;
            shownIndex = index;

            if (flash != null)
                flash.transform.SetParent(transform, false);
            if (model != null)
                Destroy(model.gameObject);
            model = null;

            if (index < 0 || index == 3 || index > 4)
                return;

            string prefabName = index switch
            {
                0 => "Weapon_Pistol",
                1 => "Weapon_SteamRifle",
                4 => "Weapon_RocketLauncher",
                _ => "Weapon_Shotgun"
            };
            var prefab = BlockoutVisual.Load(prefabName);
            if (prefab == null)
            {
                FallbackCube(index);
                return;
            }

            var go = Instantiate(prefab, transform, false);
            go.name = "WeaponModel";
            model = go.transform;
            modelRest = model.localPosition;
            modelRestRot = model.localRotation;
            SeatInHand(index);
            kick = 0f;
            var muzzle = FindChild(go.transform, "Muzzle");
            if (flash != null)
            {
                flash.transform.SetParent(muzzle != null ? muzzle : model, false);
                flash.transform.localPosition = Vector3.zero;
                flash.transform.localRotation = Quaternion.identity;
            }
        }

        void SeatInHand(int index)
        {
            if (model == null)
                return;
            var cols = model.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null)
                    cols[i].enabled = false;
            }
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = 0;

            // Импортированный корень уже стоит −90° по X: ствол смотрит вперёд.
            // Крутить его по габаритам нельзя — оружие ложится плашмя.
            if (!Measure(out Vector3 min, out Vector3 max))
                return;

            Vector3 size = max - min;
            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            float target = index switch
            {
                0 => 1.05f,
                1 => 1.45f,
                4 => 1.35f,
                _ => 1.15f
            };
            if (longest > 0.02f && Mathf.Abs(longest - target) > 0.05f)
            {
                float mul = target / longest;
                Vector3 pivot = (min + max) * 0.5f;
                model.localScale *= mul;
                model.localPosition = pivot + (model.localPosition - pivot) * mul;
                if (!Measure(out min, out max))
                    return;
            }

            Vector3 grip = index switch
            {
                0 => new Vector3(0.18f, -0.26f, 0.32f),
                1 => new Vector3(0.14f, -0.22f, 0.26f),
                4 => new Vector3(0.12f, -0.24f, 0.24f),
                _ => new Vector3(0.16f, -0.22f, 0.28f)
            };
            Vector3 center = (min + max) * 0.5f;
            model.localPosition += new Vector3(grip.x - center.x, grip.y - center.y, grip.z - min.z);
            // Без крена и рыскания: ствол по оси камеры, рукоять вертикально вниз.
            model.localRotation = modelRestRot;
            modelRest = model.localPosition;
            modelRestRot = model.localRotation;
        }

        bool Measure(out Vector3 min, out Vector3 max)
        {
            min = Vector3.zero;
            max = Vector3.zero;
            bool any = false;
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Bounds bounds = renderers[i].bounds;
                Vector3 c = bounds.center;
                Vector3 e = bounds.extents;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 world = c + new Vector3(
                        (corner & 1) == 0 ? -e.x : e.x,
                        (corner & 2) == 0 ? -e.y : e.y,
                        (corner & 4) == 0 ? -e.z : e.z);
                    Vector3 local = transform.InverseTransformPoint(world);
                    if (!any)
                    {
                        min = max = local;
                        any = true;
                    }
                    else
                    {
                        min = Vector3.Min(min, local);
                        max = Vector3.Max(max, local);
                    }
                }
            }
            return any;
        }

        void EnsureFlash()
        {
            if (flash != null)
                return;
            var fx = new GameObject("MuzzleFlash");
            fx.transform.SetParent(transform, false);
            flash = fx.AddComponent<ParticleSystem>();
            var main = flash.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.05f;
            main.startSpeed = 0.2f;
            main.startSize = 0.08f;
            main.startColor = new Color(1f, 0.8f, 0.4f);
            flash.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);
        }

        void FallbackCube(int index)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "WeaponModel";
            var col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            go.transform.SetParent(transform, false);
            model = go.transform;
            model.localPosition = new Vector3(0.28f, -0.24f, 0.62f);
            model.localScale = index switch
            {
                0 => new Vector3(0.06f, 0.09f, 0.22f),
                1 => new Vector3(0.07f, 0.08f, 0.62f),
                4 => new Vector3(0.12f, 0.1f, 0.7f),
                _ => new Vector3(0.1f, 0.1f, 0.48f)
            };
            var renderer = model.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = PrototypeAssets.Unlit(colors[Mathf.Clamp(index, 0, 3)]);
            modelRest = model.localPosition;
            modelRestRot = model.localRotation;
        }

        static Transform FindChild(Transform root, string childName)
        {
            if (root.name == childName)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChild(root.GetChild(i), childName);
                if (found != null)
                    return found;
            }
            return null;
        }

        public void SetShown(bool shown)
        {
            if (model != null)
                model.gameObject.SetActive(shown);
        }

        void LateUpdate()
        {
            if (model == null)
                return;
            var gun = GetComponentInParent<WeaponManager>()?.Current;
            float reloadTarget = gun != null && gun.IsReloading ? 1f : 0f;
            reloadTilt = Mathf.MoveTowards(reloadTilt, reloadTarget, Time.deltaTime * 4.5f);
            kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 7f);
            var motor = GetComponentInParent<PlayerMotor>();
            float sway = 0f;
            float bob = 0f;
            if (motor != null && motor.PlanarSpeed > 0.4f)
            {
                float rate = motor.PlanarSpeed > 10f ? 12f : 7.5f;
                sway = Mathf.Sin(Time.time * rate);
                bob = Mathf.Abs(sway);
            }
            var pose = GetComponentInParent<GearPose>();
            float swing = pose != null ? pose.Swing : 0f;
            float pitch = -22f * kick - 34f * reloadTilt + sway * 1.4f;
            float yaw = sway * 2.2f;
            if (pose != null)
            {
                switch (pose.Clip)
                {
                    case "Fire":
                    case "Attack_Rocket":
                    case "Attack_Fist":
                        pitch -= 18f * swing;
                        break;
                    case "Reload":
                    case "SwitchChip":
                        pitch -= 28f * swing;
                        break;
                    case "Hook":
                        yaw += 24f * swing;
                        break;
                    case "Melee":
                    case "Attack_Blade":
                    case "Ultimate_Blade":
                        pitch -= 36f * swing;
                        break;
                    case "Ultimate_Fist":
                    case "Ultimate_Rocket":
                    case "Overheat":
                        pitch += 12f * swing;
                        break;
                }
            }
            model.localPosition = modelRest + new Vector3(sway * 0.012f, 0.03f * swing + bob * 0.012f - 0.05f * reloadTilt, -0.1f * kick - 0.06f * swing);
            model.localRotation = modelRestRot * Quaternion.Euler(pitch, yaw, 14f * reloadTilt - sway * 3f);
        }

        void OnEnable()
        {
            var manager = GetComponentInParent<WeaponManager>();
            if (manager == null)
                return;
            foreach (var slot in manager.slots)
            {
                if (slot == null)
                    continue;
                slot.OnFire -= Burst;
                slot.OnFire += Burst;
            }
        }

        void Burst()
        {
            kick = 1f;
            if (flash != null)
                flash.Emit(6);
        }
    }
}
