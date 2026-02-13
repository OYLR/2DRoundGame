using System;

namespace GameLogic.Character
{
    [Serializable]
    public struct CharacterStats
    {
        public int HpMax;
        public int MpMax;
        public int StaminaMax;

        public int PhysicalAttack;
        public int MagicAttack;
        public int PhysicalDefense;
        public int MagicDefense;

        public int Move;
        public int ActionPoints;
        public int Dexterity;

        public static CharacterStats Zero => new CharacterStats();

        public static CharacterStats operator +(CharacterStats a, CharacterStats b)
        {
            return new CharacterStats
            {
                HpMax = a.HpMax + b.HpMax,
                MpMax = a.MpMax + b.MpMax,
                StaminaMax = a.StaminaMax + b.StaminaMax,
                PhysicalAttack = a.PhysicalAttack + b.PhysicalAttack,
                MagicAttack = a.MagicAttack + b.MagicAttack,
                PhysicalDefense = a.PhysicalDefense + b.PhysicalDefense,
                MagicDefense = a.MagicDefense + b.MagicDefense,
                Move = a.Move + b.Move,
                ActionPoints = a.ActionPoints + b.ActionPoints,
                Dexterity = a.Dexterity + b.Dexterity,
            };
        }

        public static CharacterStats operator -(CharacterStats a, CharacterStats b)
        {
            return new CharacterStats
            {
                HpMax = a.HpMax - b.HpMax,
                MpMax = a.MpMax - b.MpMax,
                StaminaMax = a.StaminaMax - b.StaminaMax,
                PhysicalAttack = a.PhysicalAttack - b.PhysicalAttack,
                MagicAttack = a.MagicAttack - b.MagicAttack,
                PhysicalDefense = a.PhysicalDefense - b.PhysicalDefense,
                MagicDefense = a.MagicDefense - b.MagicDefense,
                Move = a.Move - b.Move,
                ActionPoints = a.ActionPoints - b.ActionPoints,
                Dexterity = a.Dexterity - b.Dexterity,
            };
        }
    }
}
