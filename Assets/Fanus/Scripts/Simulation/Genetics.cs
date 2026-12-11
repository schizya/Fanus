namespace Fanus.Simulation
{
    public enum Rarity
    {
        Yaygin = 0,
        Siradisi = 1,
        Nadir = 2,
        Efsanevi = 3,
    }

    public static class Genetics
    {
        /// <summary>The color the fish shows, from its two alleles.</summary>
        public static ColorAllele Phenotype(ColorAllele a, ColorAllele b)
        {
            bool aRecessive = IsRecessive(a);
            bool bRecessive = IsRecessive(b);
            if (aRecessive && bRecessive)
            {
                // Two copies of the same recessive color show it; two different ones show wild gray.
                return a == b ? a : ColorAllele.Gri;
            }
            if (aRecessive) return b;
            if (bRecessive) return a;
            return a < b ? a : b;
        }

        public static ColorAllele Phenotype(FishState fish)
        {
            return Phenotype(fish.colorA, fish.colorB);
        }

        public static bool IsRecessive(ColorAllele allele)
        {
            return allele == ColorAllele.Altin || allele == ColorAllele.Albino;
        }

        public static Rarity RarityOf(ColorAllele shown)
        {
            switch (shown)
            {
                case ColorAllele.Gri: return Rarity.Yaygin;
                case ColorAllele.Turuncu: return Rarity.Yaygin;
                case ColorAllele.Mavi: return Rarity.Siradisi;
                case ColorAllele.Kirmizi: return Rarity.Siradisi;
                case ColorAllele.Altin: return Rarity.Nadir;
                default: return Rarity.Efsanevi;
            }
        }

        public static string DisplayName(ColorAllele allele)
        {
            switch (allele)
            {
                case ColorAllele.Gri: return "Gri";
                case ColorAllele.Turuncu: return "Turuncu";
                case ColorAllele.Mavi: return "Mavi";
                case ColorAllele.Kirmizi: return "Kırmızı";
                case ColorAllele.Altin: return "Altın";
                default: return "Albino";
            }
        }

        /// <summary>One allele from each parent, with a small chance of a mutation.</summary>
        public static void Inherit(TankState tank, FishState mother, FishState father, FishState child)
        {
            child.colorA = PickAllele(tank, mother);
            child.colorB = father != null ? PickAllele(tank, father) : PickAllele(tank, mother);

            if (DeterministicRandom.NextDouble(tank) < GuppyRules.MutationChance)
            {
                // Mutations favour the recessive rare colors.
                bool albino = DeterministicRandom.NextDouble(tank) < 0.25;
                ColorAllele mutated = albino ? ColorAllele.Albino : ColorAllele.Altin;
                if (DeterministicRandom.NextDouble(tank) < 0.5) child.colorA = mutated;
                else child.colorB = mutated;
            }
        }

        static ColorAllele PickAllele(TankState tank, FishState parent)
        {
            return DeterministicRandom.NextDouble(tank) < 0.5 ? parent.colorA : parent.colorB;
        }
    }
}
