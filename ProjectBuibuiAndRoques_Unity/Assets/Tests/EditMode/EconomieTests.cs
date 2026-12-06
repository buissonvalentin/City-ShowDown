using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    public class EmploiTests
    {
        [Test]
        public void LesHabitantsOccupentLesPostesDeLeurClasse()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 30);
            // Compagnies, ferme et usine offrent plus de 100 postes pour 48 habitants.
            Assert.AreEqual(0, v.PersonneChomage);
            // La main-d'œuvre manque : elle se partage entre les employeurs, chacun selon ses postes.
            // 30 ouvriers pour 96 postes ouvriers (eau 20, éoliennes 20, ferme 6, usine 50).
            CompagnieEau eau = (CompagnieEau)v.Map.RecupererAmenagement(Outils.YRue - 1, 1);
            Usine usine = (Usine)v.Map.RecupererAmenagement(Outils.YRue - 1, 11);
            Assert.AreEqual(20 * 30 / 96f, eau.NbrEmployeActuelOuvriere, 1f);
            Assert.AreEqual(50 * 30 / 96f, usine.NbrEmployeActuelOuvriere, 1f);
            // L'usine, construite en dernier, a sa part comme les autres.
            Assert.Greater(usine.CoefOccupation, 0.2f);
            int ouvriers = 0, moyens = 0, aises = 0;
            foreach (Amenagement a in v.Amenagements)
            {
                IEmployable e = a as IEmployable;
                if (e == null) continue;
                ouvriers += e.NbrEmployeActuelOuvriere;
                moyens += e.NbrEmployeActuelMoyenne;
                aises += e.NbrEmployeActuelAise;
                Assert.LessOrEqual(e.NbrEmployeActuelOuvriere, e.NbrEmployeMaxOuvriere);
            }
            Assert.AreEqual(v.PopulationOuvriere, ouvriers, "chaque ouvrier a un poste, et un seul");
            Assert.AreEqual(v.PopulationMoyenne, moyens);
            Assert.AreEqual(v.PopulationAisee, aises);
        }

        [Test]
        public void QuandLesPostesSuffisentChaqueEmployeurEstAuComplet()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Tous Allo", 1);
            Outils.AuDessus(v, "Parc Eolienne", 5);
            Outils.AuDessus(v, "Ferme Bio", 7);
            for (int i = 0; i < 4; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);   // 360 ouvriers pour 46 postes
            Outils.Tours(v, 60);
            CompagnieEau eau = (CompagnieEau)v.Map.RecupererAmenagement(Outils.YRue - 1, 1);
            Assert.AreEqual(eau.NbrEmployeMaxOuvriere, eau.NbrEmployeActuelOuvriere);
            Assert.AreEqual(v.PopulationOuvriere - 46, v.PersonneChomageOuvriere);
        }

        [Test]
        public void SansEmployeurToutLeMondeEstAuChomage()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            Outils.EnDessous(v, "Résidence Ouvrière", 1);
            v.Tour();
            Assert.Greater(v.Population, 0);
            Assert.AreEqual(v.Population, v.PersonneChomage);
            Assert.AreEqual(v.PopulationOuvriere, v.PersonneChomageOuvriere);
        }

        [Test]
        public void UneUsineIsoleeNembauchePas()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            Outils.EnDessous(v, "Résidence Ouvrière", 1);
            Usine usine = (Usine)Catalogue.Creer("Usine De recyclage", 80, 80);
            v.PlacerUnAmenagement(usine);
            v.Tour();
            Assert.AreEqual(0, usine.NbrEmployeActuelOuvriere);
            Assert.AreEqual(v.Population, v.PersonneChomage);
        }

        [Test]
        public void TropDImpotSurLesEntreprisesReduitLEmbauche()
        {
            Ville v = Outils.VilleVide();
            Assert.AreEqual(1f, v.FacteurEmbauche, "au taux de départ, tous les postes sont ouverts");
            v.CoefImpotEntreprise = Equilibrage.SeuilImpotEntreprise + 10f;
            Assert.AreEqual(1f - 10f * Equilibrage.EmbauchePerdueParPointImpot, v.FacteurEmbauche, 0.0001f);
            v.CoefImpotEntreprise = 100f;
            Assert.AreEqual(0f, v.FacteurEmbauche, "jamais négatif");
        }

        [Test]
        public void LesBureauxSeRemplissentPeuAPeu()
        {
            Ville v = Outils.PetiteVille();
            Bureau bureau = (Bureau)Outils.AuDessus(v, "Grand Bureau", 20);
            Assert.AreEqual(0, bureau.PlacesOccupees);
            Outils.Tours(v, 3);
            int apresTrois = bureau.PlacesOccupees;
            Outils.Tours(v, 30);
            Assert.Greater(apresTrois, 0);
            Assert.Greater(bureau.PlacesOccupees, apresTrois);
            Assert.LessOrEqual(bureau.PlacesOccupees, bureau.MaxPlacesDisponible);
            Assert.AreEqual(bureau.MaxPlacesDisponible - bureau.PlacesOccupees, bureau.PlacesDisponible);
        }

        [Test]
        public void LesEntreprisesFuientLesBureauxSurtaxes()
        {
            Ville v = Outils.PetiteVille();
            Bureau bureau = (Bureau)Outils.AuDessus(v, "Grand Bureau", 20);
            Outils.Tours(v, 40);
            int avant = bureau.PlacesOccupees;
            v.CoefImpotEntreprise = 40f;
            Outils.Tours(v, 40);
            Assert.Less(bureau.PlacesOccupees, avant);
        }
    }

    public class TauxImpotTests
    {
        [Test]
        public void LesTauxSontBornesEntre0Et100()
        {
            Ville v = Outils.VilleVide();
            v.CoefImpotAisee = -5f;
            v.CoefImpotMoyenne = 150f;
            v.CoefImpotOuvriere = 42f;
            Assert.AreEqual(0f, v.CoefImpotAisee);
            Assert.AreEqual(100f, v.CoefImpotMoyenne);
            Assert.AreEqual(42f, v.CoefImpotOuvriere);
        }

        [Test]
        public void LesTauxDeDepartSontCeuxDeLaMaquette()
        {
            Ville v = Outils.VilleVide();
            Assert.AreEqual(15f, v.CoefImpotAisee);
            Assert.AreEqual(12f, v.CoefImpotMoyenne);
            Assert.AreEqual(10f, v.CoefImpotOuvriere);
        }
    }

    public class BonheurTests
    {
        [Test]
        public void UneVilleBienEquipeeEstHeureuse()
        {
            Ville v = Outils.PetiteVille();
            Outils.AuDessus(v, "Ecole", 20);
            Outils.AuDessus(v, "Le Buisson", 30);
            Outils.Tours(v, 30);
            Assert.Greater(v.Bonheur, 85f);
            Assert.LessOrEqual(v.Bonheur, 100f);
        }

        [Test]
        public void SansCultureNiTourismeLeBonheurPlafonne()
        {
            // Eau, électricité, nourriture et plein emploi ne font que 65 points sur 100.
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 30);
            Assert.Greater(v.Bonheur, Equilibrage.BonheurMinPourArriver);
            Assert.Less(v.Bonheur, 72f);
        }

        [Test]
        public void LeBonheurResteEntre0Et100()
        {
            Ville v = Outils.PetiteVille();
            v.CoefImpotAisee = 100f;
            v.CoefImpotMoyenne = 100f;
            v.CoefImpotOuvriere = 100f;
            Outils.Tours(v, 3);
            Assert.GreaterOrEqual(v.BonheurAisee, 0f);
            Assert.GreaterOrEqual(v.BonheurMoyenne, 0f);
            Assert.GreaterOrEqual(v.BonheurOuvriere, 0f);
            Assert.GreaterOrEqual(v.Bonheur, 0f);
        }

        [Test]
        public void AugmenterLesImpotsRendMoinsHeureux()
        {
            Ville temoin = Outils.PetiteVille();
            Ville taxee = Outils.PetiteVille();
            Outils.Tours(temoin, 20);
            Outils.Tours(taxee, 20);
            taxee.CoefImpotOuvriere += 5f;
            temoin.Tour();
            taxee.Tour();
            Assert.AreEqual(temoin.BonheurOuvriere - 5f * Equilibrage.BonheurPerduParPointImpot, taxee.BonheurOuvriere, 0.01f);
            Assert.AreEqual(temoin.BonheurAisee, taxee.BonheurAisee, 0.01f, "les autres classes ne sont pas touchées");
        }

        [Test]
        public void BaisserLesImpotsRendUnPeuPlusHeureuxMaisPasSansLimite()
        {
            Ville temoin = Outils.PetiteVille();
            Ville genereuse = Outils.PetiteVille();
            // Sans la ferme, le bonheur reste loin du maximum et l'écart est mesurable.
            temoin.SupprimerAmenagement(temoin.Map.RecupererAmenagement(Outils.YRue - 1, 7));
            genereuse.SupprimerAmenagement(genereuse.Map.RecupererAmenagement(Outils.YRue - 1, 7));
            genereuse.CoefImpotOuvriere = 0f;
            temoin.Tour(); genereuse.Tour();
            temoin.Tour(); genereuse.Tour();
            float gain = genereuse.BonheurOuvriere - temoin.BonheurOuvriere;
            Assert.Greater(gain, 0f);
            Assert.LessOrEqual(gain, Equilibrage.BonheurGagneImpotMax + 0.01f);
        }

        [Test]
        public void LaPenurieDEauEffondreLeBonheur()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 20);
            float avant = v.Bonheur;
            v.SupprimerAmenagement(v.Map.RecupererAmenagement(Outils.YRue - 1, 1));   // Tous Allo
            v.Tour();
            Assert.Less(v.Bonheur, avant / 2f + 1f, "moins d'eau que la moitié du besoin : bonheur divisé par deux");
        }

        [Test]
        public void LeChomageRendMalheureux()
        {
            // 120 logements ouvriers : avec l'usine il y a 96 postes ouvriers, sans elle seulement 46.
            Ville avecEmploi = Outils.PetiteVille();
            Ville sansEmploi = Outils.PetiteVille();
            Outils.EnDessous(avecEmploi, "Immeuble d'Ouvriers", 10);
            Outils.EnDessous(sansEmploi, "Immeuble d'Ouvriers", 10);
            sansEmploi.SupprimerAmenagement(sansEmploi.Map.RecupererAmenagement(Outils.YRue - 1, 11));   // usine
            for (int i = 0; i < 40; i++) { avecEmploi.Tour(); sansEmploi.Tour(); }
            Assert.Greater(sansEmploi.PopulationOuvriere, 46, "plus d'ouvriers que de postes");
            float tauxSans = (float)sansEmploi.PersonneChomageOuvriere / sansEmploi.PopulationOuvriere;
            float tauxAvec = (float)avecEmploi.PersonneChomageOuvriere / avecEmploi.PopulationOuvriere;
            Assert.Greater(tauxSans, tauxAvec);
            Assert.Less(sansEmploi.BonheurOuvriere, avecEmploi.BonheurOuvriere);
        }

        [Test]
        public void LaCultureEtLeTourismeComptent()
        {
            Ville simple = Outils.PetiteVille();
            Ville cultivee = Outils.PetiteVille();
            Outils.AuDessus(cultivee, "Ecole", 20);
            Outils.AuDessus(cultivee, "Le Buisson", 30);
            for (int i = 0; i < 10; i++) { simple.Tour(); cultivee.Tour(); }
            Assert.AreEqual(0f, simple.Culture);
            Assert.AreEqual(100f, cultivee.Culture, "une école suffit largement pour 48 habitants");
            Assert.Greater(cultivee.Attractivite, simple.Attractivite);
            Assert.Greater(cultivee.Bonheur, simple.Bonheur);
        }
    }

    public class FinancesTests
    {
        [Test]
        public void UneVilleVideNeGagneNiNePerdRien()
        {
            Ville v = Outils.VilleVide(5000000f);
            Outils.Tours(v, 10);
            Assert.AreEqual(0f, v.Revenu);
            Assert.AreEqual(5000000f, v.Argent);
        }

        [Test]
        public void LEntretienEstDuMemeSansRoute()
        {
            Ville v = Outils.VilleVide(5000000f);
            Batiment ecole = (Batiment)Catalogue.Creer("Ecole", 60, 60);
            v.PlacerUnAmenagement(ecole);
            float apresAchat = v.Argent;
            v.Tour();
            Assert.AreEqual(-ecole.CoutMensuel, v.Revenu);
            Assert.AreEqual(apresAchat - ecole.CoutMensuel, v.Argent);
        }

        [Test]
        public void LeRevenuEstAjouteALArgentAChaqueTour()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 10);
            float avant = v.Argent;
            v.Tour();
            // L'argent est un nombre flottant : à 100 millions, sa précision est de 8.
            Assert.AreEqual(avant + v.Revenu, v.Argent, 16f);
        }

        [Test]
        public void SeulsLesHabitantsQuiTravaillentPaientLImpot()
        {
            // Deux villes identiques, l'une sans employeur : elle ne touche aucun impôt sur le revenu.
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            Batiment residence = (Batiment)Outils.EnDessous(v, "Résidence Ouvrière", 1);
            v.Tour();
            Assert.Greater(v.Population, 0);
            Assert.AreEqual(-residence.CoutMensuel, v.Revenu, "que des chômeurs : seul l'entretien compte");
        }

        [Test]
        public void MonterUnImpotAugmenteLeRevenu()
        {
            Ville temoin = Outils.PetiteVille();
            Ville taxee = Outils.PetiteVille();
            Outils.Tours(temoin, 30);
            Outils.Tours(taxee, 30);
            taxee.CoefImpotOuvriere += 1f;
            taxee.CalculRevenu();
            temoin.CalculRevenu();
            float attendu = taxee.PopulationOuvriere * Equilibrage.SalaireOuvriere / 100f;
            Assert.AreEqual(attendu, taxee.Revenu - temoin.Revenu, 1f);
        }

        [Test]
        public void ProduireTropCouteDeLArgent()
        {
            // Le surplus est bradé à l'export, sous son coût de production.
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 30);
            Primaire ferme = (Primaire)v.Map.RecupererAmenagement(Outils.YRue - 1, 7);

            ferme.NourritureProduite = v.Population;   // juste le besoin
            v.CalculRessourcesProduite();
            v.CalculRevenu();
            float ajuste = v.Revenu;

            ferme.NourritureProduite = ferme.ProductionMax;
            v.CalculRessourcesProduite();
            v.CalculRevenu();
            Assert.Less(v.Revenu, ajuste);
        }

        [Test]
        public void UnCommerceRapporteSeulementSIlADesClients()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            Commercant cafe = (Commercant)Outils.AuDessus(v, "Caffe", 1);
            v.Tour();
            Assert.AreEqual(0, cafe.ProduitVendu, "personne en ville");

            Ville habitee = Outils.PetiteVille();
            Commercant cafe2 = (Commercant)Outils.AuDessus(habitee, "Caffe", 20);
            Outils.Tours(habitee, 30);
            Assert.Greater(cafe2.ProduitVendu, 0);
        }

        [Test]
        public void UnPrixTropEleveFaitFuirLesClients()
        {
            Ville v = Outils.PetiteVille();
            Commercant cafe = (Commercant)Outils.AuDessus(v, "Caffe", 20);
            Outils.Tours(v, 30);
            int ventesNormales = cafe.ProduitVendu;
            cafe.PrixVente = cafe.PrixOptimal * 2f;
            v.Tour();
            Assert.AreEqual(0, cafe.ProduitVendu, "au double du prix optimal, plus personne n'achète");
            Assert.Greater(ventesNormales, 0);
        }

        [Test]
        public void LePrixOptimalDUnCommerceEstStable()
        {
            Commercant cafe = (Commercant)Catalogue.Creer("Caffe");
            Assert.GreaterOrEqual(cafe.PrixOptimal, 20);
            Assert.Less(cafe.PrixOptimal, 40);
            Assert.LessOrEqual(cafe.PrixVente, cafe.PrixOptimal, "le prix de départ ne fait pas fuir les clients");
        }
    }
}
