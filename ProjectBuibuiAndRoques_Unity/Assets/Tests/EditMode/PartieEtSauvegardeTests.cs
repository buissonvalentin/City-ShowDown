using System.IO;
using NUnit.Framework;
using ProjectRoquesAndBuiBui;
using UnityEngine;

namespace CityShowdown.Tests
{
    public class ConfigPartieTests
    {
        [Test]
        public void LaPartieClassiqueDureTrenteMinutes()
        {
            ConfigPartie c = ConfigPartie.Pour(ModeDeJeu.ContreLaMontre);
            Assert.AreEqual(1800, c.DureeSecondes);
            Assert.AreEqual(Equilibrage.ArgentDepart, c.ArgentDepart);
            Assert.IsTrue(c.AUneLimiteDeTemps);
            Assert.IsTrue(c.ScoreEnregistre);
            Assert.AreEqual(120, c.NombreDeTours, "un tour toutes les 15 secondes");
        }

        [Test]
        public void LesQuatreModesSontProposes()
        {
            Assert.AreEqual(4, ConfigPartie.Toutes().Count);
            foreach (ConfigPartie c in ConfigPartie.Toutes())
            {
                Assert.IsNotEmpty(c.Nom);
                Assert.IsNotEmpty(c.Description);
                Assert.Greater(c.ArgentDepart, 0f);
                Assert.AreEqual(c.Mode, ConfigPartie.Pour(c.Mode).Mode);
            }
        }

        [Test]
        public void LeSprintEstPlusCourtEtLAusteritePlusPauvre()
        {
            ConfigPartie classique = ConfigPartie.Pour(ModeDeJeu.ContreLaMontre);
            Assert.Less(ConfigPartie.Pour(ModeDeJeu.Sprint).DureeSecondes, classique.DureeSecondes);
            Assert.Less(ConfigPartie.Pour(ModeDeJeu.Austerite).ArgentDepart, classique.ArgentDepart);
            Assert.AreEqual(classique.DureeSecondes, ConfigPartie.Pour(ModeDeJeu.Austerite).DureeSecondes);
        }

        [Test]
        public void LeBacASableNaNiChronoNiScore()
        {
            ConfigPartie c = ConfigPartie.Pour(ModeDeJeu.BacASable);
            Assert.IsFalse(c.AUneLimiteDeTemps);
            Assert.IsFalse(c.ScoreEnregistre);
            Assert.AreEqual(0, c.NombreDeTours);
        }
    }

    public class MeilleursScoresTests
    {
        string chemin;

        [SetUp]
        public void Preparer()
        {
            chemin = Path.Combine(Path.GetTempPath(), "cityshowdown-tests-" + System.Guid.NewGuid().ToString("N"), "records.txt");
        }

        [TearDown]
        public void Nettoyer()
        {
            string dossier = Path.GetDirectoryName(chemin);
            if (Directory.Exists(dossier)) Directory.Delete(dossier, true);
        }

        [Test]
        public void SansFichierIlNyAPasDeRecord()
        {
            MeilleursScores m = new MeilleursScores(chemin);
            Assert.AreEqual(0, m.Meilleur(ModeDeJeu.ContreLaMontre));
            Assert.IsFalse(File.Exists(chemin), "lire ne crée pas le fichier");
        }

        [Test]
        public void UnMeilleurScoreDevientLeRecord()
        {
            MeilleursScores m = new MeilleursScores(chemin);
            Assert.IsTrue(m.Proposer(ModeDeJeu.ContreLaMontre, 5000));
            Assert.IsFalse(m.Proposer(ModeDeJeu.ContreLaMontre, 4000), "moins bon");
            Assert.IsFalse(m.Proposer(ModeDeJeu.ContreLaMontre, 5000), "égaler n'est pas battre");
            Assert.IsTrue(m.Proposer(ModeDeJeu.ContreLaMontre, 5001));
            Assert.AreEqual(5001, m.Meilleur(ModeDeJeu.ContreLaMontre));
        }

