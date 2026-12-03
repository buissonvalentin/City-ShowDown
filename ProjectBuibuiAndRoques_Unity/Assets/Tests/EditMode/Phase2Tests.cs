using System.Collections.Generic;
using NUnit.Framework;
using ProjectRoquesAndBuiBui;
using UnityEngine;

namespace CityShowdown.Tests
{
    /// <summary>Phase 2 : productivité et retards, bourse à l'emploi, embourgeoisement, grève, tampon camions, demandes.</summary>
    public class Phase2Tests
    {
        static Habitant Personne(Ville v, string nom, Amenagement logement, Amenagement emploi)
        {
            Habitant h = new Habitant { Nom = nom, Cle = nom, Classe = ClasseSocial.ouvriere, Logement = logement, Emploi = emploi, Histoire = "" };
            v.Registre.Habitants.Add(h);
            return h;
        }

        [Test]
        public void LaBourseEchangeDeuxPostesPourRapprocherChacun()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 40);
            Amenagement fermeOuest = Outils.AuDessus(v, "Ferme Bio", 1), fermeEst = Outils.AuDessus(v, "Ferme Bio", 30);
            Amenagement logisOuest = Outils.EnDessous(v, "Immeuble d'Ouvriers", 2), logisEst = Outils.EnDessous(v, "Immeuble d'Ouvriers", 31);
            Habitant a = Personne(v, "Alix", logisOuest, fermeEst), b = Personne(v, "Lou", logisEst, fermeOuest);

