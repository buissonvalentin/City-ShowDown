namespace ProjectRoquesAndBuiBui
{
    /// <summary>Multiplie le niveau de culture de la ville.</summary>
    class LoiCulturel : Loi
    {
        public LoiCulturel(float coef) : base(coef) { }
        public override string Decrire(bool effetPositif) { return Pourcentage("culture"); }
    }
}
