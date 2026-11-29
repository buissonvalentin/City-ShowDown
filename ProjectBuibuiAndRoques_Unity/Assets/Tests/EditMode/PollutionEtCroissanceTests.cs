using System.Collections.Generic;
using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    /// <summary>Mairie unique, consommation des activités, pollution, et diagnostic de ce qui freine la ville.</summary>
    public class PollutionEtCroissanceTests
    {
        [Test]
        public void UneSeuleMairieParVille()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Outils.AuDessus(v, "Merry Chrismas", 1);
            float argent = v.Argent;

            Amenagement seconde = Catalogue.Creer("Merry Chrismas", 6, Outils.YRue - 4);
            StringAssert.Contains("mairie", v.RaisonDuRefus(seconde));
            Assert.IsFalse(v.PlacerUnAmenagement(seconde));
            Assert.AreEqual(1, v.NombreDeMairies);
            Assert.AreEqual(argent, v.Argent, "une pose refusée ne coûte rien");
        }

        [Test]
        public void UneMairieDemolieSeReconstruit()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Amenagement mairie = Outils.AuDessus(v, "Merry Chrismas", 1);
            v.SupprimerAmenagement(mairie);
            Assert.IsNull(v.RaisonDuRefus(Catalogue.Creer("Merry Chrismas", 6, Outils.YRue - 4)));
        }

        [Test]
        public void LaRaisonDuRefusDitCeQuiBloque()
        {
            Ville pauvre = Outils.VilleVide(1000f);
            StringAssert.Contains("argent", pauvre.RaisonDuRefus(Catalogue.Creer("Ferme Bio", 5, 5)));

            Ville v = Outils.VilleVide();
            Outils.Rue(v, 5);
            StringAssert.Contains("occupé", v.RaisonDuRefus(Catalogue.Creer("maison d'ouvrier", 2, Outils.YRue)));
            Assert.IsNull(v.RaisonDuRefus(Catalogue.Creer("maison d'ouvrier", 2, Outils.YRue + 1)));
        }

        [Test]
        public void LesFermesConsommentDeLEau()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            Primaire ferme = (Primaire)Outils.AuDessus(v, "Ferme Bio", 1);
            ferme.NourritureProduite = 800;
            v.CalculRessourcesConsomme();
            Assert.AreEqual(800 * Equilibrage.EauParNourriture, v.EauConsomme, 0.01f);
        }

        [Test]
        public void LesPostesDeTravailConsommentDeLElectricite()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            Usine usine = (Usine)Outils.AuDessus(v, "Usine De recyclage", 1);
            int postes = usine.NbrEmployeMaxAise + usine.NbrEmployeMaxMoyenne + usine.NbrEmployeMaxOuvriere;
            v.CalculRessourcesConsomme();
            Assert.AreEqual(postes * Equilibrage.EnergieParPoste, v.EnergieConsomme, 0.01f);
            Assert.AreEqual(postes * Equilibrage.EauParPosteUsine, v.EauConsomme, 0.01f);
        }

        [Test]
        public void UnBatimentNonRelieNeConsommeRien()
        {
            Ville v = Outils.VilleVide();
            Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Usine De recyclage", 60, 60)));
            v.CalculRessourcesConsomme();
            Assert.AreEqual(0f, v.EnergieConsomme);
            Assert.AreEqual(0f, v.EauConsomme);
        }

        [Test]
        public void LesEoliennesNeConsommentPasDEauLesCentralesSi()
        {
            Assert.AreEqual(0f, Ville.EauConsommeePar(Catalogue.Creer("Parc Eolienne")));
            CompagnieElectricite charbon = (CompagnieElectricite)Catalogue.Creer("Centrale à Charbon");
            charbon.EnergieProduite = charbon.ProductionMax;
            Assert.Greater(Ville.EauConsommeePar(charbon), 0f);
        }

        [Test]
        public void LaCentraleACharbonPollueLesEoliennesNon()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Outils.AuDessus(v, "Parc Eolienne", 1);
            v.Tour();
            Assert.AreEqual(0f, v.Pollution);

            Outils.AuDessus(v, "Centrale à Charbon", 3);
            v.Tour();
            Assert.AreEqual(30f, v.Emissions);
            Assert.AreEqual(30f, v.Pollution, 0.01f, "ville vide : aucune dilution");
        }

        [Test]
        public void LesForetsAbsorbentLaPollution()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Outils.AuDessus(v, "Centrale à Charbon", 1);
            Outils.AuDessus(v, "Foret", 5);
            Outils.AuDessus(v, "Foret", 7);
            v.Tour();
            Assert.AreEqual(18f, v.Emissions);
        }

        [Test]
        public void LaPollutionNeDescendPasSousZero()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Outils.AuDessus(v, "Foret", 1);
            v.Tour();
            Assert.AreEqual(0f, v.Pollution);
        }

        [Test]
        public void UneGrandeVilleDilueSaPollution()
        {
            Ville v = Outils.PetiteVille();
            Outils.AuDessus(v, "Centrale à Charbon", 20);
            Outils.Tours(v, 20);
            Assert.Greater(v.Population, 0);
            Assert.AreEqual(v.Emissions / (1f + v.Population / Equilibrage.PopulationDeDilution), v.Pollution, 0.01f);
            Assert.Less(v.Pollution, v.Emissions);
        }

        [Test]
        public void LaPollutionBaisseLeBonheur()
        {
            Ville propre = Outils.PetiteVille();
            Ville polluee = Outils.PetiteVille();
            Outils.AuDessus(polluee, "Centrale à Charbon", 20);
            Outils.Tours(propre, 10);
            Outils.Tours(polluee, 10);
            Assert.Less(polluee.Bonheur, propre.Bonheur);
        }

        [Test]
        public void LeDetailDuBonheurRedonneLeBonheur()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 15);
            float somme = 0;
            foreach (Ville.FacteurBonheur f in v.DetailBonheur()) somme += f.Points;
            Assert.AreEqual(v.Bonheur, somme, 1f, "sans loi ni pénurie grave, les facteurs s'additionnent");
        }

        [Test]
        public void SansLogementLeFreinEstLeLogement()
        {
            Ville v = Outils.VilleVide();
            List<string> freins = v.FreinsCroissance();
            Assert.AreEqual(1, freins.Count);
            StringAssert.Contains("logement", freins[0]);
        }

        [Test]
        public void UneVillePleineSignaleSesLogementsPleins()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 80);
            Assert.AreEqual(v.CapaciteLogement, v.Population, "la petite ville finit par se remplir");
            Assert.AreEqual(0, v.VariationPopulation);
            Assert.IsTrue(v.FreinsCroissance().Exists(f => f.Contains("pleins")));
        }

        [Test]
        public void DesImpotsTropLourdsSontDesignesCommeFrein()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 10);
            v.CoefImpotOuvriere = Equilibrage.SeuilImpotOuvriere + 12f;
            Outils.Tours(v, 3);
            Assert.IsTrue(v.FreinsCroissance().Exists(f => f.Contains("ouvrière") && f.Contains("impôts")));
        }

        [Test]
        public void LaVariationDePopulationSuitLesArrivees()
        {
            Ville v = Outils.PetiteVille();
            v.Tour();
            int avant = v.Population;
            v.Tour();
            Assert.AreEqual(v.Population - avant, v.VariationPopulation);
        }
    }
}
