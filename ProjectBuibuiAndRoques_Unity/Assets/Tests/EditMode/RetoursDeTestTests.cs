using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    /// <summary>Correctifs demandés après les premiers essais à la main : production automatique, effets immédiats, impôts détaillés.</summary>
    public class RetoursDeTestTests
    {
        [Test]
        public void LaProductionSuitLesBesoinsToutSeule()
        {
            Ville v = Outils.PetiteVille();
            v.ProductionAutomatique = true;
            Outils.Tours(v, 12);
            Assert.Greater(v.Population, 0);
            Assert.GreaterOrEqual(v.NourritureProduite, v.NourritureConsomme, "la ferme couvre les besoins");
            Assert.GreaterOrEqual(v.EauProduite, v.EauConsomme, "la compagnie des eaux aussi");
            // Pas de gaspillage : la marge reste petite tant que le minimum de production n'impose pas davantage.
            foreach (Amenagement a in v.Amenagements)
            {
                Primaire ferme = a as Primaire;
                if (ferme != null && ferme.NourritureProduite > ferme.ProductionMin)
                    Assert.LessOrEqual(v.NourritureProduite, v.NourritureConsomme * 1.5f + 60f);
            }
        }

        [Test]
        public void SansLOptionLesReglagesDuJoueurSontGardes()
        {
            Ville v = Outils.PetiteVille();
            Primaire ferme = null;
            foreach (Amenagement a in v.Amenagements) if (a is Primaire) ferme = a as Primaire;
            ferme.NourritureProduite = ferme.ProductionMax;
            Outils.Tours(v, 3);
            Assert.AreEqual(ferme.ProductionMax, ferme.NourritureProduite);
        }

        [Test]
        public void LaTreveSocialeSeVoitToutDeSuite()
        {
            Ville v = Outils.PetiteVille();
            v.AppliquerOptions(new OptionsPartie { Trimestres = true, NombreDeTours = 120, Graine = 4 });
            Outils.Tours(v, 12);
            v.Bonheur = 40f;
            v.RendreLeBilan();
            v.RafraichirLesComptes();
            float avant = v.Bonheur;
            Assert.IsTrue(v.Decreter(TypeDecret.TreveSociale));
            Assert.Greater(v.Bonheur, avant + 1f, "le bonheur monte sans attendre le mois suivant");
        }

        [Test]
        public void LeRavitaillementCouvreLesPenuriesToutDeSuite()
        {
            Ville v = Outils.PetiteVille();
            v.AppliquerOptions(new OptionsPartie { Trimestres = true, NombreDeTours = 120, Graine = 4 });
            Outils.Tours(v, 12);
            Assert.IsFalse(v.RessourcesGaranties);
            v.Bonheur = 40f;
            v.RendreLeBilan();
            Assert.IsTrue(v.Decreter(TypeDecret.Ravitaillement));
            Assert.IsTrue(v.RessourcesGaranties);
        }

        [Test]
        public void ChaqueImpotDitCeQuIlRapporte()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 12);
            float[] recettes = v.RecettesDesImpots();
            Assert.AreEqual(4, recettes.Length);
            Assert.Greater(recettes[2], 0f, "les ouvriers qui travaillent paient l'impôt");
            float avant = recettes[2];
            v.CoefImpotOuvriere = v.CoefImpotOuvriere + 5f;
            Assert.Greater(v.RecettesDesImpots()[2], avant);
            v.CoefImpotEntreprise = 0f;
            Assert.AreEqual(0f, v.RecettesDesImpots()[3], 0.01f);
        }

        [Test]
        public void UnBatimentSeTourneVersLaRouteQuiArrive()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 6);
            // Une maison posée deux cases au-dessus de la rue, porte vers le haut : elle ne donne sur rien.
            Amenagement maison = Catalogue.Creer("Résidence Ouvrière");
            maison.PosX = 3;
            maison.PosY = Outils.YRue - 1;
            v.OrienterVersLaRoute(maison);
            Assert.IsTrue(v.PlacerUnAmenagement(maison));
            Assert.IsNotNull(v.PorteSurLaRue(maison));
            v.Tourner(maison);
            Assert.IsNull(v.PorteSurLaRue(maison), "tournée d'un quart de tour, elle tourne le dos à la rue");
            Assert.AreEqual(1, v.TournerVersLaRoute().Count);
            Assert.IsNotNull(v.PorteSurLaRue(maison));
            Assert.IsTrue(maison.EstConnecte);
            Assert.AreEqual(0, v.TournerVersLaRoute().Count, "rien à faire quand tout est relié");
        }

        [Test]
        public void LeMarathonDureUneHeure()
        {
            ConfigPartie c = ConfigPartie.PourJouer(ModeDeJeu.Marathon, 7);
            Assert.AreEqual(3600, c.DureeSecondes);
            Assert.AreEqual(240, c.NombreDeTours);
            Assert.IsTrue(c.Options.Trimestres);
            Ville v = Ville.NouvellePartie(c);
            Assert.AreEqual(60, v.DureeDuTrimestre);
        }

        [Test]
        public void LesNouveauxBatimentsSurviventALaSauvegarde()
        {
            Ville v = Outils.VilleVide(1e9f);
            v.Population = 5000;
            string[] noms = { "Poor Dream", "Clos des Tilleuls", "Pool Résidence", "Aéroport", "Gare ferroviaire" };
            int x = 2;
            foreach (string nom in noms)
            {
                Amenagement a = Catalogue.Creer(nom);
                a.PosX = nom == "Gare ferroviaire" ? v.Map.Taille - a.Taille : x;
                a.PosY = 60;
                Assert.IsTrue(v.PlacerUnAmenagement(a), nom + " : " + v.RaisonDuRefus(a));
                x += a.Taille + 1;
            }
            Ville r = EtatPartie.Capturer(v).Restaurer();
            foreach (string nom in noms)
            {
                bool retrouve = false;
                foreach (Amenagement a in r.Amenagements) if (a.Nom == nom) retrouve = true;
                Assert.IsTrue(retrouve, nom + " est dans la partie restaurée");
            }
            Assert.AreEqual(v.Amenagements.Count, r.Amenagements.Count);
        }

        [Test]
        public void LaGareSePoseContreLaVoieFerree()
        {
            Ville v = Outils.VilleVide();
            v.Population = 5000;
            Amenagement loin = Catalogue.Creer("Gare ferroviaire");
            loin.PosX = 20; loin.PosY = 20;
            StringAssert.Contains("voie ferrée", v.RaisonDuRefus(loin));
            Amenagement auBord = Catalogue.Creer("Gare ferroviaire");
            auBord.PosX = v.Map.Taille - auBord.Taille; auBord.PosY = 20;
            Assert.IsNull(v.RaisonDuRefus(auBord));
        }

        [Test]
        public void LeTrainEtLAvionFontVenirPlusDeMonde()
        {
            Ville v = Outils.VilleVide();
            Assert.AreEqual(1f, v.Desserte, 0.001f);
            Assert.AreEqual(Equilibrage.ArriveesParGare, 0.25f, 0.001f);
            Assert.IsTrue(Ville.EstUnique(Catalogue.Creer("Aéroport")));
            Assert.IsFalse(Ville.EstUnique(Catalogue.Creer("Gare ferroviaire")));
        }

        [Test]
        public void LesGrandsEnsemblesLogentPlusQueLesImmeubles()
        {
            Logement cite = (Logement)Catalogue.Creer("Poor Dream");
            Logement clos = (Logement)Catalogue.Creer("Clos des Tilleuls");
            Logement piscine = (Logement)Catalogue.Creer("Pool Résidence");
            Assert.AreEqual(ClasseSocial.ouvriere, cite.Classe);
            Assert.AreEqual(ClasseSocial.moyenne, clos.Classe);
            Assert.AreEqual(ClasseSocial.aisee, piscine.Classe);
            Assert.AreEqual(9, piscine.Taille);
            Assert.Greater(cite.CapaciteMax, ((Logement)Catalogue.Creer("Immeuble d'Ouvriers")).CapaciteMax * 3);
            Assert.Greater(piscine.PopulationRequise, 0);
        }

        [Test]
        public void LaSauvegardeRetientLesCrisesDuMandat()
        {
            Ville v = Outils.VilleVide();
            v.EvenementsSubis.Add(TypeEvenement.Canicule);
            Ville relue = EtatPartie.Capturer(v).Restaurer();
            Assert.AreEqual(1, relue.EvenementsSubis.Count);
            Assert.AreEqual(TypeEvenement.Canicule, relue.EvenementsSubis[0]);
        }
    }
}
