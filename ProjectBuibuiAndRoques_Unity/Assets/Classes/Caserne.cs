namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Caserne de pompiers : tant qu'elle est reliée à la route, un incendie est contenu
    /// (dégâts réduits, pas de moral en berne). Une seule par ville.
    /// </summary>
    class Caserne : Tertiaire
    {
        public Caserne(int coutMensuel, string nom, int prix, int taille, int niveau) : base(0.8f, 0.9f, coutMensuel, nom, prix, taille, niveau)
        {
        }
    }
}
