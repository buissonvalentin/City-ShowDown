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
    }
}
