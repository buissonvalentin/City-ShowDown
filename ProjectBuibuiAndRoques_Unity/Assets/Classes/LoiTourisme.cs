namespace ProjectRoquesAndBuiBui
{
    /// <summary>Multiplie l'attractivité de la ville.</summary>
    class LoiTourisme : Loi
    {
        public LoiTourisme(float coef) : base(coef) { }
        public override string Decrire(bool effetPositif) { return Pourcentage("attractivité"); }
    }
}
