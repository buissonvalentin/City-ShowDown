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

        /// <summary>Ce qu'un bâtiment apporte, pour le comparer à ceux de sa famille : places, culture, attrait, emplois.</summary>
        static bool Apport(Amenagement a, out string famille, out int apport)
        {
            famille = null; apport = 0;
            foreach (string propriete in new[] { "NiveauCulture", "ImpactTourisme", "CapaciteMax" })
            {
                if (a.GetType().Name != "Culture" && a.GetType().Name != "Tourisme" && !(a is Logement)) continue;
                System.Reflection.PropertyInfo p = a.GetType().GetProperty(propriete, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
                if (p == null) continue;
                famille = a.GetType().Name + (a is Logement ? " " + ((Logement)a).Classe : "");
                apport = (int)p.GetValue(a, null);
                return true;
            }
            if (a.GetType().Name == "Commercant")
            {
                famille = "Commercant";
                foreach (string propriete in new[] { "NbrEmployeMaxOuvriere", "NbrEmployeMaxMoyenne", "NbrEmployeMaxAise" })
                    apport += (int)a.GetType().GetProperty(propriete).GetValue(a, null);
                return true;
            }
            return false;
        }

        [Test]
        public void AucunBatimentNEstInutile()
        {
            // Un bâtiment est inutile si un autre de sa famille apporte au moins autant en étant
            // au plus aussi cher, aussi coûteux, aussi grand, aussi sale et aussi tardif — et mieux sur un point.
            foreach (string nomA in Catalogue.Noms)
            {
                Amenagement a = Catalogue.Creer(nomA);
                string familleA; int apportA;
                if (!Apport(a, out familleA, out apportA)) continue;
                Assert.Greater(apportA, 0, nomA + " n'apporte rien");
                foreach (string nomB in Catalogue.Noms)
                {
                    Amenagement b = Catalogue.Creer(nomB);
                    string familleB; int apportB;
                    if (nomA == nomB || !Apport(b, out familleB, out apportB) || familleA != familleB) continue;
                    int coutA = ((Batiment)a).CoutMensuel, coutB = ((Batiment)b).CoutMensuel;
                    bool auMoinsAussiBien = apportB >= apportA && b.Prix <= a.Prix && coutB <= coutA && b.Taille <= a.Taille && b.Pollution <= a.Pollution && b.Niveau <= a.Niveau;
                    bool mieux = apportB > apportA || b.Prix < a.Prix || coutB < coutA || b.Taille < a.Taille || b.Pollution < a.Pollution || b.Niveau < a.Niveau;
                    Assert.IsFalse(auMoinsAussiBien && mieux, nomA + " ne sert à rien : " + nomB + " fait au moins aussi bien partout");
                }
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
            // Son entrée regarde vers le nord, là où passera la rue.
            ferme.Rotation = new UnityEngine.Vector3(0, 180, 0);
            v.PlacerUnAmenagement(ferme);
            Assert.IsFalse(ferme.EstConnecte);
            Outils.Rue(v, 5);
            Assert.IsFalse(ferme.EstConnecte, "la rue longe la ferme mais n'arrive pas encore devant son entrée");
            Outils.Rue(v, 7);
            Assert.IsTrue(ferme.EstConnecte);
        }

        [Test]
        public void LEntreeDoitDonnerSurLaRoute()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 12);
            // Un cinéma de trois cases de large, au-dessus de la rue, qui lui tourne le dos (sa porte est au milieu de sa façade).
            Amenagement usine = Catalogue.Creer("Cinéma", 4, Outils.YRue - 3);
            Assert.IsTrue(v.PlacerUnAmenagement(usine));
            Assert.IsFalse(usine.EstConnecte, "son entrée est au sud, la rue est au nord");

            // Un quart de tour à la fois : elle n'est reliée que lorsque l'entrée regarde la rue.
            int reliee = 0;
            for (int i = 0; i < 4; i++)
            {
                v.Tourner(usine);
                if (usine.EstConnecte)
                {
                    reliee++;
                    Assert.AreEqual(Cote.Nord, usine.CoteSurLaCarte(usine.Entrees[0]));
                }
            }
            Assert.AreEqual(1, reliee);

            // Se tourner toute seule vers la rue donne le même résultat.
            usine.Rotation = UnityEngine.Vector3.zero;
            Assert.IsTrue(v.OrienterVersLaRoute(usine));
            Assert.AreEqual(Cote.Nord, usine.CoteSurLaCarte(usine.Entrees[0]));
            Assert.AreEqual(1, usine.CasesDevant(usine.Entrees[0]).Count, "largeur impaire : une seule case devant la porte");
            Assert.AreEqual(5, usine.CasesDevant(usine.Entrees[0])[0][0], "la case du milieu de la façade");
        }

        [Test]
        public void DeuxEntreesDoiventEtreDesserviesToutesLesDeux()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 12);
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 4, Outils.YRue + 1);   // l'entrée sud donne sur la rue, l'entrée nord sur rien
            ferme.Entrees = new[] { Cote.Sud, Cote.Nord };
            Assert.IsTrue(v.PlacerUnAmenagement(ferme));
            Assert.IsFalse(ferme.EstConnecte, "une seule des deux entrées donne sur la rue");
            Assert.AreEqual(2, ferme.CasesDevant(Cote.Nord).Count, "largeur paire, porte au milieu : les deux cases du milieu");
            Assert.AreEqual(1, ferme.CasesDevant(Cote.Sud).Count, "le portail de la ferme est décalé : une seule case lui fait face");

            // Une seconde rue derrière, reliée à la première par le côté.
            for (int y = Outils.YRue + 1; y <= Outils.YRue + 5; y++) v.PlacerUnAmenagement(Catalogue.Creer("Route", 9, y));
            for (int x = 5; x <= 8; x++) v.PlacerUnAmenagement(Catalogue.Creer("Route", x, Outils.YRue + 5));
            Assert.IsTrue(ferme.EstConnecte);
        }

        [Test]
        public void LaCaseDEntreeSuitLaPorteDuModele()
        {
            // La centrale nucléaire a son portail à 14 unités à droite du milieu de sa façade de 8 cases :
            // c'est la case qui lui fait face qui compte, pas celle du milieu.
            Ville v = Outils.VilleVide();
            Amenagement centrale = Catalogue.Creer("Centrale Nucléaire", 10, 60);
            System.Collections.Generic.List<int[]> cases = centrale.CasesDevant(centrale.Entrees[0]);
            Assert.AreEqual(1, cases.Count);
            Assert.AreEqual(10 + 5, cases[0][0], "(40 + 14) / 10 = 5e case de la façade");
            Assert.AreEqual(59, cases[0][1]);
            // Tournée d'un demi-tour, la porte passe de l'autre côté et le décalage s'inverse.
            centrale.Rotation = new UnityEngine.Vector3(0, 180, 0);
            cases = centrale.CasesDevant(centrale.Entrees[0]);
            Assert.AreEqual(10 + 2, cases[0][0]);
            Assert.AreEqual(68, cases[0][1]);
            float x, z;
            centrale.PointRelatif(0, 14f, 4f, out x, out z);
            Assert.AreEqual(100f + 40f - 14f, x, 0.01f);
            Assert.AreEqual(680f - 4f, z, 0.01f);
        }

        [Test]
        public void AUnCarrefourLeBatimentChoisitUneDesRues()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 12);
            for (int y = Outils.YRue + 1; y <= Outils.YRue + 4; y++) v.PlacerUnAmenagement(Catalogue.Creer("Route", 6, y));
            // Un café d'une case, dans l'angle : la rue au sud (y plus petit), la traverse à l'est.
            Amenagement cafe = Catalogue.Creer("Caffe", 5, Outils.YRue + 1);
            Assert.IsTrue(v.OrienterALaPose(cafe));
            Cote cote = cafe.CoteSurLaCarte(cafe.Entrees[0]);
            Assert.IsTrue(cote == Cote.Sud || cote == Cote.Est);
            Assert.IsTrue(v.PlacerUnAmenagement(cafe));
            Assert.IsTrue(cafe.EstConnecte);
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
            v.OrienterVersLaRoute(bout);
            v.PlacerUnAmenagement(bout);
            Assert.IsTrue(bout.EstConnecte);
        }
    }
}
