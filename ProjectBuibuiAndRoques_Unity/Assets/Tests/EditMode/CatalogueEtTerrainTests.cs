using System;
using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    public class CatalogueTests
    {
        [Test]
        public void TousLesNomsDonnentUnAmenagementCoherent()
        {
            Assert.GreaterOrEqual(Catalogue.Noms.Count, 40);
            foreach (string nom in Catalogue.Noms)
            {
                Amenagement a = Catalogue.Creer(nom);
                Assert.AreEqual(nom, a.Nom, "le nom sert de clé pour retrouver le modèle 3D");
                Assert.Greater(a.Prix, 0, nom);
                Assert.Greater(a.Taille, 0, nom);
                Assert.LessOrEqual(a.Taille, Equilibrage.TailleCarte, nom);
            }
        }

        [Test]
        public void ChaqueAppelCreeUnNouvelExemplaire()
        {
            Amenagement a = Catalogue.Creer("Ferme Bio");
            Amenagement b = Catalogue.Creer("Ferme Bio");
            Assert.AreNotSame(a, b);
            Assert.AreNotEqual(a.IdAmenagement, b.IdAmenagement);
        }

        [Test]
        public void NomInconnuLeveUneException()
        {
            Assert.IsFalse(Catalogue.Contient("Tour Eiffel"));
            Assert.IsFalse(Catalogue.Contient(null));
            Assert.Throws<ArgumentException>(() => Catalogue.Creer("Tour Eiffel"));
            Assert.Throws<ArgumentException>(() => Catalogue.Creer(null));
        }

        [Test]
        public void LesFermesEmploientSurtoutDesOuvriers()
        {
            // Régression : les effectifs aisés et ouvriers étaient inversés à la création des fermes.
            foreach (string nom in new[] { "Ferme Bio", "Ferme t'a Bouc Heu", "Ferme Eau Jé Aime" })
            {
                Primaire ferme = (Primaire)Catalogue.Creer(nom);
                Assert.Greater(ferme.NbrEmployeMaxOuvriere, ferme.NbrEmployeMaxAise, nom);
            }
        }

        [Test]
        public void LaCentraleGardeSaProductionMaximale()
        {
            // Régression : la production maximale de toutes les centrales était écrasée à 10 000.
            CompagnieElectricite centrale = (CompagnieElectricite)Catalogue.Creer("Centrale Nucléaire");
            Assert.AreEqual(4000000, centrale.ProductionMax);
            Assert.AreEqual(2000000, centrale.EnergieProduite, "une compagnie démarre à mi-régime");
        }

        [Test]
        public void LesTroisClassesOntDesLogements()
        {
            int aises = 0, moyens = 0, ouvriers = 0;
            foreach (string nom in Catalogue.Noms)
            {
                Logement l = Catalogue.Creer(nom) as Logement;
                if (l == null) continue;
                Assert.Greater(l.CapaciteMax, 0, nom);
                if (l.Classe == ClasseSocial.aisee) aises++;
                else if (l.Classe == ClasseSocial.moyenne) moyens++;
                else if (l.Classe == ClasseSocial.ouvriere) ouvriers++;
            }
            Assert.Greater(aises, 0);
            Assert.Greater(moyens, 0);
            Assert.Greater(ouvriers, 0);
        }
    }

    public class TerrainTests
    {
        [Test]
        public void UnePlaceLibreEstAcceptee()
        {
            Terrain t = new Terrain(20);
            Assert.IsTrue(t.VerifierPlace(Catalogue.Creer("Ferme Bio", 3, 3)));
        }

        [Test]
        public void HorsDeLaCarteEstRefuse()
        {
            Terrain t = new Terrain(20);
            Assert.IsFalse(t.VerifierPlace(Catalogue.Creer("Ferme Bio", -1, 3)));
            Assert.IsFalse(t.VerifierPlace(Catalogue.Creer("Ferme Bio", 3, -1)));
            Assert.IsFalse(t.VerifierPlace(Catalogue.Creer("Ferme Bio", 17, 3)), "taille 4 : déborde à droite");
            Assert.IsFalse(t.VerifierPlace(Catalogue.Creer("Ferme Bio", 3, 17)), "taille 4 : déborde en bas");
            Assert.IsTrue(t.VerifierPlace(Catalogue.Creer("Ferme Bio", 16, 16)), "tient juste dans le coin");
        }

        [Test]
        public void DeuxBatimentsNePeuventPasSeChevaucher()
        {
            Ville v = Outils.VilleVide();
            Amenagement premier = Catalogue.Creer("Ferme Bio", 10, 10);
            Assert.IsTrue(v.PlacerUnAmenagement(premier));
            Assert.IsFalse(v.Map.VerifierPlace(Catalogue.Creer("Ferme Bio", 13, 13)), "un coin commun suffit");
            Assert.IsTrue(v.Map.VerifierPlace(Catalogue.Creer("Ferme Bio", 14, 10)), "juste à côté");
            Assert.AreSame(premier, v.Map.RecupererAmenagement(13, 13));
            Assert.IsNull(v.Map.RecupererAmenagement(14, 14));
            Assert.IsNull(v.Map.RecupererAmenagement(-1, 500), "hors carte : rien, sans exception");
        }

        [Test]
        public void UnBatimentSansRouteNestPasConnecte()
        {
            Ville v = Outils.VilleVide();
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 50, 50);
            v.PlacerUnAmenagement(ferme);
            Assert.IsFalse(ferme.EstConnecte);
        }

        [Test]
        public void UnBatimentColleALaRouteDeSortieEstConnecte()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            Amenagement ferme = Outils.AuDessus(v, "Ferme Bio", 5);
            Assert.IsTrue(ferme.EstConnecte);
        }

        [Test]
        public void UneRouteIsoleeDeLaSortieNeConnecteRien()
        {
            Ville v = Outils.VilleVide();
            // Tronçon de route qui ne touche pas la sortie
            for (int x = 60; x < 70; x++) v.PlacerUnAmenagement(Catalogue.Creer("Route", x, 80));
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 62, 76);
            v.PlacerUnAmenagement(ferme);
            Assert.IsFalse(ferme.EstConnecte);
        }

        [Test]
        public void UnContactEnDiagonaleNeSuffitPas()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 5);
            // La ferme (taille 4) touche la dernière case de route (5, 41) seulement par un coin.
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 6, Outils.YRue - 4);
            v.PlacerUnAmenagement(ferme);
            Assert.IsFalse(ferme.EstConnecte);
        }

        [Test]
        public void PoserLaRouteApresCoupConnecteLeBatiment()
        {
            Ville v = Outils.VilleVide();
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 5, Outils.YRue - 4);
            v.PlacerUnAmenagement(ferme);
            Assert.IsFalse(ferme.EstConnecte);
            Outils.Rue(v, 5);
            Assert.IsTrue(ferme.EstConnecte);
        }

        [Test]
        public void SupprimerUneRouteCoupeCeQuiEstDerriere()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Amenagement pres = Outils.AuDessus(v, "Ferme Bio", 1);
            Amenagement loin = Outils.AuDessus(v, "Ferme Bio", 15);
            Assert.IsTrue(loin.EstConnecte);

            v.SupprimerAmenagement(v.Map.RecupererAmenagement(Outils.YRue, 10));

            Assert.IsTrue(pres.EstConnecte, "côté sortie : toujours relié");
            Assert.IsFalse(loin.EstConnecte, "au-delà de la coupure : isolé");
        }

        [Test]
        public void SupprimerUnBatimentLibereToutesSesCases()
        {
            Ville v = Outils.VilleVide();
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 10, 10);
            v.PlacerUnAmenagement(ferme);
            v.SupprimerAmenagement(ferme);
            for (int y = 10; y < 14; y++)
                for (int x = 10; x < 14; x++)
                    Assert.IsNull(v.Map.RecupererAmenagement(y, x));
            Assert.IsFalse(v.Amenagements.Contains(ferme));
            Assert.DoesNotThrow(() => v.SupprimerAmenagement(null));
        }

        [Test]
        public void UnGrandReseauRoutierNeFaitPasDeborderLaPile()
        {
            // Régression : l'ancien parcours était récursif, une longue route le faisait planter.
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 119);
            for (int y = 0; y < Equilibrage.TailleCarte; y++)
                if (v.Map.RecupererAmenagement(y, 119) == null)
                    v.PlacerUnAmenagement(Catalogue.Creer("Route", 119, y));
            Amenagement bout = Catalogue.Creer("Petit parc", 118, 0);
            v.PlacerUnAmenagement(bout);
            Assert.IsTrue(bout.EstConnecte);
        }
    }
}
