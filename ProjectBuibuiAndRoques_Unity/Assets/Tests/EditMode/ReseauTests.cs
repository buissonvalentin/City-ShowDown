using System.Collections.Generic;
using NUnit.Framework;
using ProjectRoquesAndBuiBui;
using UnityEngine;

namespace CityShowdown.Tests
{
    /// <summary>Tracé des routes au glisser et itinéraires des voitures.</summary>
    public class ReseauTests
    {
        static readonly Vector2Int Sortie = new Vector2Int(Ville.SortieX, Ville.SortieY);

        [Test]
        public void UnTraceAligneEstUneLigneDroite()
        {
            List<Vector2Int> cases = Reseau.TraceEnEquerre(new Vector2Int(3, 5), new Vector2Int(8, 5));
            Assert.AreEqual(6, cases.Count);
            Assert.AreEqual(new Vector2Int(3, 5), cases[0]);
            Assert.AreEqual(new Vector2Int(8, 5), cases[5]);
            foreach (Vector2Int c in cases) Assert.AreEqual(5, c.y);
        }

        [Test]
        public void UnTraceSurUneSeuleCaseNeContientQuElle()
        {
            List<Vector2Int> cases = Reseau.TraceEnEquerre(new Vector2Int(4, 4), new Vector2Int(4, 4));
            Assert.AreEqual(1, cases.Count);
        }

        [Test]
        public void UnTraceEnEquerreSuitDAbordLAxeLePlusLong()
        {
            List<Vector2Int> cases = Reseau.TraceEnEquerre(new Vector2Int(2, 2), new Vector2Int(7, 4));
            Assert.AreEqual(8, cases.Count, "5 cases en x, 2 en y, plus le départ");
            Assert.AreEqual(new Vector2Int(7, 2), cases[5], "le coude est au bout de l'axe long");
            Assert.AreEqual(new Vector2Int(7, 4), cases[7]);
        }

        [Test]
        public void UnTraceFonctionneDansTousLesSens()
        {
            List<Vector2Int> cases = Reseau.TraceEnEquerre(new Vector2Int(7, 9), new Vector2Int(5, 2));
            Assert.AreEqual(new Vector2Int(7, 9), cases[0]);
            Assert.AreEqual(new Vector2Int(5, 2), cases[cases.Count - 1]);
            for (int i = 1; i < cases.Count; i++)
                Assert.AreEqual(1, Mathf.Abs(cases[i].x - cases[i - 1].x) + Mathf.Abs(cases[i].y - cases[i - 1].y), "chaque case touche la précédente");
        }

