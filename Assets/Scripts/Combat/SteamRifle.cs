using UnityEngine;

namespace Steamblood
{
    public class SteamRifle : WeaponBase
    {
        public int ammoBalloons = 10;
        int magsInBalloon;
        float heat;
        float lockout;
        ParticleSystem steam;

        public int Balloons => ammoBalloons;

        public void AddBalloon(int count = 1)
        {
            ammoBalloons = Mathf.Max(0, ammoBalloons + count);
        }

        public void SetBalloons(int count)
        {
            ammoBalloons = Mathf.Max(0, count);
        }
        public override float Heat01 => Mathf.Clamp01(heat / 100f);
        public override bool ShowHeat => heat > 0.5f || lockout > 0f;
        public bool Overheated => lockout > 0f;

        public static WeaponData CreateData()
        {
            var data = ScriptableObject.CreateInstance<WeaponData>();
            data.weaponName = "Паровой автомат";
            data.damage = 8f;
            data.fireRate = 0.1f;
            data.ammoMax = 30;
            data.ammoCurrent = 30;
            data.ammoReserve = 0;
            data.reloadTime = 1.6f;
            data.range = 80f;
            data.resourceType = WeaponResource.Water;
            data.resourceCostPerShot = 0f;
            data.automatic = true;
            data.isHitscan = true;
            return data;
        }

        protected override void Awake()
        {
            if (data == null)
                data = CreateData();
            base.Awake();
            var go = new GameObject("RifleSteam");
            go.transform.SetParent(transform, false);
            steam = go.AddComponent<ParticleSystem>();
            var main = steam.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.6f;
            main.startSpeed = 0.8f;
            main.startSize = 0.12f;
            main.startColor = new Color(0.85f, 0.85f, 0.85f, 0.45f);
            var emission = steam.emission;
            emission.rateOverTime = 0f;
            steam.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);
            steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        protected override void Update()
        {
            base.Update();
            if (lockout > 0f)
            {
                lockout -= Time.deltaTime;
                heat = Mathf.Max(0f, heat - 50f * Time.deltaTime);
                if (steam != null && !steam.isPlaying)
                    steam.Play();
            }
            else
            {
                heat = Mathf.Max(0f, heat - 6f * Time.deltaTime);
                if (steam != null && steam.isPlaying && heat <= 0.5f)
                    steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        public override bool CanFire()
        {
            return lockout <= 0f && base.CanFire();
        }

        public override void Fire()
        {
            if (!CanFire())
                return;
            base.Fire();
            heat = Mathf.Min(100f, heat + 4.2f);
            if (heat >= 100f)
            {
                heat = 100f;
                lockout = 1.1f;
                GearPose.Play(this, "Overheat", 0.8f);
                AudioManager.Cue(a => a.Overheat);
                FeelVfx.Steam(transform.position + Vector3.up * 1.2f);
                if (steam != null)
                {
                    var emission = steam.emission;
                    emission.rateOverTime = 40f;
                    steam.Play();
                }
            }
        }

        protected override bool CanReload() => ammoBalloons > 0 || magsInBalloon > 0;

        protected override void FinishReload()
        {
            if (magsInBalloon <= 0)
            {
                if (ammoBalloons <= 0)
                    return;
                ammoBalloons--;
                magsInBalloon = Random.Range(5, 11);
            }

            ammo = data.ammoMax;
            magsInBalloon--;
        }
    }
}
