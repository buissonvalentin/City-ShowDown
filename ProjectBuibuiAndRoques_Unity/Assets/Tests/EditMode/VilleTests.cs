using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    public class ConstructionTests
    {
        [Test]
        public void UneNouvellePartieADeLArgentEtUneSortie()
        {
            Ville v = Ville.NouvellePartie(ConfigPartie.Pour(ModeDeJeu.ContreLaMontre));
            Assert.AreEqual(Equilibrage.ArgentDepart, v.Argent);
            Assert.AreEqual(1800, v.TempsRestant);
            Assert.AreEqual(ModeDeJeu.ContreLaMontre, v.Mode);
            Route sortie = v.Map.RecupererAmenagement(Ville.SortieY, Ville.SortieX) as Route;
            Assert.IsNotNull(sortie);
            Assert.IsTrue(sortie.EstSortie);
            Assert.IsTrue(v.JeuEnPause, "la partie attend que le joueur lance le chrono");
        }

        [Test]
        public void ConstruireCouteLePrixDuBatiment()
        {
            Ville v = Outils.VilleVide(1000000f);
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 10, 10);
            Assert.IsTrue(v.PlacerUnAmenagement(ferme));
            Assert.AreEqual(1000000f - ferme.Prix, v.Argent);
            Assert.Contains(ferme, v.Amenagements);
        }

        [Test]
        public void SansArgentRienNestConstruit()
        {
            Ville v = Outils.VilleVide(1000f);
            int avant = v.Amenagements.Count;
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 10, 10);
            Assert.IsFalse(v.PlacerUnAmenagement(ferme));
            Assert.AreEqual(1000f, v.Argent, "aucun débit");
            Assert.AreEqual(avant, v.Amenagements.Count);
            Assert.IsNull(v.Map.RecupererAmenagement(10, 10), "la carte reste libre");
        }

        [Test]
        public void LePrixExactSuffit()
        {
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 10, 10);
            Ville v = Outils.VilleVide(ferme.Prix);
            Assert.IsTrue(v.PlacerUnAmenagement(ferme));
            Assert.AreEqual(0f, v.Argent);
        }

        [Test]
        public void UnePlacePriseNeDebiteRien()
        {
            Ville v = Outils.VilleVide();
            v.PlacerUnAmenagement(Catalogue.Creer("Ferme Bio", 10, 10));
            float avant = v.Argent;
            Assert.IsFalse(v.PlacerUnAmenagement(Catalogue.Creer("Ferme Bio", 12, 12)));
            Assert.AreEqual(avant, v.Argent);
        }
    }

    public class PopulationTests
    {
        [Test]
        public void UneVilleVideResteVideEtNeutre()
        {
            Ville v = Outils.VilleVide();
            Outils.Tours(v, 5);
            Assert.AreEqual(0, v.Population);
            Assert.AreEqual(50f, v.Bonheur);
            Assert.AreEqual(5, v.NumeroTour);
        }

        [Test]
        public void DesHabitantsArriventDansLesLogementsRelies()
        {
            Ville v = Outils.PetiteVille();
            v.Tour();
            Assert.Greater(v.Population, 0);
            Assert.AreEqual(v.PopulationAisee + v.PopulationMoyenne + v.PopulationOuvriere, v.Population);
        }

        [Test]
        public void PersonneNarriveDansUnLogementSansRoute()
        {
            Ville v = Outils.VilleVide();
            v.PlacerUnAmenagement(Catalogue.Creer("Immeuble d'Ouvriers", 60, 60));
            Outils.Tours(v, 5);
            Assert.AreEqual(0, v.CapaciteLogement, "un logement isolé ne compte pas");
            Assert.AreEqual(0, v.Population);
        }

        [Test]
        public void LaPopulationNeDepasseJamaisLesLogementsDeSaClasse()
        {
            Ville v = Outils.PetiteVille();
            for (int i = 0; i < 30; i++)
            {
                v.Tour();
                Assert.LessOrEqual(v.PopulationAisee, v.CapaciteLogementAisee);
                Assert.LessOrEqual(v.PopulationMoyenne, v.CapaciteLogementMoyenne);
                Assert.LessOrEqual(v.PopulationOuvriere, v.CapaciteLogementOuvriere);
            }
            Assert.AreEqual(48, v.CapaciteLogement, "30 ouvriers + 15 classe moyenne + 3 aisés");
            Assert.AreEqual(48, v.Population, "une ville bien tenue finit par se remplir");
        }

        [Test]
        public void DetruireUnLogementFaitPartirSesHabitants()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 30);
            Assert.AreEqual(30, v.PopulationOuvriere);

            v.SupprimerAmenagement(v.Map.RecupererAmenagement(Outils.YRue + 1, 1));   // la résidence ouvrière
            v.Tour();

            Assert.AreEqual(0, v.CapaciteLogementOuvriere);
            Assert.AreEqual(0, v.PopulationOuvriere);
        }

        [Test]
        public void UnePopulationMalheureuseQuitteLaVille()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 30);
            int avant = v.Population;

            // Plus d'eau ni de nourriture : pénurie grave.
            v.SupprimerAmenagement(v.Map.RecupererAmenagement(Outils.YRue - 1, 1));   // Tous Allo
            v.SupprimerAmenagement(v.Map.RecupererAmenagement(Outils.YRue - 1, 7));   // Ferme Bio
            Outils.Tours(v, 6);

            Assert.Less(v.Bonheur, Equilibrage.BonheurDepart);
            Assert.Less(v.Population, avant);
        }

        [Test]
        public void SansMairieLaPopulationPlafonne()
        {
            Ville v = VilleSurdimensionnee();
            Outils.Tours(v, 60);
            Assert.AreEqual(Equilibrage.PopulationMaxSansMairie, v.Population);
            Assert.IsFalse(v.AUneMairie);
        }

        [Test]
        public void LaMairieLeveLePlafond()
        {
            Ville v = VilleSurdimensionnee();
            Outils.AuDessus(v, "Merry Chrismas", 100);
            Assert.IsTrue(v.AUneMairie);
            Outils.Tours(v, 60);
            Assert.Greater(v.Population, Equilibrage.PopulationMaxSansMairie);
        }

        [Test]
        public void LeManqueDeMairieEstAnnonceUneSeuleFois()
        {
            Ville v = VilleSurdimensionnee();
            int annonces = 0;
            v.Actualite += message => { if (message.Contains("mairie")) annonces++; };
            Outils.Tours(v, 60);
            Assert.AreEqual(1, annonces);
        }

        /// <summary>Ville pouvant loger et nourrir plus de 3 000 habitants, sans mairie.</summary>
        static Ville VilleSurdimensionnee()
        {
            Ville v = Outils.VilleVide(500000000f);
            Outils.Rue(v, 119);
            // Au-dessus de la rue : ressources, emplois, logements aisés (la colonne 100 reste libre pour la mairie)
            Outils.AuDessus(v, "Tous Allo", 1);
            Outils.AuDessus(v, "Tous Allo", 5);
            Outils.AuDessus(v, "Tous Allo", 9);
            Outils.AuDessus(v, "Centrale à Charbon", 13);
            Outils.AuDessus(v, "Centrale à Charbon", 17);
            Outils.AuDessus(v, "Ferme Eau Jé Aime", 21);
            Outils.AuDessus(v, "Ferme Eau Jé Aime", 31);
            Outils.AuDessus(v, "Usine A Monsieur Cocktail", 41);
            Outils.AuDessus(v, "Usine A Monsieur Cocktail", 49);
            Outils.AuDessus(v, "Usine A Monsieur Cocktail", 57);
            for (int i = 0; i < 8; i++) Outils.AuDessus(v, "Immeuble de Luxe", 65 + 4 * i);       // 216 aisés
            // De la culture pour que la ville soit assez heureuse pour se remplir vite
            Outils.AuDessus(v, "Cinéma", 106);
            Outils.AuDessus(v, "Cinéma", 109);
            Outils.AuDessus(v, "Cinéma", 112);
            // En dessous : logements ouvriers et classe moyenne
            for (int i = 0; i < 12; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);       // 1 080 ouvriers
            for (int i = 0; i < 35; i++) Outils.EnDessous(v, "Immeuble Moyenne", 13 + 3 * i);     // 1 575 classe moyenne
            return v;
        }
    }
}
