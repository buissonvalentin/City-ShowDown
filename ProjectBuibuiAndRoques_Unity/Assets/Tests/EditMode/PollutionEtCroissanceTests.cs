using System;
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
        public void UneFermeSansPersonnelNeDonneQueLaMoitie()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            Primaire ferme = (Primaire)Outils.AuDessus(v, "Ferme Bio", 1);
            ferme.NourritureProduite = 1000;
            v.CalculRessourcesProduite();
            Assert.AreEqual(1000 * Equilibrage.RendementSansPersonnel, v.NourritureProduite, 0.5f);
            Assert.AreEqual(Equilibrage.RendementSansPersonnel, v.Rendement(ferme), 0.001f);
        }

        [Test]
        public void UneFermeBienPourvueDonneTout()
        {
            // Une ville sans usine : les ouvriers vont à la compagnie des eaux, aux éoliennes, puis à la ferme.
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Outils.AuDessus(v, "Tous Allo", 1);
            Outils.AuDessus(v, "Parc Eolienne", 5);
            Outils.AuDessus(v, "Ferme Bio", 7);
            for (int i = 0; i < 3; i++) Outils.EnDessous(v, "Résidence Ouvrière", 1 + i);
            Outils.Tours(v, 60);
            foreach (Amenagement a in v.Amenagements)
            {
                Primaire ferme = a as Primaire;
                if (ferme == null) continue;
                int postes = ferme.NbrEmployeMaxAise + ferme.NbrEmployeMaxMoyenne + ferme.NbrEmployeMaxOuvriere;
                int presents = ferme.NbrEmployeActuelAise + ferme.NbrEmployeActuelMoyenne + ferme.NbrEmployeActuelOuvriere;
                float attendu = Equilibrage.RendementSansPersonnel + (1f - Equilibrage.RendementSansPersonnel) * presents / postes;
                Assert.AreEqual(attendu, v.Rendement(ferme), 0.01f, "eau couverte : seul le personnel compte");
                Assert.Greater(presents, 0);
            }
        }

        [Test]
        public void LesEoliennesSuiventLeVent()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            Amenagement eoliennes = Outils.AuDessus(v, "Parc Eolienne", 1);
            float min = 1f, max = 0f;
            for (int i = 0; i < 40; i++)
            {
                v.Tour();
                float r = v.Rendement(eoliennes);
                Assert.GreaterOrEqual(r, Equilibrage.ProductionEolienneMin - 0.001f);
                Assert.LessOrEqual(r, 1.001f);
                min = Math.Min(min, r);
                max = Math.Max(max, r);
                Assert.AreEqual(v.ProductionReelle(eoliennes), v.EnergieProduite, 1f);
            }
            Assert.Greater(max - min, 0.2f, "le vent change d'un mois à l'autre");
        }

        [Test]
        public void ToutesLesRoutesSatureesPassentEnAvenueDUnGeste()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 10);
            foreach (Amenagement a in v.Amenagements)
            {
                Route r = a as Route;
                if (r != null && !r.EstSortie) r.Capacite = 0.5f;
            }
            v.Tour();
            DevisRoute devis = Reseau.DevisDesRoutesSaturees(v);
            Assert.Greater(devis.ARemplacer.Count, 0);
            Assert.AreEqual(0, devis.Nouvelles.Count);
            Assert.AreEqual(devis.ARemplacer.Count * Catalogue.Creer("Avenue").Prix, devis.Cout);
            int nombre = devis.ARemplacer.Count;
            Assert.AreEqual(nombre, Reseau.Construire(v, devis).Count);
            v.Tour();
            Assert.AreEqual(0, Reseau.DevisDesRoutesSaturees(v).ARemplacer.Count);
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
