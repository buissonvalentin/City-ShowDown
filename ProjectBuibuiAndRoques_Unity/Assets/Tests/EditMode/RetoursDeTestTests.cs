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
        public void ParLaRouteSeuleLesArriveesSontPlafonnees()
        {
            Ville v = VilleQuiAttire();
            int plusForteArrivee = 0;
            for (int mois = 0; mois < 6; mois++)
            {
                Seduire(v);
                v.Tour();
                plusForteArrivee = System.Math.Max(plusForteArrivee, v.VariationPopulation);
            }
            Assert.AreEqual(Equilibrage.ArriveesMaxParLaRoute, v.ArriveesMaxParMois);
            Assert.AreEqual(Equilibrage.ArriveesMaxParLaRoute, plusForteArrivee, "la ville attire plus de monde que la route n'en amène");
            Assert.Greater(v.ArriveesRefusees, 0);
            StringAssert.Contains("gare", string.Join(" ", v.FreinsCroissance().ToArray()));
        }

        [Test]
        public void UneGareReleveLePlafondDesArrivees()
        {
            Ville v = VilleQuiAttire();
            Amenagement gare = Catalogue.Creer("Gare ferroviaire");
            gare.PosX = v.Map.Taille - gare.Taille; gare.PosY = Outils.YRue - gare.Taille;
            v.OrienterVersLaRoute(gare);
            v.PopulationMax = 5000;
            Assert.IsTrue(v.PlacerUnAmenagement(gare), v.RaisonDuRefus(gare));
            int plusForteArrivee = 0;
            for (int mois = 0; mois < 6; mois++)
            {
                Seduire(v);
                v.Tour();
                plusForteArrivee = System.Math.Max(plusForteArrivee, v.VariationPopulation);
            }
            Assert.AreEqual(1, v.GaresFerroviaires);
            Assert.AreEqual(Equilibrage.ArriveesMaxParLaRoute + Equilibrage.ArriveesMaxParGare, v.ArriveesMaxParMois);
            Assert.Greater(plusForteArrivee, Equilibrage.ArriveesMaxParLaRoute);
            Assert.LessOrEqual(plusForteArrivee, v.ArriveesMaxParMois);
        }

        /// <summary>Le mois qui vient, tout le monde veut venir : bonheur et attractivité au plus haut.</summary>
        static void Seduire(Ville v)
        {
            v.BonheurAisee = v.BonheurMoyenne = v.BonheurOuvriere = 95f;
            v.Attractivite = 100f;
        }

        /// <summary>Ville aux logements très nombreux, desservie par une avenue : chaque mois, bien plus de candidats que la route n'en amène.</summary>
        static Ville VilleQuiAttire()
        {
            Ville v = Outils.VilleVide(500000000f);
            for (int x = 1; x <= 119; x++) Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Avenue", x, Outils.YRue)), "avenue en " + x);
            for (int i = 0; i < 3; i++) Outils.AuDessus(v, "Tous Allo", 1 + 4 * i);
            Outils.AuDessus(v, "Centrale Nucléaire", 13);
            Outils.AuDessus(v, "Ferme Eau Jé Aime", 21);
            Outils.AuDessus(v, "Usine de Aime ST", 31);
            for (int i = 0; i < 6; i++) Outils.AuDessus(v, "Foret", 37 + 2 * i);
            for (int i = 0; i < 6; i++) Outils.AuDessus(v, "Cinéma", 49 + 3 * i);
            for (int i = 0; i < 6; i++) Outils.AuDessus(v, "Immeuble de Luxe", 67 + 4 * i);
            for (int i = 0; i < 12; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);
            for (int i = 0; i < 30; i++) Outils.EnDessous(v, "Immeuble Moyenne", 13 + 3 * i);
            // La ville part déjà peuplée : à cette taille, les candidats dépassent ce que la route amène.
            v.PopulationOuvriere = 600; v.PopulationMoyenne = 700; v.PopulationAisee = 100;
            v.Population = 1400;
            return v;
        }

        [Test]
        public void UnVillageNePaiePasDeServicesMunicipauxUneGrandeVilleSi()
        {
            Ville v = Outils.VilleVide();
            v.Population = Equilibrage.PopulationSansServicesMunicipaux;
            Assert.AreEqual(0f, v.ServicesMunicipaux);
            v.Population = 2000;
            float aDeuxMille = v.ServicesMunicipaux;
            Assert.Greater(aDeuxMille, 0f);
            v.Population = 4000;
            // Deux fois plus d'habitants coûtent plus de deux fois plus cher : c'est ce qui retient la caisse d'une grande ville.
            Assert.Greater(v.ServicesMunicipaux, aDeuxMille * 2.5f);
            v.Population = Equilibrage.PopulationServicesComplets * 2;
            Assert.AreEqual(v.Population * Equilibrage.CoutServicesParHabitant, v.ServicesMunicipaux, 1f);
            v.CalculRevenu();
            Assert.AreEqual(-v.ServicesMunicipaux, v.Revenu, 1f, "une ville sans rien d'autre ne paie que ses services");
        }

        [Test]
        public void DesBureauxSansSalariesNeRapportentRien()
        {
            // La petite ville n'a qu'une cinquantaine d'habitants pour un grand bureau qui ouvre des centaines de postes.
            Ville v = Outils.PetiteVille();
            Bureau bureau = (Bureau)Outils.AuDessus(v, "Grand Bureau", 20);
            Outils.Tours(v, 30);
            Assert.Greater(bureau.PlacesOccupees, 0);
            Assert.Less(bureau.PartDesPostesPourvus, 0.5f);
            float pleinTarif = bureau.PlacesOccupees * (Equilibrage.LoyerParPlaceDeBureau + Equilibrage.ImpotParPlaceEtParPoint * v.CoefImpotEntreprise);
            Assert.Less(v.Budget(PosteBudget.Bureaux), pleinTarif * 0.5f, "des bureaux aux trois quarts vides ne paient pas plein tarif");
            Assert.GreaterOrEqual(v.Budget(PosteBudget.Bureaux), 0f);
        }

        [Test]
        public void LeDetailDuBudgetRetombeSurLeRevenu()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 12);
            float somme = 0f;
            foreach (var ligne in v.DetailDuBudget()) somme += ligne.Value;
            Assert.AreEqual(v.Revenu, somme, 2f);
            Assert.AreEqual(v.Revenu, v.RecettesDuMois - v.DepensesDuMois, 2f);
            Assert.Less(v.Budget(PosteBudget.Entretien), 0f);
            Assert.Greater(v.Budget(PosteBudget.ImpotsDesMenages), 0f);
        }

        [Test]
        public void UneCaisseQuiDortAgaceLesHabitantsEtNeRapportePlusDePoints()
        {
            Ville v = Outils.VilleVide(Equilibrage.CagnotteToleree + 3 * Equilibrage.EurosParPointDeGrogne);
            Assert.AreEqual(0f, v.MalusDeCagnotte, "en bac à sable, l'argent ne compte pas");
            v.Mode = ModeDeJeu.ContreLaMontre;
            Assert.AreEqual(3f, v.MalusDeCagnotte, 0.01f);
            int points = Score.Calculer(v).PointsArgent;
            v.Argent = Equilibrage.CagnotteToleree;
            Assert.AreEqual(0f, v.MalusDeCagnotte, "à la limite, personne ne dit rien");
            Assert.AreEqual(points, Score.Calculer(v).PointsArgent, "l'argent qui dort ne rapporte pas de points");
            v.Argent = 1e9f;
            Assert.AreEqual(Equilibrage.BonheurPerduCagnotteMax, v.MalusDeCagnotte);
        }

        [Test]
        public void LesNomsMontresAuJoueurSontCorriges()
        {
            Assert.AreEqual("Café", Catalogue.Creer("Caffe").NomAffiche);
            Assert.AreEqual("Parc éolien", Catalogue.Creer("Parc Eolienne").NomAffiche);
            Assert.AreEqual("Château d'O", Catalogue.Creer("Chateau d'O").NomAffiche);
            Assert.AreEqual("Maison d'ouvrier", Catalogue.Creer("maison d'ouvrier").NomAffiche);
            // La clé du catalogue, elle, ne bouge pas : les modèles 3D et les sauvegardes s'en servent.
            Assert.AreEqual("Caffe", Catalogue.Creer("Caffe").Nom);
            // Aucun nom montré ne garde d'espace en trop, et deux bâtiments ne portent pas le même.
            var vus = new System.Collections.Generic.HashSet<string>();
            foreach (string nom in Catalogue.Noms)
            {
                string affiche = Catalogue.Creer(nom).NomAffiche;
                Assert.AreEqual(affiche.Trim(), affiche);
                Assert.IsTrue(vus.Add(affiche), "deux bâtiments s'appellent « " + affiche + " »");
            }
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
