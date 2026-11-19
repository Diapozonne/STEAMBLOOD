using UnityEngine;

namespace Steamblood
{
    public class BossArenaAlmight : BossArena
    {
        protected override int PointsFor(EnemyBase enemy)
        {
            return 30;
        }
    }
}
