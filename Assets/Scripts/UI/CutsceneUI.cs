using UnityEngine;

namespace Steamblood
{
    public class CutsceneUI : MonoBehaviour
    {
        public static bool Visible => CutsceneManager.IsOpen;
        public static string Speaker => CutsceneManager.CurrentSpeaker;
        public static string Text => CutsceneManager.CurrentText;
    }
}
