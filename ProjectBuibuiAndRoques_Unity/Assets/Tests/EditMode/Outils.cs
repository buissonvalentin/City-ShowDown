using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    /// <summary>Raccourcis pour monter une ville de test : une rue horizontale partant de la sortie.</summary>
    static class Outils
    {
        public const int YRue = Ville.SortieY;

        /// <summary>Ville neuve, très riche, avec seulement sa route de sortie.</summary>
        public static Ville VilleVide(float argent = 100000000f)
        {
            Ville v = Ville.NouvellePartie(ConfigPartie.Pour(ModeDeJeu.BacASable));
            v.Argent = argent;
            return v;
        }

        /// <summary>Prolonge la route de sortie jusqu'à la colonne indiquée.</summary>
        public static void Rue(Ville v, int jusquA)
        {
            for (int x = 1; x <= jusquA; x++)
            {
                if (v.Map.RecupererAmenagement(YRue, x) != null) continue;
                Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Route", x, YRue)), "route en " + x);
            }
        }

        /// <summary>Pose un bâtiment au-dessus de la rue, collé à elle, à partir de la colonne x.</summary>
        public static Amenagement AuDessus(Ville v, string nom, int x)
        {
            Amenagement a = Catalogue.Creer(nom);
            a.PosX = x;
            a.PosY = YRue - a.Taille;
            // Ces villes de test n'ont qu'une rue : on ne garde que l'entrée principale (la règle des deux entrées a ses propres tests).
            if (a.Entrees.Length > 1) a.Entrees = new[] { a.Entrees[0] };
            v.OrienterVersLaRoute(a);
            Assert.IsTrue(v.PlacerUnAmenagement(a), "pose de « " + nom + " » en " + x);
            return a;
        }

        /// <summary>Pose un bâtiment en dessous de la rue, collé à elle, à partir de la colonne x.</summary>
        public static Amenagement EnDessous(Ville v, string nom, int x)
        {
            Amenagement a = Catalogue.Creer(nom, x, YRue + 1);
            // Ces villes de test n'ont qu'une rue : on ne garde que l'entrée principale (la règle des deux entrées a ses propres tests).
            if (a.Entrees.Length > 1) a.Entrees = new[] { a.Entrees[0] };
            v.OrienterVersLaRoute(a);
            Assert.IsTrue(v.PlacerUnAmenagement(a), "pose de « " + nom + " » en " + x);
            return a;
        }

        /// <summary>
        /// Petite ville complète : eau, électricité, nourriture, une usine et des logements des trois classes
        /// (30 ouvriers, 15 classe moyenne, 3 aisés), le tout relié à la sortie.
        /// </summary>
        public static Ville PetiteVille()
        {
            Ville v = VilleVide();
            Rue(v, 40);
            AuDessus(v, "Tous Allo", 1);            // taille 4
            AuDessus(v, "Parc Eolienne", 5);        // taille 2
            AuDessus(v, "Ferme Bio", 7);            // taille 4
            AuDessus(v, "Usine De recyclage", 11);  // taille 3
            EnDessous(v, "Résidence Ouvrière", 1);  // taille 1
            EnDessous(v, "Résidence Moyenne", 2);   // taille 2
            EnDessous(v, "Maison Aisée", 4);        // taille 3
            return v;
        }

        public static void Tours(Ville v, int nombre)
        {
            for (int i = 0; i < nombre; i++) v.Tour();
        }
    }
}