            Assert.AreEqual(1, v.Registre.Bourse(v, ClasseSocial.ouvriere));
            Assert.AreSame(fermeOuest, a.Emploi);
            Assert.AreSame(fermeEst, b.Emploi);
            Assert.AreSame(logisOuest, a.Logement, "personne ne déménage");
            Assert.AreEqual("Alix", a.Nom, "l'identité est conservée");
            StringAssert.Contains("pour se rapprocher de chez soi", a.Histoire);
            StringAssert.Contains("pour se rapprocher de chez soi", b.Histoire);
            Assert.AreEqual(1, v.Registre.Echanges);
            Assert.AreEqual(0, v.Registre.Bourse(v, ClasseSocial.ouvriere), "une fois chacun au plus près, plus rien ne bouge");
        }

        [Test]
        public void LaBourseNEloignePersonne()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 40);
            Amenagement fermeOuest = Outils.AuDessus(v, "Ferme Bio", 1), fermeEst = Outils.AuDessus(v, "Ferme Bio", 30);
            Amenagement logisOuest = Outils.EnDessous(v, "Immeuble d'Ouvriers", 2), logisMilieu = Outils.EnDessous(v, "Immeuble d'Ouvriers", 12);
            Habitant a = Personne(v, "Alix", logisOuest, fermeEst), b = Personne(v, "Lou", logisMilieu, fermeOuest);

            // Alix gagnerait beaucoup à prendre le poste de Lou, mais Lou y perdrait : pas d'échange.
            Assert.AreEqual(0, v.Registre.Bourse(v, ClasseSocial.ouvriere));
            Assert.AreSame(fermeEst, a.Emploi);
            Assert.AreSame(fermeOuest, b.Emploi);
        }

        [Test]
        public void UnPersonnelEnRetardFaitBaisserProductionEtRecettes()
        {
            Ville aLHeure = Outils.PetiteVille(), enRetard = Outils.PetiteVille();
            Outils.Tours(aLHeure, 10);
            Outils.Tours(enRetard, 10);
            Amenagement ferme = null;
            foreach (Amenagement a in enRetard.Amenagements)
            {
                if (a is Route) continue;
                enRetard.NoterLaPonctualite(a, 0f, 4, 4);
                if (a.Nom.Trim() == "Ferme Bio") ferme = a;
            }
            Assert.AreEqual(Equilibrage.ProductiviteMin, enRetard.Productivite(ferme), 0.001f);
            Amenagement fermeALHeure = null;
            foreach (Amenagement a in aLHeure.Amenagements) if (a.Nom.Trim() == "Ferme Bio") fermeALHeure = a;
            Assert.AreEqual(aLHeure.Rendement(fermeALHeure) * Equilibrage.ProductiviteMin, enRetard.Rendement(ferme), 0.001f);
            aLHeure.Tour();
            enRetard.Tour();
            Assert.Less(enRetard.Revenu, aLHeure.Revenu, "moins de production et moins d'impôts");
            Assert.Greater(enRetard.EmployeursEnRetard, 0);
        }

        [Test]
        public void UnQuartierOuvrierTresAgreableSEmbourgeoise()
        {
            Ville v = Outils.VilleVide();
            v.AppliquerOptions(new OptionsPartie { Societe = true });
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Tous Allo", 1);
            Outils.AuDessus(v, "Parc Eolienne", 5);
            Outils.AuDessus(v, "Ferme Bio", 7);
            Logement beau = (Logement)Outils.EnDessous(v, "Immeuble d'Ouvriers", 5);
            Outils.EnDessous(v, "Le Buisson", 6);
            Logement loin = (Logement)Outils.EnDessous(v, "Immeuble d'Ouvriers", 30);
            List<string> journal = new List<string>();
            v.Actualite += journal.Add;

            Outils.Tours(v, Equilibrage.MoisPourEmbourgeoiser - 1);
            Assert.GreaterOrEqual(beau.Agrement, Equilibrage.AgrementQuiAttire);
            Assert.IsFalse(beau.Gentrifie, "il faut un an");
            Assert.AreSame(beau, v.LogementQuiSEmbourgeoise);
            List<Habitant> ouvriers = new List<Habitant>();
            foreach (Habitant h in v.Registre.MettreAJour(v)) if (h.Logement == beau) ouvriers.Add(h);
            Assert.Greater(ouvriers.Count, 0);

            Outils.Tours(v, 2);
            Assert.IsTrue(beau.Gentrifie);
            Assert.AreEqual(ClasseSocial.aisee, beau.Classe);
            Assert.AreEqual(27, beau.CapaciteMax);
            Assert.IsFalse(loin.Gentrifie, "un immeuble sans agrément reste ouvrier");
            Assert.IsTrue(journal.Exists(m => m.Contains("s'est embourgeoisé")));
            v.Registre.MettreAJour(v);
            foreach (Habitant h in ouvriers)
            {
                Assert.AreNotSame(beau, h.Logement, h.Nom + " ne peut plus rester");
                if (v.Registre.Habitants.Contains(h)) StringAssert.Contains("s'est embourgeoisé", h.Histoire);
            }
            Assert.Greater(v.Registre.Evictions, 0, "des ouvriers ont été repoussés plus loin");
        }

        [Test]
        public void SansLOptionSocieteRienNeSEmbourgeoise()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Tous Allo", 1);
            Logement beau = (Logement)Outils.EnDessous(v, "Immeuble d'Ouvriers", 5);
            Outils.EnDessous(v, "Le Buisson", 6);
            Outils.Tours(v, 30);
            Assert.IsFalse(beau.Gentrifie);
            Assert.AreEqual(ClasseSocial.ouvriere, beau.Classe);
        }

        [Test]
        public void UneGreveSansReponseDebordePuisSeNegocie()
        {
            Ville v = Outils.PetiteVille();
            v.AppliquerOptions(new OptionsPartie { Societe = true });
            Outils.Tours(v, 9);
            v.DeclencherEvenement(TypeEvenement.Greve);
            Assert.AreEqual(Equilibrage.DureeGreveSansReponse, v.EvenementEnCours.ToursRestants);
            Assert.IsFalse(v.GreveDeborde);
            v.Tour();
            float bonheurAuDebut = v.Bonheur;
            v.Tour();
            Assert.IsTrue(v.GreveDeborde, "deux mois sans réponse");
            v.Tour();
            Assert.Less(v.Bonheur, bonheurAuDebut, "le moral baisse encore");

            float caisse = v.Argent, cout = v.CoutDeNegociation;
            Assert.IsTrue(v.NegocierLaGreve());
            Assert.IsNull(v.EvenementEnCours);
            Assert.AreEqual(caisse - cout, v.Argent, 1f);
            Assert.IsFalse(v.GreveDeborde);
            Assert.IsFalse(v.NegocierLaGreve(), "plus rien à négocier");
        }

        [Test]
        public void SansLOptionSocieteLaGreveDureTroisMois()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 9);
            v.DeclencherEvenement(TypeEvenement.Greve);
            Assert.AreEqual(3, v.EvenementEnCours.ToursRestants);
            Outils.Tours(v, 2);
            Assert.IsFalse(v.GreveDeborde);
        }

        [Test]
        public void UnCamionContourneUnTronconInterdit()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 12);
            // Une boucle au-dessus de la rue, entre les colonnes 3 et 8.
            int y = Outils.YRue;
            foreach (int x in new[] { 3, 8 })
                for (int dy = 1; dy <= 2; dy++) Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Route", x, y - dy)));
            for (int x = 4; x <= 7; x++) Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Route", x, y - 2)));
            Vector2Int depart = new Vector2Int(1, y), arrivee = new Vector2Int(12, y);
            int direct = Reseau.PlusCourtChemin(v.Map, depart, arrivee, true).Count;

            Assert.IsTrue(Reseau.InterdireAuxCamions(v.Map, 5, y, true));
            Assert.IsTrue(Reseau.SansCamions(v.Map, 5, y));
            List<Vector2Int> camion = Reseau.PlusCourtChemin(v.Map, depart, arrivee, true);
            Assert.IsNotNull(camion);
            Assert.IsFalse(camion.Contains(new Vector2Int(5, y)), "le camion passe par la boucle");
            Assert.AreEqual(direct + 4, camion.Count);
            Assert.AreEqual(direct, Reseau.PlusCourtChemin(v.Map, depart, arrivee).Count, "les voitures passent toujours");

            // Sans autre chemin, pas de livraison possible ; le tampon se retire comme il se pose.
            Assert.IsTrue(Reseau.InterdireAuxCamions(v.Map, 10, y, true));
            Assert.IsNull(Reseau.PlusCourtChemin(v.Map, depart, arrivee, true));
            Assert.IsNotNull(Reseau.PlusCourtChemin(v.Map, depart, new Vector2Int(10, y), true), "un camion peut livrer dans la rue interdite elle-même");
            Assert.IsTrue(Reseau.InterdireAuxCamions(v.Map, 10, y, false));
            Assert.IsNotNull(Reseau.PlusCourtChemin(v.Map, depart, arrivee, true));
            Assert.IsFalse(Reseau.InterdireAuxCamions(v.Map, Ville.SortieX, Ville.SortieY, true), "jamais sur la sortie de la ville");
        }

        [Test]
        public void UnClicFrappeToutLeTronconJusquAuxCarrefours()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 12);
            int y = Outils.YRue;
            foreach (int x in new[] { 3, 8 })
                for (int dy = 1; dy <= 2; dy++) Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Route", x, y - dy)));
            for (int x = 4; x <= 7; x++) Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Route", x, y - 2)));

            // La rue entre les deux carrefours (colonnes 3 et 8) : quatre cases.
            Assert.AreEqual(4, Reseau.InterdireLeTroncon(v.Map, 5, y, true));
            for (int x = 4; x <= 7; x++) Assert.IsTrue(Reseau.SansCamions(v.Map, x, y));
            Assert.IsFalse(Reseau.SansCamions(v.Map, 3, y), "le carrefour reste ouvert");
            Assert.IsFalse(Reseau.SansCamions(v.Map, 8, y));
            // La boucle, virages compris : 2 + 4 + 2 cases.
            Assert.AreEqual(8, Reseau.Troncon(v.Map, 5, y - 2).Count);
            Assert.AreEqual(4, Reseau.InterdireLeTroncon(v.Map, 6, y, false), "un second clic rouvre le tronçon");
        }

        [Test]
        public void LeTamponEtLEmbourgeoisementSontSauvegardes()
        {
            Ville v = Outils.PetiteVille();
            Assert.IsTrue(Reseau.InterdireAuxCamions(v.Map, 20, Outils.YRue, true));
            Logement l = (Logement)Outils.EnDessous(v, "Immeuble d'Ouvriers", 15);
            Ville.ChangerDeMains(l);
            Ville relue = EtatPartie.Capturer(v).Restaurer();
            Assert.IsTrue(Reseau.SansCamions(relue.Map, 20, Outils.YRue));
            Assert.IsFalse(Reseau.SansCamions(relue.Map, 19, Outils.YRue));
            Logement relu = (Logement)relue.Map.RecupererAmenagement(Outils.YRue + 1, 15);
            Assert.IsTrue(relu.Gentrifie);
            Assert.AreEqual(ClasseSocial.aisee, relu.Classe);
            Assert.AreEqual(27, relu.CapaciteMax);
        }

        static Ville VilleADeuxChemins(float capacite)
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 16);
            int y = Outils.YRue;
            foreach (int x in new[] { 3, 8 })
                for (int dy = 1; dy <= 2; dy++) Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Route", x, y - dy)));
            for (int x = 4; x <= 7; x++) Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Route", x, y - 2)));
            Outils.AuDessus(v, "Tous Allo", 9);
            Outils.AuDessus(v, "Ferme Bio", 13);
            Outils.EnDessous(v, "Parc Eolienne", 9);
            for (int i = 0; i < 5; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 11 + i);
            foreach (Amenagement a in v.Amenagements)
            {
                Route r = a as Route;
                if (r != null && !r.EstSortie) r.Capacite = capacite;
            }
            Outils.Tours(v, 30);
            return v;
        }

        [Test]
        public void UneArtereSatureeSeDelesteSurLaRueParallele()
        {
            int y = Outils.YRue;
            // Rues larges : tout le monde prend le plus court, la boucle reste vide.
            Ville fluide = VilleADeuxChemins(100000f);
            Assert.Greater(fluide.ChargeEn(5, y), 0f);
            Assert.AreEqual(0f, fluide.ChargeEn(5, y - 2), 0.001f, "personne ne fait de détour sans raison");

            // Mêmes rues, étroites : l'artère sature et une part du trafic passe par la boucle.
            Ville chargee = VilleADeuxChemins(fluide.ChargeEn(5, y) * 0.6f);
            Assert.Greater(chargee.ChargeEn(5, y - 2), 0f, "la rue parallèle prend sa part");
            Assert.Greater(chargee.ChargeEn(5, y), chargee.ChargeEn(5, y - 2), "le chemin direct reste le plus chargé");
            Assert.AreEqual(chargee.ChargeEn(2, y), chargee.ChargeEn(5, y) + chargee.ChargeEn(5, y - 2), 0.01f, "rien ne se perd en route");
            Assert.Less(chargee.SaturationEn(5, y), fluide.ChargeEn(5, y) / (fluide.ChargeEn(5, y) * 0.6f), "l'artère est moins saturée que si tout y passait");
        }

        [Test]
        public void UnVehiculeEviteLaRueSatureeQuandUnDetourExiste()
        {
            int y = Outils.YRue;
            Ville v = VilleADeuxChemins(100000f);
            Vector2Int depart = new Vector2Int(12, y), sortie = new Vector2Int(1, y);
            Assert.IsTrue(Reseau.Itineraire(v, depart, sortie).Contains(new Vector2Int(5, y)), "rue fluide : tout droit");
            // On étrangle le tronçon direct seulement : il devient plus coûteux que la boucle.
            for (int x = 4; x <= 7; x++) ((Route)v.Map.RecupererAmenagement(y, x)).Capacite = v.ChargeEn(x, y) / 3f;
            List<Vector2Int> chemin = Reseau.Itineraire(v, depart, sortie);
            Assert.IsTrue(chemin.Contains(new Vector2Int(5, y - 2)), "rue saturée : par la boucle");
            Assert.AreEqual(Reseau.PlusCourtChemin(v.Map, depart, sortie).Count + 4, chemin.Count);
        }

        static Ville VilleDesDemandes()
        {
            Ville v = Outils.VilleVide();
            v.AppliquerOptions(new OptionsPartie { Societe = true, NombreDeTours = 120 });
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Tous Allo", 1);
            Outils.AuDessus(v, "Parc Eolienne", 5);
            Outils.AuDessus(v, "Ferme Bio", 7);
            for (int i = 0; i < 6; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);
            Outils.Tours(v, 20);
            return v;
        }

        [Test]
        public void UneDemandeTenueRapporteDesPointsEtDuBonheur()
        {
            Ville v = VilleDesDemandes();
            Demande d = v.ProposerUneDemande(TypeDemande.Commerce);
            Assert.IsNotNull(d);
            Assert.IsTrue(v.Registre.Habitants.Contains(d.Qui), "c'est un habitant du registre qui demande");
            StringAssert.Contains(d.Qui.Nom, d.Texte);
            Assert.AreSame(d, v.DemandeEnCours);
            Assert.IsNull(v.ProposerUneDemande(), "une seule demande à la fois");

            Outils.EnDessous(v, "Caffe", 7);
            v.Tour();
            Assert.AreEqual(EtatDemande.Tenue, d.Etat);
            Assert.AreEqual(1, v.DemandesTenues);
            Assert.AreEqual((int)Equilibrage.PointsParDemande, Score.Calculer(v).PointsDemandes);
            Assert.IsNull(v.DemandeEnCours);
        }

        [Test]
        public void UneDemandeSansReponseTombeSansSanction()
        {
            Ville v = VilleDesDemandes();
            Demande d = v.ProposerUneDemande(TypeDemande.Culture);
            Assert.IsNotNull(d);
            Outils.Tours(v, Equilibrage.MoisPourUneDemande + 1);
            Assert.AreNotEqual(EtatDemande.EnCours, d.Etat);
            Assert.AreNotEqual(EtatDemande.Tenue, d.Etat);
            Assert.AreEqual(0, Score.Calculer(v).PointsDemandes);
        }

        [Test]
        public void LeMandatAmeneTroisDemandes()
        {
            Ville v = VilleDesDemandes();
            Outils.Tours(v, 95);
            Assert.AreEqual(3, v.Demandes.Count, "aux mois 30, 60 et 90");
        }
    }
}
