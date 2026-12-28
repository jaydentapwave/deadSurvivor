using System;

namespace WindStudy
{
    public sealed class CloverWardrobe
    {
        public const string DefaultLook = "0000111122223333";
        public const string Preference = "WindStudy.Clover.Parts.v1";
        public string Saved { get; private set; }
        public string Draft { get; private set; }

        public CloverWardrobe(string saved)
        {
            Saved = Draft = Valid(saved) ? saved : DefaultLook;
        }

        private static bool Valid(string value)
        {
            if (value == null || value.Length != 16)
            {
                return false;
            }
            foreach (var digit in value)
            {
                if (digit < '0' || digit > '3')
                {
                    return false;
                }
            }
            return true;
        }

        private static int Index(int hero, int slot)
        {
            if ((uint)hero >= 4 || (uint)slot >= 4)
            {
                throw new ArgumentOutOfRangeException();
            }
            return hero * 4 + slot;
        }

        public int Get(int hero, int slot) => Draft[Index(hero, slot)] - '0';

        public void Cycle(int hero, int slot, int direction)
        {
            int index = Index(hero, slot);
            var data = Draft.ToCharArray();
            data[index] = (char)('0' + ((Get(hero, slot) + direction) & 3));
            Draft = new string(data);
        }

        public void ResetHero(int hero)
        {
            int start = Index(hero, 0);
            Draft = Draft.Remove(start, 4).Insert(start, DefaultLook.Substring(start, 4));
        }

        public void Cancel() => Draft = Saved;
        public void Apply() => Saved = Draft;
    }
}
