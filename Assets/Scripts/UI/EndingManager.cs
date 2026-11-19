using UnityEngine;

namespace Steamblood
{
    public static class EndingManager
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ResetRun()
        {
            Chosen = false;
            Repaired = false;
            Title = "";
            Line = "";
        }

        public static bool Chosen { get; private set; }
        public static bool Repaired { get; private set; }
        public static string Title { get; private set; } = "";
        public static string Line { get; private set; } = "";

        public static string GoodLine(ImplantKind kind)
        {
            if (kind == ImplantKind.Rockets)
                return "Военный переворот. Порядок ценой свободы.";
            if (kind == ImplantKind.Blades)
                return "Хамер становится новым Алмайтом. Власть через отчуждение.";
            return "Революция. Рабочие поднимаются. Алмайт падает.";
        }

        public static string GoodTitle(ImplantKind kind)
        {
            if (kind == ImplantKind.Rockets)
                return "КОНЕЦ. ПЕРЕВОРОТ";
            if (kind == ImplantKind.Blades)
                return "КОНЕЦ. НОВЫЙ АЛМАЙТ";
            return "КОНЕЦ. РЕВОЛЮЦИЯ";
        }

        public const string BadLine = "Тело не простило. Импланты подстроились под другого. Ты — нет.";
        public const string BadTitle = "КОНЕЦ. ПЛОХАЯ КОНЦОВКА.";

        public static void Play(bool repair)
        {
            if (Chosen)
                return;
            Chosen = true;
            Repaired = repair;
            if (repair)
            {
                ArmRipSequence.RestoreArms();
                Line = GoodLine(ArmRipSequence.LostKind);
                Title = GoodTitle(ArmRipSequence.LostKind);
                return;
            }

            int next = ((int)ArmRipSequence.LostKind + 1) % 3;
            PlayerPrefs.SetInt(ImplantSelector.PrefKey, next);
            PlayerPrefs.Save();
            Line = BadLine;
            Title = BadTitle;
            var player = Object.FindAnyObjectByType<PlayerMotor>();
            if (player == null)
                return;
            var go = new GameObject("RejectSparks");
            go.transform.position = player.transform.position + Vector3.up * 1.4f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.7f;
            main.startSpeed = 1.4f;
            main.startSize = 0.1f;
            main.startColor = new Color(1f, 0.75f, 0.3f);
            var emission = ps.emission;
            emission.rateOverTime = 24f;
            ps.GetComponent<ParticleSystemRenderer>().material = PrototypeAssets.Particles(Color.white);
            ps.Play();
        }
    }
}