        [Test]
        public void LeDevisNeCompteQueLesNouvellesCases()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 3);
            int prix = Catalogue.Creer("Route").Prix;
            DevisRoute devis = Reseau.Evaluer(v, Reseau.TraceEnEquerre(Sortie, new Vector2Int(6, Ville.SortieY)));
            Assert.AreEqual(7, devis.Cases.Count);
            Assert.AreEqual(3, devis.Nouvelles.Count, "la sortie et les trois cases déjà posées sont gratuites");
            Assert.AreEqual(3 * prix, devis.Cout);
            Assert.IsTrue(devis.Constructible);
        }

        [Test]
        public void UnBatimentSurLeTraceLeBloque()
        {
            Ville v = Outils.VilleVide();
            Amenagement maison = Catalogue.Creer("maison d'ouvrier", 4, Ville.SortieY);
            Assert.IsTrue(v.PlacerUnAmenagement(maison));
            DevisRoute devis = Reseau.Evaluer(v, Reseau.TraceEnEquerre(Sortie, new Vector2Int(6, Ville.SortieY)));
            Assert.AreEqual(1, devis.Bloquees.Count);
            Assert.IsFalse(devis.Constructible);
            Assert.AreEqual(0, Reseau.Construire(v, devis).Count, "rien n'est posé si le tracé est bloqué");
        }

        [Test]
        public void LEquerreContourneUnBatimentQuandLAutreCotePasse()
        {
            Ville v = Outils.VilleVide();
            int y = Ville.SortieY + 6;
            Amenagement maison = Catalogue.Creer("maison d'ouvrier", 10, y);
            Assert.IsTrue(v.PlacerUnAmenagement(maison));
            // De (6, y) à (14, y + 4) : l'équerre habituelle longe y et bute sur la maison ; l'autre monte d'abord.
            Vector2Int de = new Vector2Int(6, y), a = new Vector2Int(14, y + 4);
            Assert.Greater(Reseau.Evaluer(v, Reseau.TraceEnEquerre(de, a)).Bloquees.Count, 0);
            DevisRoute devis = Reseau.MeilleurTrace(v, de, a);
            Assert.AreEqual(0, devis.Bloquees.Count, "le tracé passe par l'autre branche");
            Assert.AreEqual(new Vector2Int(6, y + 1), devis.Cases[1]);
        }

        [Test]
        public void UnTraceHorsDeLaCarteEstBloque()
        {
            Ville v = Outils.VilleVide();
            DevisRoute devis = Reseau.Evaluer(v, Reseau.TraceEnEquerre(new Vector2Int(2, 2), new Vector2Int(-3, 2)));
            Assert.Greater(devis.Bloquees.Count, 0);
            Assert.IsFalse(devis.Constructible);
        }

        [Test]
        public void UnTraceTropCherNEstPasConstruit()
        {
            int prix = Catalogue.Creer("Route").Prix;
            Ville v = Outils.VilleVide(prix * 2);
            DevisRoute devis = Reseau.Evaluer(v, Reseau.TraceEnEquerre(new Vector2Int(1, Ville.SortieY), new Vector2Int(5, Ville.SortieY)));
            Assert.IsFalse(devis.Finance);
            Assert.AreEqual(0, Reseau.Construire(v, devis).Count);
            Assert.AreEqual(prix * 2, v.Argent, "la caisse n'a pas bougé");
        }

        [Test]
        public void ConstruirePoseLesRoutesEtDebiteLaCaisse()
        {
            Ville v = Outils.VilleVide(1000000f);
            float avant = v.Argent;
            DevisRoute devis = Reseau.Evaluer(v, Reseau.TraceEnEquerre(new Vector2Int(1, Ville.SortieY), new Vector2Int(5, Ville.SortieY + 3)));
            List<Amenagement> posees = Reseau.Construire(v, devis);
            Assert.AreEqual(devis.Nouvelles.Count, posees.Count);
            Assert.AreEqual(avant - devis.Cout, v.Argent);
            foreach (Amenagement route in posees) Assert.IsTrue(route.EstConnecte, "le tracé part de la sortie : tout est relié");
        }

        [Test]
        public void LeCheminSuitLaRoute()
        {
            Ville v = Outils.VilleVide();
            Reseau.Construire(v, Reseau.Evaluer(v, Reseau.TraceEnEquerre(new Vector2Int(1, Ville.SortieY), new Vector2Int(6, Ville.SortieY + 4))));
            List<Vector2Int> chemin = Reseau.PlusCourtChemin(v.Map, Sortie, new Vector2Int(6, Ville.SortieY + 4));
            Assert.IsNotNull(chemin);
            Assert.AreEqual(11, chemin.Count, "6 cases en x, 4 en y, plus le départ");
            Assert.AreEqual(Sortie, chemin[0]);
            foreach (Vector2Int c in chemin) Assert.IsTrue(Reseau.EstRoute(v.Map, c.x, c.y));
        }

        [Test]
        public void LeCheminPrendLeRaccourci()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            // Une boucle qui s'écarte de la rue puis y revient : le chemin direct par la rue reste le plus court.
            Reseau.Construire(v, Reseau.Evaluer(v, Reseau.TraceEnEquerre(new Vector2Int(2, Ville.SortieY), new Vector2Int(2, Ville.SortieY + 5))));
            Reseau.Construire(v, Reseau.Evaluer(v, Reseau.TraceEnEquerre(new Vector2Int(2, Ville.SortieY + 5), new Vector2Int(8, Ville.SortieY + 5))));
            Reseau.Construire(v, Reseau.Evaluer(v, Reseau.TraceEnEquerre(new Vector2Int(8, Ville.SortieY + 5), new Vector2Int(8, Ville.SortieY))));
            List<Vector2Int> chemin = Reseau.PlusCourtChemin(v.Map, new Vector2Int(1, Ville.SortieY), new Vector2Int(9, Ville.SortieY));
            Assert.AreEqual(9, chemin.Count);
        }

        [Test]
        public void PasDeCheminEntreDeuxRoutesSeparees()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 3);
            Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Route", 10, 10)));
            Assert.IsNull(Reseau.PlusCourtChemin(v.Map, Sortie, new Vector2Int(10, 10)));
            Assert.IsNull(Reseau.PlusCourtChemin(v.Map, Sortie, new Vector2Int(50, 50)), "une case sans route n'est pas une destination");
        }
    }
}
