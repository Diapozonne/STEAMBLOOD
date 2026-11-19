using UnityEngine;

namespace Steamblood
{
    public class ActTransition : MonoBehaviour
    {
        public const string Pref = "sb.act";
        public int act = 2;
        bool played;

        public static int Current => Mathf.Max(1, PlayerPrefs.GetInt(Pref, 1));

        void OnTriggerEnter(Collider other)
        {
            if (played || other.GetComponentInParent<PlayerMotor>() == null)
                return;
            if (Current >= act)
                return;
            played = true;
            PlayerPrefs.SetInt(Pref, act);
            PlayerPrefs.Save();
            var player = other.GetComponentInParent<PlayerMotor>();
            Present(act);
            if (player != null)
                Checkpoint.Save(player);
        }

        public static void Present(int nextAct)
        {
            string title = nextAct <= 2 ? "АКТ 2" : "АКТ 3";
            string text = nextAct <= 2
                ? "Трущобы и заводы. Память начинает возвращаться."
                : "Крепость. Палач. Алмайт.";
            Color plate = nextAct <= 2
                ? new Color(0.35f, 0.18f, 0.1f)
                : new Color(0.12f, 0.14f, 0.2f);
            CutsceneManager.Play(CutsceneManager.Line(title, text), null, title, plate, true);
        }
    }
}
