using UnityEngine;

namespace TaninSokuJigoku
{
    /// <summary>
    /// All 18 editable fields in original HTML v7.4 F3 / NEXT RUN.
    /// Runtime-only for the Unity prototype, identical default values and
    /// clamping. Hard enemy count is always 36 and is read-only in the panel.
    /// </summary>
    public sealed class HellTuneSettings
    {
        public float EasyHp=440f, NormalHp=400f, HardHp=300f;
        public float MoveSpeed=3.8f, MouseSensitivity=1f;
        public float RevolverDamage=44f, RevolverSpreadStart=8f;
        public float RevolverSpreadPerUnit=.10f, RevolverMaxSpreadDeg=2.4f;
        public float ShotgunDamage=16f;
        public int ShotgunCapacity=3, EnemyCountEasy=30, EnemyCountNormal=36;
        public int MaxActiveEnemies = 10;
        public int EnemyCountHard => 36;
        public float EnemySpeedMul=1f, EnemyDamageMul=1f;
        public float RegenDelay=18f, RegenRate=.04f;
        public int MapSize=50;

        public HellTuneSettings Copy() => (HellTuneSettings)MemberwiseClone();

        public void Clamp()
        {
            EasyHp=Mathf.Clamp(EasyHp,50f,1000f);
            NormalHp=Mathf.Clamp(NormalHp,50f,1000f);
            HardHp=Mathf.Clamp(HardHp,50f,1000f);
            MoveSpeed=Mathf.Clamp(MoveSpeed,1f,10f);
            MouseSensitivity=Mathf.Clamp(MouseSensitivity,.2f,3f);
            RevolverDamage=Mathf.Clamp(RevolverDamage,1f,300f);
            RevolverSpreadStart=Mathf.Clamp(RevolverSpreadStart,0f,40f);
            RevolverSpreadPerUnit=Mathf.Clamp(RevolverSpreadPerUnit,0f,.5f);
            RevolverMaxSpreadDeg=Mathf.Clamp(RevolverMaxSpreadDeg,0f,12f);
            ShotgunDamage=Mathf.Clamp(ShotgunDamage,1f,100f);
            ShotgunCapacity=Mathf.Clamp(ShotgunCapacity,1,8);
            MaxActiveEnemies=Mathf.Clamp(MaxActiveEnemies,6,20);
            EnemyCountEasy=Mathf.Clamp(EnemyCountEasy,4,80);
            EnemyCountNormal=Mathf.Clamp(EnemyCountNormal,4,80);
            EnemySpeedMul=Mathf.Clamp(EnemySpeedMul,.3f,3f);
            EnemyDamageMul=Mathf.Clamp(EnemyDamageMul,.2f,4f);
            RegenDelay=Mathf.Clamp(RegenDelay,0f,120f);
            RegenRate=Mathf.Clamp(RegenRate,0f,.3f);
            MapSize=Mathf.Clamp(MapSize,36,72);
        }
    }

    public static class HellTuning
    {
        public static HellTuneSettings Current { get; private set; } =
            new HellTuneSettings();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Current=new HellTuneSettings();
        }

        public static HellRunProfile TuneProfile(HellRunProfile original)
        {
            HellTuneSettings t=Current;
            original.PlayerHp=original.Difficulty==HellRunDifficulty.Hard ? t.HardHp :
                original.Difficulty==HellRunDifficulty.Normal ? t.NormalHp : t.EasyHp;
            original.Count=original.Difficulty==HellRunDifficulty.Hard ? 36 :
                original.Difficulty==HellRunDifficulty.Normal ? t.EnemyCountNormal :
                t.EnemyCountEasy;
            original.Speed*=t.EnemySpeedMul;
            original.Damage*=t.EnemyDamageMul;
            // Original HTML prof(): F3 regeneration affects Easy only.
            if(original.Difficulty==HellRunDifficulty.Easy)
            {
                original.RegenDelay=t.RegenDelay;
                original.RegenRate=t.RegenRate;
            }
            return original;
        }

        public static void Apply(HellTuneSettings next)
        {
            if(next==null)return;
            HellTuneSettings copy=next.Copy();
            copy.Clamp();
            Current=copy;
        }
    }
}
