using System.Collections.Generic;
using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    public class LoisTests
    {
        [Test]
        public void IlYAUneDizaineDeLoisToutesDistinctes()
        {
            Ville v = Outils.VilleVide();
            Assert.GreaterOrEqual(v.LoisExistantes.Count, 10);
            HashSet<string> noms = new HashSet<string>();
            foreach (Legislation l in v.LoisExistantes)
            {
                Assert.IsTrue(noms.Add(l.Nom), "nom en double : " + l.Nom);
                Assert.IsFalse(l.Active, l.Nom);
                Assert.Greater(l.PrixLoi, 0, l.Nom);
                Assert.IsNotNull(l.Positive, l.Nom + " : toute loi a un effet positif");
                Assert.IsNotNull(l.Negative, l.Nom + " : toute loi a une contrepartie");
                Assert.IsNotEmpty(l.Description, l.Nom);
            }
        }

        [Test]
        public void LeResumeAfficheLePrixEtLesDeuxEffets()
        {
            Legislation tri = Outils.VilleVide().TrouverLoi("Tri des déchets");
            string resume = tri.Resume();
            StringAssert.Contains("Prix 150", resume);
            StringAssert.Contains("Coût mensuel 3", resume);
            StringAssert.Contains("+3 % bonheur", resume);
            StringAssert.Contains("par habitant", resume);
        }

        [Test]
        public void AdopterUneLoiCouteSonPrix()
        {
            Ville v = Outils.VilleVide(1000000f);
            Legislation tri = v.TrouverLoi("Tri des déchets");
            Assert.IsTrue(v.ActiverLegislation("Tri des déchets"));
            Assert.IsTrue(tri.Active);
            Assert.AreEqual(1000000f - tri.PrixLoi, v.Argent);
        }

        [Test]
        public void OnNePaiePasDeuxFoisLaMemeLoi()
        {
            Ville v = Outils.VilleVide(1000000f);
            v.ActiverLegislation("Tri des déchets");
            float apres = v.Argent;
            Assert.IsFalse(v.ActiverLegislation("Tri des déchets"));
            Assert.AreEqual(apres, v.Argent);
        }

        [Test]
        public void SansArgentLaLoiNestPasAdoptee()
        {
            Ville v = Outils.VilleVide(1000f);
            Assert.IsFalse(v.ActiverLegislation("Tri des déchets"));
            Assert.IsFalse(v.TrouverLoi("Tri des déchets").Active);
            Assert.AreEqual(1000f, v.Argent);
        }

        [Test]
        public void UneLoiInconnueEstIgnoree()
        {
            Ville v = Outils.VilleVide();
            Assert.IsFalse(v.ActiverLegislation("Loi qui n'existe pas"));
            Assert.IsFalse(v.DesactiverLegislation("Loi qui n'existe pas"));
            Assert.IsNull(v.TrouverLoi(null));
        }

        [Test]
        public void AnnulerUneLoiCouteLaMoitieDeSonPrix()
        {
            Ville v = Outils.VilleVide(1000000f);
            Legislation tri = v.TrouverLoi("Tri des déchets");
            Assert.IsFalse(v.DesactiverLegislation("Tri des déchets"), "elle n'est pas encore adoptée");
            v.ActiverLegislation("Tri des déchets");
            float apresAdoption = v.Argent;
            Assert.IsTrue(v.DesactiverLegislation("Tri des déchets"));
            Assert.IsFalse(tri.Active);
            Assert.AreEqual(tri.PrixLoi / 2, tri.PrixAnnulation);
            Assert.AreEqual(apresAdoption - tri.PrixAnnulation, v.Argent);
        }

        [Test]
        public void UneLoiSocialeChangeLeBonheur()
        {
            Ville temoin = Outils.PetiteVille();
            Ville reformee = Outils.PetiteVille();
            // Sans la ferme, le bonheur est loin de son maximum : l'effet de la loi reste visible.
            temoin.SupprimerAmenagement(temoin.Map.RecupererAmenagement(Outils.YRue - 1, 7));
            reformee.SupprimerAmenagement(reformee.Map.RecupererAmenagement(Outils.YRue - 1, 7));
            reformee.ActiverLegislation("Semaine de quatre jours");   // +8 % bonheur
            temoin.Tour(); reformee.Tour();
            temoin.Tour(); reformee.Tour();
            Assert.AreEqual(temoin.Bonheur * 1.08f, reformee.Bonheur, 0.05f);
        }

        [Test]
        public void UneLoiFiscaleRapporteParHabitantEtCouteDuBonheur()
        {
            Ville temoin = Outils.PetiteVille();
            Ville taxee = Outils.PetiteVille();
            Outils.Tours(temoin, 30);
            Outils.Tours(taxee, 30);
            Assert.AreEqual(temoin.Population, taxee.Population);

            taxee.ActiverLegislation("Augmentation de la TVA");   // +60 par habitant, -7 % bonheur
            temoin.Tour();
            taxee.Tour();

            Assert.AreEqual(60f * taxee.Population, taxee.Revenu - temoin.Revenu, 1f);
            Assert.Less(taxee.Bonheur, temoin.Bonheur);
        }

        [Test]
        public void LeCoutMensuelEtLaContrepartieSontPreleves()
        {
            Ville temoin = Outils.PetiteVille();
            Ville verte = Outils.PetiteVille();
            Outils.Tours(temoin, 30);
            Outils.Tours(verte, 30);
            verte.ActiverLegislation("Tri des déchets");   // 3 000 par mois + 2 par habitant
            temoin.CalculRevenu();
            verte.CalculRevenu();
            Assert.AreEqual(-(3000f + 2f * verte.Population), verte.Revenu - temoin.Revenu, 1f);
        }

        [Test]
        public void LesLoisCulturellesEtTouristiquesAgissentSurLeurNote()
        {
            // Un millier d'habitants pour un seul gymnase : la note de culture n'est pas saturée.
            Ville grande = GrandeVilleFictive();
            grande.Tour();
            float cultureAvant = grande.Culture;
            float attractiviteAvant = grande.Attractivite;
            Assert.Greater(cultureAvant, 0f);
            Assert.Less(cultureAvant, 60f);

            grande.ActiverLegislation("Subventions culturelles");   // +25 % culture
            grande.ActiverLegislation("Zones piétonnes");           // +12 % attractivité
            grande.Tour();
            Assert.AreEqual(cultureAvant * 1.25f, grande.Culture, 1.5f);
            Assert.AreEqual(attractiviteAvant * 1.12f, grande.Attractivite, 1.5f);
        }

        /// <summary>Ville d'environ 1 000 ouvriers avec peu de culture et de tourisme.</summary>
        internal static Ville GrandeVilleFictive()
        {
            Ville v = Outils.VilleVide(500000000f);
            Outils.Rue(v, 80);
            Outils.AuDessus(v, "Tous Allo", 1);
            // Des éoliennes plutôt qu'une centrale à charbon, dont la pollution freinerait les arrivées
            Outils.AuDessus(v, "Parc Eolienne", 5);
            Outils.AuDessus(v, "Parc Eolienne", 7);
            Outils.AuDessus(v, "Ferme Eau Jé Aime", 9);
            Outils.AuDessus(v, "Usine A Monsieur Cocktail", 19);
            Outils.AuDessus(v, "Gym", 27);
            Outils.AuDessus(v, "Petit parc", 28);
            // L'eau de la ferme, de l'usine et de la centrale s'ajoute à celle des habitants.
            Outils.AuDessus(v, "Tous Allo", 29);
            Outils.AuDessus(v, "Tous Allo", 33);
            for (int i = 0; i < 12; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);
            Outils.Tours(v, 500);   // peu de culture : la ville se remplit lentement
            Assert.Greater(v.Population, 1000, "la ville de test doit être presque pleine");
            return v;
        }
    }

    public class BonusTests
    {
        [Test]
        public void ActiverUnBonusConsommeDesPoints()
        {
            Ville v = Outils.VilleVide();
            Bonus show = v.TrouverBonus(Ville.BonusTheShow);
            Assert.AreEqual(Equilibrage.PointsBonusDepart, v.QuotaPointBonus);
            Assert.IsTrue(v.ActiverBonus(Ville.BonusTheShow));
            Assert.IsTrue(show.Active);
            Assert.AreEqual(Equilibrage.PointsBonusDepart - show.CoutBonus, v.QuotaPointBonus);
            Assert.IsFalse(v.ActiverBonus(Ville.BonusTheShow), "déjà actif");
            Assert.IsFalse(v.ActiverBonus("Bonus inconnu"));
        }

        [Test]
        public void SansPointsLeBonusEstRefuse()
        {
            Ville v = Outils.VilleVide();
            v.QuotaPointBonus = 1;
            Assert.IsFalse(v.ActiverBonus(Ville.BonusTheShow), "il coûte 2 points");
            Assert.AreEqual(1, v.QuotaPointBonus);
        }

        [Test]
        public void UnBonusSArreteApresSaDureeEtNeSeRelancePas()
        {
            Ville v = Outils.VilleVide();
            v.ActiverBonus(Ville.BonusEcole);
            Bonus ecole = v.TrouverBonus(Ville.BonusEcole);
            Outils.Tours(v, Equilibrage.DureeBonusTours - 1);
            Assert.IsTrue(ecole.Active);
            v.Tour();
            Assert.IsFalse(ecole.Active);
            Assert.IsFalse(v.ActiverBonus(Ville.BonusEcole), "un bonus ne sert qu'une fois par partie");
        }

        [Test]
        public void LAideDeLUEAbsorbeLesDeficits()
        {
            Ville v = Outils.VilleVide();
            v.PlacerUnAmenagement(Catalogue.Creer("Ecole", 60, 60));   // de l'entretien, aucune recette
            v.Tour();
            Assert.Less(v.Revenu, 0f);
            v.ActiverBonus(Ville.BonusAideDeficit);
            v.Tour();
            Assert.AreEqual(0f, v.Revenu);
        }

        [Test]
        public void LeVersementDeLUETombeAChaqueTour()
        {
            Ville v = Outils.VilleVide(1000000f);
            v.ActiverBonus(Ville.BonusAideVersement);
            Outils.Tours(v, Equilibrage.DureeBonusTours + 5);
            Assert.AreEqual(1000000f + Equilibrage.DureeBonusTours * Equilibrage.VersementAideUE, v.Argent, 1f);
        }

        [Test]
        public void LeBonusRessourcesMasqueUnePenurie()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Outils.AuDessus(v, "Usine De recyclage", 1);
            Outils.EnDessous(v, "Résidence Ouvrière", 1);
            Outils.Tours(v, 2);
            float sansRessources = v.Bonheur;
            v.ActiverBonus(Ville.BonusRessources);
            v.Tour();
            Assert.Greater(v.Bonheur, sansRessources + 30f);
        }
    }

    public class DefisTests
    {
        static Defi Trouver(Ville v, TypeDefi type)
        {
            foreach (Defi d in v.Defis)
                if (d.Type == type) return d;
            return null;
        }

        [Test]
        public void IlYANeufDefisTousAGagner()
        {
            Ville v = Outils.VilleVide();
            Assert.AreEqual(9, v.Defis.Count);
            Assert.AreEqual(0, v.NombreDefisRemportes);
            foreach (TypeDefi type in System.Enum.GetValues(typeof(TypeDefi)))
                Assert.IsNotNull(Trouver(v, type), type.ToString());
        }

        [Test]
        public void UneVilleNeuveNeRemplitAucunDefi()
        {
            Ville v = Ville.NouvellePartie(ConfigPartie.Pour(ModeDeJeu.ContreLaMontre));
            Outils.Tours(v, 3);
            Assert.AreEqual(0, v.NombreDefisRemportes, "notamment pas « Plein emploi » ni « Ville heureuse » avec zéro habitant");
        }

        [TestCase(999, false)]
        [TestCase(1000, true)]
        public void LaBourgadeDemandeMilleHabitants(int population, bool attendu)
        {
            Ville v = Outils.VilleVide();
            v.Population = population;
            Assert.AreEqual(attendu, Trouver(v, TypeDefi.Bourgade).EstRempli(v));
        }

        [Test]
        public void LesSeuilsDePopulationSEnchainent()
        {
            Ville v = Outils.VilleVide();
            v.Population = Defi.PopulationGrandeVille - 1;
            Assert.IsFalse(Trouver(v, TypeDefi.GrandeVille).EstRempli(v));
            v.Population = Defi.PopulationGrandeVille;
            Assert.IsTrue(Trouver(v, TypeDefi.GrandeVille).EstRempli(v));
            Assert.IsFalse(Trouver(v, TypeDefi.Metropole).EstRempli(v));
            v.Population = Defi.PopulationMetropole;
            Assert.IsTrue(Trouver(v, TypeDefi.Metropole).EstRempli(v));
        }

        [Test]
        public void LePleinEmploiExigeUneVraieVille()
        {
            Ville v = Outils.VilleVide();
            Defi d = Trouver(v, TypeDefi.PleinEmploi);
            v.Population = 500; v.PersonneChomage = 0;
            Assert.IsFalse(d.EstRempli(v), "trop petite");
            v.Population = 2000; v.PersonneChomage = 100;
            Assert.IsFalse(d.EstRempli(v), "5 % pile ne suffit pas");
            v.PersonneChomage = 99;
            Assert.IsTrue(d.EstRempli(v));
        }

        [Test]
        public void LesDefisDeQualiteOntUnSeuilDePopulation()
        {
            Ville v = Outils.VilleVide();
            v.Bonheur = 90; v.Culture = 90; v.Attractivite = 90;
            v.Population = 999;
            Assert.IsFalse(Trouver(v, TypeDefi.VilleHeureuse).EstRempli(v));
            v.Population = 1000;
            Assert.IsTrue(Trouver(v, TypeDefi.VilleHeureuse).EstRempli(v));
            Assert.IsFalse(Trouver(v, TypeDefi.CapitaleCulturelle).EstRempli(v));
            Assert.IsFalse(Trouver(v, TypeDefi.DestinationTouristique).EstRempli(v));
            v.Population = 2000;
            Assert.IsTrue(Trouver(v, TypeDefi.CapitaleCulturelle).EstRempli(v));
            Assert.IsTrue(Trouver(v, TypeDefi.DestinationTouristique).EstRempli(v));
            v.Culture = 79.9f;
            Assert.IsFalse(Trouver(v, TypeDefi.CapitaleCulturelle).EstRempli(v));
        }

        [Test]
        public void LeTresorPublicDemandeQuaranteMillions()
        {
            Ville v = Outils.VilleVide(39000000f);
            Assert.IsFalse(Trouver(v, TypeDefi.TresorPublic).EstRempli(v));
            v.Argent = 40000000f;
            Assert.IsTrue(Trouver(v, TypeDefi.TresorPublic).EstRempli(v));
        }

        [Test]
        public void LAutosuffisanceDemandeLesTroisRessources()
        {
            Ville v = Outils.VilleVide();
            Defi d = Trouver(v, TypeDefi.Autosuffisance);
            v.Population = 3000;
            v.EauConsomme = 9000; v.EnergieConsomme = 1350000; v.NourritureConsomme = 3000;
            v.EauProduite = 9000; v.EnergieProduite = 1350000; v.NourritureProduite = 2999;
            Assert.IsFalse(d.EstRempli(v), "il manque une ration");
            v.NourritureProduite = 3000;
            Assert.IsTrue(d.EstRempli(v));
            v.Population = 2999;
            Assert.IsFalse(d.EstRempli(v), "ville trop petite");
        }

        [Test]
        public void UnDefiRemporteLeResteEtEstAnnonceUneFois()
        {
            Ville v = Outils.VilleVide(50000000f);
            List<string> annonces = new List<string>();
            v.Actualite += annonces.Add;

            v.Tour();
            Defi tresor = Trouver(v, TypeDefi.TresorPublic);
            Assert.IsTrue(tresor.Remporte);
            Assert.AreEqual(1, tresor.TourRemporte);
            Assert.AreEqual(1, v.NombreDefisRemportes);

            v.Argent = 0f;   // la ville dépense tout
            Outils.Tours(v, 3);
            Assert.IsTrue(tresor.Remporte, "acquis pour la partie");
            Assert.AreEqual(1, tresor.TourRemporte);
            Assert.AreEqual(1, annonces.FindAll(m => m.Contains("Trésor public")).Count);
        }
    }

    public class ScoreTests
    {
        static Ville VilleFigee(int population, float argent, float revenu, float bonheur)
        {
            Ville v = Outils.VilleVide(argent);
            v.Population = population;
            v.Revenu = revenu;
            v.Bonheur = bonheur;
            return v;
        }

        [Test]
        public void LeScoreAdditionneSesCinqComposantes()
        {
            Ville v = VilleFigee(4000, 20000000f, 500000f, 80f);
            v.Defis[0].Remporte = true;
            v.Defis[1].Remporte = true;
            Score s = v.CalculerScore();

            Assert.AreEqual(4000, s.PointsPopulation);
            Assert.AreEqual(1000, s.PointsArgent);      // 20 000 000 / 20 000
            Assert.AreEqual(250, s.PointsRevenu);       // 500 000 / 2 000
            Assert.AreEqual(3200, s.PointsBonheur);     // 80 x 40
            Assert.AreEqual(1200, s.PointsDefis);       // 2 x 600
            Assert.AreEqual(2, s.DefisRemportes);
            Assert.AreEqual(9650, s.Total);
        }

        [TestCase(0, 0)]
        [TestCase(250, 400)]
        [TestCase(1000, 1600)]
        [TestCase(2000, 3200)]
        [TestCase(6000, 3200)]
        public void LeBonheurCompteSelonLaTailleDeLaVille(int population, int pointsAttendus)
        {
            Assert.AreEqual(pointsAttendus, VilleFigee(population, 0f, 0f, 80f).CalculerScore().PointsBonheur);
        }

        [Test]
        public void LArgentNEcrasePlusLeReste()
        {
            // Avec l'ancienne formule (0,1 x argent), 15 millions valaient 1 500 000 points
            // contre 800 pour 4 000 habitants : seul l'argent comptait.
            Ville v = VilleFigee(4000, Equilibrage.ArgentDepart, 300000f, 75f);
            Score s = v.CalculerScore();
            Assert.Less(s.PointsArgent, s.Total / 2);
            Assert.Greater(s.PointsPopulation, s.PointsArgent);
        }

        [Test]
        public void ThesauriserSansConstruireRapportePeu()
        {
            Score rentier = VilleFigee(0, Equilibrage.ArgentDepart, 0f, 50f).CalculerScore();
            Score batisseur = VilleFigee(3000, 2000000f, 200000f, 70f).CalculerScore();
            Assert.AreEqual(0, rentier.PointsBonheur, "une ville vide n'a pas de bonheur à faire valoir");
            Assert.AreEqual(750, rentier.Total);
            Assert.Greater(batisseur.Total, rentier.Total * 4);
        }

        [Test]
        public void UneVilleEndetteeEtDeficitairePerdDesPoints()
        {
            Score sain = VilleFigee(2000, 0f, 0f, 60f).CalculerScore();
            Score endette = VilleFigee(2000, -10000000f, -100000f, 60f).CalculerScore();
            Assert.AreEqual(-500, endette.PointsArgent);
            Assert.AreEqual(-50, endette.PointsRevenu);
            Assert.AreEqual(sain.Total - 550, endette.Total);
        }

        [Test]
        public void LeTotalNestJamaisNegatif()
        {
            Score s = VilleFigee(0, -500000000f, -5000000f, 0f).CalculerScore();
            Assert.AreEqual(0, s.Total);
        }
    }
}
