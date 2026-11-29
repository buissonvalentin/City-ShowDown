namespace ProjectRoquesAndBuiBui
{
    /// <summary>Multiplie le bonheur de toute la population.</summary>
    class LoiSociale : Loi
    {
        public LoiSociale(float coef) : base(coef) { }
        public override string Decrire(bool effetPositif) { return Pourcentage("bonheur"); }
    }
}
