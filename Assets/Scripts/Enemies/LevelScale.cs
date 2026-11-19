using UnityEngine;

namespace Steamblood
{
    public static class LevelScale
    {
        public static int For(string scene)
        {
            if (scene == "Level_3_Fortress")
                return 3;
            if (scene == "Level_2_Slums")
                return 2;
            return 1;
        }

        public static float HealthMul(string scene)
        {
            int level = For(scene);
            return level <= 1 ? 1f : 1f + 0.1f * (level - 1);
        }

        public static float DamageMul(string scene)
        {
            int level = For(scene);
            return level <= 1 ? 1f : 1f + 0.05f * (level - 1);
        }
    }
}
