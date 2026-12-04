using System.IO;
using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    /// <summary>Phase 3 : Prix du Jury, gazette de fin de mandat, courbes fantômes.</summary>
    public class Phase3Tests
    {
        static Ville VilleAvecJury(int graine)
        {
            Ville v = Outils.PetiteVille();
            v.AppliquerOptions(new OptionsPartie { Jury = true, Graine = graine });
            return v;
        }

        [Test]
        public void TroisPrixSontTiresDApresLaGraine()
        {
            Ville a = VilleAvecJury(7), b = VilleAvecJury(7);
            Assert.AreEqual(3, a.PrixDuJury.Count);
            Assert.AreNotEqual(a.PrixDuJury[0].Type, a.PrixDuJury[1].Type);
            Assert.AreNotEqual(a.PrixDuJury[1].Type, a.PrixDuJury[2].Type);
            Assert.AreNotEqual(a.PrixDuJury[0].Type, a.PrixDuJury[2].Type);
            Assert.IsFalse(a.PrixDuJury[0].Secret);
            Assert.IsFalse(a.PrixDuJury[1].Secret);
            Assert.IsTrue(a.PrixDuJury[2].Secret, "le troisième reste caché jusqu'au bilan");
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(a.PrixDuJury[i].Type, b.PrixDuJury[i].Type, "même graine, mêmes prix");
                Assert.That(a.PrixDuJury[i].Points, Is.InRange(350, 500));
            }
            Assert.AreEqual(0, Outils.PetiteVille().PrixDuJury.Count, "option éteinte : pas de jury");
        }

        [Test]
        public void LesPrixNeComptentQuUneFoisLeMandatClos()
        {
            Ville v = VilleAvecJury(3);
            v.ImposerLesPrix(TypePrix.VillePietonne, TypePrix.ALEcoute, TypePrix.Ponctualite);
            Outils.Tours(v, 3);
            v.Rues.AuTravailAPied = 80;
            v.Rues.AuTravailEnVoiture = 20;
            v.Rues.Pointages = 100;
            v.Rues.Retards = 30;
            int avant = v.CalculerScore().Total;
            Assert.AreEqual(0, v.CalculerScore().PointsJury);

            v.CloreLeMandat();
            Score s = v.CalculerScore();
            Assert.IsTrue(v.PrixDuJury[0].Obtenu, v.PrixDuJury[0].Mesure);
            Assert.IsFalse(v.PrixDuJury[1].Obtenu, "aucune demande tenue");
            Assert.IsFalse(v.PrixDuJury[2].Obtenu, "30 % de retards");
            StringAssert.Contains("80 %", v.PrixDuJury[0].Mesure);
            Assert.AreEqual(450, s.PointsJury);
            Assert.AreEqual(1, s.PrixObtenus);
            Assert.AreEqual(avant + 450, s.Total);
        }

        [Test]
        public void UneVillePietonneA65PourCentNeSuffitPas()
        {
            Ville v = VilleAvecJury(3);
            v.ImposerLesPrix(TypePrix.VillePietonne);
            v.Rues.AuTravailAPied = 65;
            v.Rues.AuTravailEnVoiture = 35;
            string mesure;
            Assert.IsFalse(v.Merite(v.PrixDuJury[0], out mesure), "il faut plus de 65 %");
            v.Rues.AuTravailAPied = 66;
            v.Rues.AuTravailEnVoiture = 34;
            Assert.IsTrue(v.Merite(v.PrixDuJury[0], out mesure));
        }

        [Test]
        public void LHistoriqueGardeUnPointParMois()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 6);
            Assert.AreEqual(6, v.HistoriquePopulation.Count);
            Assert.AreEqual(6, v.HistoriqueBonheur.Count);
            Assert.AreEqual(v.Population, v.HistoriquePopulation[5]);
            Assert.AreEqual(v.Argent, v.HistoriqueArgent[5]);
        }

        [Test]
        public void LaTraceDUnePartieSeRelitTelleQuelle()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 4);
            string chemin = Fantome.Chemin(Path.Combine(Path.GetTempPath(), "cityshowdown-tests"), ModeDeJeu.Sprint, 42);
            v.Trace(1234).Sauver(chemin);
            Fantome f = Fantome.Charger(chemin);
            File.Delete(chemin);
            Assert.IsNotNull(f);
            Assert.AreEqual(1234, f.Score);
            Assert.AreEqual(4, f.Population.Count);
            Assert.AreEqual(v.HistoriquePopulation[3], f.Population[3]);
            Assert.AreEqual(v.HistoriqueBonheur[3], f.Bonheur[3], 0.06f);
            Assert.IsNull(Fantome.Charger(chemin), "pas de fichier, pas de fantôme");
        }

        [Test]
        public void LaGazetteRaconteLaPartie()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 5);
            Habitant h = new Habitant { Nom = "Claire D.", Cle = "claire", Classe = ClasseSocial.ouvriere, Histoire = "a déménagé au mois 4", Arrivee = 1, Demenagements = 3, Greves = 2, Evenements = 2 };
            v.Registre.Habitants.Add(h);
            v.Rues.Trajets = 10;
            v.Rues.TrajetsBloques = 1;

            Gazette g = v.RedigerLaGazette();
            StringAssert.Contains(Texte.Nombre(v.Population), g.Chapeau);
            StringAssert.Contains("Claire D.", g.TitreDuPortrait);
            StringAssert.Contains("3 déménagements", g.Portrait);
            StringAssert.Contains("2 grèves", g.Portrait);
            Assert.AreEqual(90, g.Fluidite);
            Assert.IsFalse(g.CirculationExemplaire);

            v.Rues.TrajetsBloques = 0;
            Assert.IsTrue(v.RedigerLaGazette().CirculationExemplaire);
        }
    }
}
