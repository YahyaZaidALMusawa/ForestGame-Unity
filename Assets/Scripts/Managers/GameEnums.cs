using System;

namespace ForestGame.Managers
{
    public enum AidItemType
    {
        Apple = 0,
        Shield = 1,
        StrengthPotion = 2,
        SmokeBomb = 3,
        FlightTool = 4
    }

    public enum WeaponType
    {
        Sword = 0,
        Whip = 1,
        EnemyMelee = 2,
        EnemyProjectile = 3,
        BossShockwave = 4
    }

    public enum EnemyAIState
    {
        Idle = 0,
        Chase = 1,
        Windup = 2,
        Attack = 3,
        Recover = 4,
        Confused = 5,
        Dead = 6
    }

    public enum BossArchetype
    {
        Stage1Guardian = 0,
        Stage2IronBrute = 1,
        Stage3ShadowStalker = 2,
        Stage4FinalOverlord = 3
    }

    public enum GamePhase
    {
        MainMenu = 0,
        Playing = 1,
        AerialTransition = 2,
        GameOver = 3,
        Victory = 4
    }
}
