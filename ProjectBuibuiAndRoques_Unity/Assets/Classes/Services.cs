namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Hôpital : apporte quelques points de bonheur à tous, et pendant une canicule il prend en charge
    /// les plus fragiles, ce qui évite la baisse de moral. Un seul par ville.
    /// </summary>
    class Hopital : Tertiaire
    {
        public Hopital(int coutMensuel, string nom, int prix, int taille, int niveau) : base(0.9f, 0.9f, coutMensuel, nom, prix, taille, niveau) { }
    }

    /// <summary>
    /// Hôtel : un lieu touristique comme les autres, qui en plus fait profiter la ville des événements
    /// (un festival attire davantage, une visite officielle réussie rapporte plus).
    /// </summary>
    class Hotel : Tourisme
    {
        public Hotel(int impactTourisme, int coutMensuel, string nom, int prix, int taille, int niveau) : base(impactTourisme, coutMensuel, nom, prix, taille, niveau) { }
    }

    /// <summary>
    /// Station d'épuration : absorbe de la pollution (réglée au catalogue) et rend à la ville une part de l'eau consommée.
    /// </summary>
    class StationEpuration : Tertiaire
    {
        public StationEpuration(int coutMensuel, string nom, int prix, int taille, int niveau) : base(0.6f, 0.5f, coutMensuel, nom, prix, taille, niveau) { }
    }

    /// <summary>
    /// Marché couvert : un commerce de proximité, et un débouché pour les fermes, dont la nourriture
    /// se vend plus cher aux habitants tant qu'un marché est relié.
    /// </summary>
    class MarcheCouvert : Commercant
    {
        public MarcheCouvert(int aises, int moyens, int ouvriers, int coutMensuel, string nom, int prix, int taille, int niveau) : base(aises, moyens, ouvriers, coutMensuel, nom, prix, taille, niveau) { }
    }

    /// <summary>Gare routière : les cars retirent une part des véhicules de toutes les routes. Une seule par ville.</summary>
    class GareRoutiere : Tertiaire
    {
        public GareRoutiere(int coutMensuel, string nom, int prix, int taille, int niveau) : base(0.8f, 0.8f, coutMensuel, nom, prix, taille, niveau) { }
    }

    /// <summary>Ferme solaire : de l'électricité propre et régulière, qui ne dépend ni du vent ni du personnel.</summary>
    class FermeSolaire : CompagnieElectricite
    {
        public FermeSolaire(int productionMax, int aises, int moyens, int ouvriers, int coutMensuel, string nom, int prix, int taille, int niveau) : base(productionMax, aises, moyens, ouvriers, coutMensuel, nom, prix, taille, niveau) { }
    }

    /// <summary>Médiathèque : un lieu de culture, particulièrement apprécié de la classe moyenne.</summary>
    class Mediatheque : Culture
    {
        public Mediatheque(int niveauCulture, int coutMensuel, string nom, int prix, int taille, int niveau) : base(niveauCulture, coutMensuel, nom, prix, taille, niveau) { }
    }

    /// <summary>
    /// Gare ferroviaire : raccorde la ville à la voie ferrée qui longe le bord est de la carte. Chaque gare reliée
    /// (jusqu'à <see cref="Equilibrage.GaresComptees"/>) fait venir plus de monde chaque mois, et compte comme un lieu attractif.
    /// </summary>
    class GareFerroviaire : Tourisme
    {
        public GareFerroviaire(int impactTourisme, int coutMensuel, string nom, int prix, int taille, int niveau) : base(impactTourisme, coutMensuel, nom, prix, taille, niveau) { }
    }

    /// <summary>Aéroport : un seul par ville. Beaucoup d'arrivées et d'attractivité, du bruit et de la pollution.</summary>
    class Aeroport : Tourisme
    {
        public Aeroport(int impactTourisme, int coutMensuel, string nom, int prix, int taille, int niveau) : base(impactTourisme, coutMensuel, nom, prix, taille, niveau) { }
    }

    /// <summary>Banque : verse chaque mois un intérêt sur la caisse de la ville, plafonné. Une seule par ville.</summary>
    class Banque : Tertiaire
    {
        public Banque(int coutMensuel, string nom, int prix, int taille, int niveau) : base(0.8f, 0.9f, coutMensuel, nom, prix, taille, niveau) { }
    }
}