        [Test]
        public void UnScoreNulNestPasUnRecord()
        {
            MeilleursScores m = new MeilleursScores(chemin);
            Assert.IsFalse(m.Proposer(ModeDeJeu.Sprint, 0));
        }

        [Test]
        public void ChaqueModeASonRecord()
        {
            MeilleursScores m = new MeilleursScores(chemin);
            m.Proposer(ModeDeJeu.ContreLaMontre, 5000);
            m.Proposer(ModeDeJeu.Sprint, 1200);
            Assert.AreEqual(5000, m.Meilleur(ModeDeJeu.ContreLaMontre));
            Assert.AreEqual(1200, m.Meilleur(ModeDeJeu.Sprint));
            Assert.AreEqual(0, m.Meilleur(ModeDeJeu.Austerite));
        }

        [Test]
        public void LesRecordsSontRelusAuLancementSuivant()
        {
            new MeilleursScores(chemin).Proposer(ModeDeJeu.Austerite, 3210);
            MeilleursScores relu = new MeilleursScores(chemin);
            Assert.AreEqual(3210, relu.Meilleur(ModeDeJeu.Austerite));
        }

        [Test]
        public void UnFichierAbimeEstIgnoreLigneParLigne()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            File.WriteAllLines(chemin, new[] { "n'importe quoi", "Sprint=abc", "ModeInconnu=12", "=", "ContreLaMontre=777", "" });
            MeilleursScores m = new MeilleursScores(chemin);
            Assert.AreEqual(777, m.Meilleur(ModeDeJeu.ContreLaMontre));
            Assert.AreEqual(0, m.Meilleur(ModeDeJeu.Sprint));
        }
    }

    public class EtatPartieTests
    {
        [Test]
        public void UnePartieSauvegardeePuisRestaureeEstIdentique()
        {
            Ville v = Outils.PetiteVille();
            v.Mode = ModeDeJeu.Austerite;
            Bureau bureau = (Bureau)Outils.AuDessus(v, "Petit Bureau", 20);
            Outils.Tours(v, 25);
            v.ActiverLegislation("Tri des déchets");
            v.ActiverBonus(Ville.BonusTheShow);
            v.Tour();
            v.CoefImpotMoyenne = 17f;
            v.TempsRestant = 432;
            v.Defis[0].Remporte = true;
            v.Defis[0].TourRemporte = 7;
            Primaire ferme = (Primaire)v.Map.RecupererAmenagement(Outils.YRue - 1, 7);
            ferme.NourritureProduite = 123;
            // Au-dessus de la rue, la ferme s'est tournée vers elle : son entrée est au nord.
            Assert.AreEqual(180f, ferme.Rotation.y);

            Ville r = EtatPartie.Capturer(v).Restaurer();

            Assert.AreEqual(ModeDeJeu.Austerite, r.Mode);
            Assert.AreEqual(432, r.TempsRestant);
            Assert.AreEqual(v.NumeroTour, r.NumeroTour);
            Assert.AreEqual(v.Argent, r.Argent);
            Assert.AreEqual(v.Population, r.Population);
            Assert.AreEqual(v.PopulationOuvriere, r.PopulationOuvriere);
            Assert.AreEqual(v.Bonheur, r.Bonheur);
            Assert.AreEqual(17f, r.CoefImpotMoyenne);
            Assert.AreEqual(v.Amenagements.Count, r.Amenagements.Count);
            Assert.AreEqual(v.CapaciteLogement, r.CapaciteLogement);
            Assert.AreEqual(v.QuotaPointBonus, r.QuotaPointBonus);

            Assert.IsTrue(r.TrouverLoi("Tri des déchets").Active);
            Assert.IsFalse(r.TrouverLoi("Augmentation de la TVA").Active);
            Assert.IsTrue(r.TrouverBonus(Ville.BonusTheShow).Active);
            Assert.AreEqual(v.TrouverBonus(Ville.BonusTheShow).DureeBonus, r.TrouverBonus(Ville.BonusTheShow).DureeBonus);
            Assert.IsTrue(r.Defis[0].Remporte);
            Assert.AreEqual(7, r.Defis[0].TourRemporte);
            Assert.AreEqual(v.NombreDefisRemportes, r.NombreDefisRemportes);

            Primaire fermeRestauree = (Primaire)r.Map.RecupererAmenagement(Outils.YRue - 1, 7);
            Assert.AreEqual(123, fermeRestauree.NourritureProduite);
            Assert.AreEqual(180f, fermeRestauree.Rotation.y);
            Assert.IsTrue(fermeRestauree.EstConnecte);
            Bureau bureauRestaure = (Bureau)r.Map.RecupererAmenagement(Outils.YRue - 1, 20);
            Assert.AreEqual(bureau.PlacesOccupees, bureauRestaure.PlacesOccupees);

            Route sortie = r.Map.RecupererAmenagement(Ville.SortieY, Ville.SortieX) as Route;
            Assert.IsNotNull(sortie);
            Assert.IsTrue(sortie.EstSortie);
        }

        [Test]
        public void LaPartieRestaureeContinueCommeLOriginale()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 12);
            Ville r = EtatPartie.Capturer(v).Restaurer();
            Outils.Tours(v, 10);
            Outils.Tours(r, 10);
            Assert.AreEqual(v.Population, r.Population);
            Assert.AreEqual(v.Argent, r.Argent, 1f);
            Assert.AreEqual(v.Bonheur, r.Bonheur, 0.01f);
        }

        [Test]
        public void RestaurerNeFaitPasPayerLesBatimentsUneSecondeFois()
        {
            Ville v = Outils.PetiteVille();
            v.Argent = 10f;   // plus de quoi acheter quoi que ce soit
            Ville r = EtatPartie.Capturer(v).Restaurer();
            Assert.AreEqual(v.Amenagements.Count, r.Amenagements.Count);
            Assert.AreEqual(10f, r.Argent);
        }

        [Test]
        public void UnBatimentInconnuDansLaSauvegardeEstIgnore()
        {
            EtatPartie etat = EtatPartie.Capturer(Outils.PetiteVille());
            int attendu = etat.Amenagements.Count;
            etat.Amenagements.Add(new EtatAmenagement { Nom = "Bâtiment d'une autre version", X = 90, Y = 90 });
            etat.Amenagements.Add(new EtatAmenagement { Nom = "Ferme Bio", X = 500, Y = 500 });   // hors carte
            etat.LoisActives.Add("Loi disparue");
            Ville r = null;
            Assert.DoesNotThrow(() => r = etat.Restaurer());
            Assert.AreEqual(attendu, r.Amenagements.Count);
        }
    }

    public class TexteTests
    {
        [TestCase(0f, "0")]
        [TestCase(999f, "999")]
        [TestCase(1500786f, "1 500 786")]
        [TestCase(-1200.4f, "-1 200")]
        public void LesNombresOntDesEspacesCommeSeparateurDeMilliers(float valeur, string attendu)
        {
            Assert.AreEqual(attendu, Texte.Nombre(valeur));
        }

        [TestCase(7568f, "+7 568")]
        [TestCase(0f, "+0")]
        [TestCase(-300f, "-300")]
        public void LeRevenuAfficheSonSigne(float valeur, string attendu)
        {
            Assert.AreEqual(attendu, Texte.NombreSigne(valeur));
        }

        [Test]
        public void LesPourcentagesSontArrondis()
        {
            Assert.AreEqual("68 %", Texte.Pourcent(67.6f));
        }

        [TestCase(1800, "30:00")]
        [TestCase(65, "01:05")]
        [TestCase(0, "00:00")]
        [TestCase(-5, "00:00")]
        [TestCase(3723, "1:02:03")]
        public void LeChronoEstEnMinutesEtSecondes(int secondes, string attendu)
        {
            Assert.AreEqual(attendu, Texte.Duree(secondes));
        }
    }
}
