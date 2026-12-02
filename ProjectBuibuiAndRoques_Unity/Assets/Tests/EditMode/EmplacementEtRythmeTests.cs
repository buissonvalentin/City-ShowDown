using System.Collections.Generic;
using NUnit.Framework;
using ProjectRoquesAndBuiBui;
using UnityEngine;

namespace CityShowdown.Tests
{
    /// <summary>Voisinage, trafic et relief : ce qui fait que l'emplacement compte.</summary>
    public class EmplacementTests
    {
        [Test]
        public void DeuxBatimentsQuiSeTouchentSontADistanceZero()
        {
            Amenagement usine = Catalogue.Creer("Usine De recyclage", 10, 10);   // 3 x 3
            Assert.AreEqual(0, Ville.Distance(13, 10, 1, usine));
            Assert.AreEqual(2, Ville.Distance(15, 10, 1, usine));
            Assert.AreEqual(0, Ville.Distance(11, 11, 1, usine), "à l'intérieur de l'emprise");
        }

        [Test]
        public void UneCentraleACharbonGeneLesLogementsProches()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 60);
            Outils.AuDessus(v, "Centrale à Charbon", 10);
            Logement pres = (Logement)Outils.EnDessous(v, "maison d'ouvrier", 11);
            Logement loin = (Logement)Outils.EnDessous(v, "maison d'ouvrier", 50);
            v.Tour();
            Assert.Less(pres.Agrement, -20f);
            Assert.AreEqual(0f, loin.Agrement, 0.01f);
        }

        [Test]
        public void UnParcValoriseLesLogementsProches()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Foret", 10);
            Logement pres = (Logement)Outils.EnDessous(v, "maison d'ouvrier", 10);
            v.Tour();
            Assert.Greater(pres.Agrement, 0f);
        }

        [Test]
        public void LAgrementSeLitAvantDePoser()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Centrale à Charbon", 10);
            Assert.Less(v.AgrementEn(11, Outils.YRue + 1, 1), 0f);
            Assert.AreEqual(0f, v.AgrementEn(100, 100, 1));
        }

        [Test]
        public void LeVoisinagePeseSurLeBonheurDeLaClasse()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 10);
            Ville polluee = Outils.PetiteVille();
            // La même ville, avec une centrale collée à ses logements (sous la rue).
            Amenagement centrale = Catalogue.Creer("Centrale à Charbon", 6, Outils.YRue + 4);
            Assert.IsTrue(polluee.PlacerUnAmenagement(centrale));
            for (int y = Outils.YRue + 1; y <= Outils.YRue + 6; y++) polluee.PlacerUnAmenagement(Catalogue.Creer("Route", 10, y));
            Assert.IsTrue(polluee.OrienterVersLaRoute(centrale), "la centrale se tourne vers la rue qui la longe");
            Outils.Tours(polluee, 10);
            Assert.IsTrue(centrale.EstConnecte);
            Assert.Less(polluee.AgrementDeClasse(ClasseSocial.ouvriere), v.AgrementDeClasse(ClasseSocial.ouvriere));
        }

        [Test]
        public void LeTraficChargeLeTrajetVersLaSortie()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 15);
            Assert.Greater(v.ChargeEn(1, Outils.YRue), 0f, "tout le trafic passe devant la sortie");
            Assert.AreEqual(0f, v.ChargeEn(39, Outils.YRue), "personne n'habite au bout de la rue");
            Assert.GreaterOrEqual(v.ChargeEn(1, Outils.YRue), v.ChargeEn(12, Outils.YRue));
        }

        [Test]
        public void UneAvenueTientDansLEmpriseDeLaRouteQuElleRemplace()
        {
            // Emprise fixe : route et avenue occupent la même case, on élargit sans toucher aux façades.
            Assert.AreEqual(Catalogue.Creer("Route").Taille, Catalogue.Creer("Avenue").Taille);
            Ville v = Outils.PetiteVille();
            for (int i = 0; i < 5; i++) v.Tour();
            List<Amenagement> batiments = v.Amenagements.FindAll(a => !(a is Route));
            Dictionary<Amenagement, Vector2Int> places = new Dictionary<Amenagement, Vector2Int>();
            foreach (Amenagement a in batiments) places[a] = new Vector2Int(a.PosX, a.PosY);
            Assert.IsFalse(Reseau.EstAvenue(v.Map, 5, Outils.YRue));

            DevisRoute devis = Reseau.Evaluer(v, Reseau.TraceEnEquerre(new Vector2Int(0, Outils.YRue), new Vector2Int(40, Outils.YRue)), "Avenue");
            Assert.Greater(devis.ARemplacer.Count, 0);
            Assert.AreEqual(0, devis.Nouvelles.Count, "aucune case nouvelle : l'avenue prend la place de la route");
            Reseau.Construire(v, devis);
            v.Tour();

            Assert.IsTrue(Reseau.EstAvenue(v.Map, 5, Outils.YRue));
            foreach (Amenagement a in batiments)
            {
                Assert.Contains(a, v.Amenagements, a.Nom + " est toujours là");
                Assert.AreEqual(places[a], new Vector2Int(a.PosX, a.PosY), a.Nom + " n'a pas bougé");
                Assert.IsTrue(a.EstConnecte, a.Nom + " reste relié");
            }
        }

        [Test]
        public void UneRouteSatureeCreeDesEmbouteillagesUneAvenueLesResorbe()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 10);
            // On réduit la capacité de la rue pour la saturer sans bâtir une métropole.
            foreach (Amenagement a in v.Amenagements)
            {
                Route r = a as Route;
                if (r != null && !r.EstSortie) r.Capacite = 0.5f;
            }
            v.Tour();
            Assert.Greater(v.Embouteillage, 0f);
            Assert.Greater(v.SaturationEn(1, Outils.YRue), 1f);

            List<Amenagement> retirees = new List<Amenagement>();
            DevisRoute devis = Reseau.Evaluer(v, Reseau.TraceEnEquerre(new Vector2Int(0, Outils.YRue), new Vector2Int(40, Outils.YRue)), "Avenue");
            Assert.AreEqual(40, devis.ARemplacer.Count, "la case de sortie n'est pas remplacée");
            List<Amenagement> posees = Reseau.Construire(v, devis, retirees);
            Assert.AreEqual(40, posees.Count);
            Assert.AreEqual(40, retirees.Count);
            v.Tour();
            Assert.AreEqual(0f, v.Embouteillage);
        }

        [Test]
        public void LesEmbouteillagesBaissentLeBonheur()
        {
            Ville fluide = Outils.PetiteVille();
            Ville bloquee = Outils.PetiteVille();
            Outils.Tours(fluide, 12);
            Outils.Tours(bloquee, 10);
            foreach (Amenagement a in bloquee.Amenagements)
            {
                Route r = a as Route;
                if (r != null && !r.EstSortie) r.Capacite = 0.1f;
            }
            Outils.Tours(bloquee, 2);
            Assert.Less(bloquee.Bonheur, fluide.Bonheur);
        }

        [Test]
        public void LeReliefEstReproductible()
        {
            var a = new ProjectRoquesAndBuiBui.Terrain(Equilibrage.TailleCarte);
            var b = new ProjectRoquesAndBuiBui.Terrain(Equilibrage.TailleCarte);
            a.GenererRelief(42);
            b.GenererRelief(42);
            int eau = 0;
            for (int y = 0; y < a.Taille; y++)
                for (int x = 0; x < a.Taille; x++)
                {
                    Assert.AreEqual(a.NatureEn(x, y), b.NatureEn(x, y));
                    if (a.NatureEn(x, y) == Nature.Eau) eau++;
                }
            Assert.AreEqual(2 * a.Taille, eau, "la rivière traverse toute la carte sur deux cases de large");
            Assert.Greater(a.NombreDeForets, 50);
            Assert.AreEqual(Nature.Aucune, a.NatureEn(Ville.SortieX + 1, Ville.SortieY), "les abords de la sortie sont dégagés");
        }

        static Ville VilleAvecRelief(out Vector2Int eau, out Vector2Int foret)
        {
            ConfigPartie config = ConfigPartie.PourJouer(ModeDeJeu.BacASable, 7);
            Ville v = Ville.NouvellePartie(config);
            eau = foret = new Vector2Int(-1, -1);
            for (int y = 0; y < v.Map.Taille; y++)
                for (int x = 0; x < v.Map.Taille; x++)
                {
                    if (eau.x < 0 && v.Map.NatureEn(x, y) == Nature.Eau) eau = new Vector2Int(x, y);
                    if (foret.x < 0 && v.Map.NatureEn(x, y) == Nature.Foret) foret = new Vector2Int(x, y);
                }
            return v;
        }

        [Test]
        public void OnNeConstruitPasSurLEauMaisUnPontLaFranchit()
        {
            Vector2Int eau, foret;
            Ville v = VilleAvecRelief(out eau, out foret);
            StringAssert.Contains("eau", v.RaisonDuRefus(Catalogue.Creer("maison d'ouvrier", eau.x, eau.y)));

            float avant = v.Argent;
            DevisRoute devis = Reseau.Evaluer(v, new List<Vector2Int> { eau });
            Assert.AreEqual(1, devis.Ponts);
            Assert.AreEqual(Catalogue.Creer("Route").Prix * Equilibrage.MultiplicateurPont, devis.Cout);
            Assert.AreEqual(1, Reseau.Construire(v, devis).Count);
            Assert.AreEqual(avant - devis.Cout, v.Argent, 1f);
        }

        [Test]
        public void ConstruireSurUnBoisLeRase()
        {
            Vector2Int eau, foret;
            Ville v = VilleAvecRelief(out eau, out foret);
            int avant = v.Map.NombreDeForets;
            Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("maison d'ouvrier", foret.x, foret.y)));
            Assert.AreEqual(avant - 1, v.Map.NombreDeForets);
            Assert.AreEqual(Nature.Aucune, v.Map.NatureEn(foret.x, foret.y));
        }

        [Test]
        public void LesBoisAbsorbentLaPollution()
        {
            Vector2Int eau, foret;
            Ville v = VilleAvecRelief(out eau, out foret);
            v.Tour();
            Assert.AreEqual(-v.Map.NombreDeForets * Equilibrage.AbsorptionParCaseDeForet, v.Emissions, 0.01f);
            Assert.AreEqual(0f, v.Pollution, "la pollution ne descend pas sous zéro");
        }
    }

    /// <summary>Événements, objectifs, fin de mandat, paliers, améliorations, attentes des classes.</summary>
    public class RythmeEtProgressionTests
    {
        static Ville VilleAvecOptions(OptionsPartie o)
        {
            Ville v = Outils.PetiteVille();
            v.AppliquerOptions(o);
            return v;
        }

        [Test]
        public void SansOptionIlNeSePasseRien()
        {
            Ville v = Outils.PetiteVille();
            for (int i = 0; i < 80; i++)
            {
                v.Tour();
                Assert.IsNull(v.EvenementEnCours);
            }
            Assert.AreEqual(0, v.Objectifs.Count);
            Assert.IsFalse(v.FinDeMandat);
        }

        [Test]
        public void UnEvenementEstAnnonceAvantDeSurvenir()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Tous Allo", 1);
            Outils.AuDessus(v, "Parc Eolienne", 5);
            Outils.AuDessus(v, "Ferme Bio", 7);
            for (int i = 0; i < 6; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);
            v.AppliquerOptions(new OptionsPartie { Evenements = true, Graine = 3, NombreDeTours = 120 });
            List<string> journal = new List<string>();
            v.Actualite += journal.Add;
            TypeEvenement annonce = TypeEvenement.Aucun;
            int moisDAnnonce = 0;
            // Le premier événement peut tomber sur une ville encore trop petite : on regarde le suivant.
            for (int mois = 0; mois < 40 && v.EvenementEnCours == null; mois++) v.Tour();
            for (int mois = 0; mois < 10 && v.EvenementEnCours != null; mois++) v.Tour();
            for (int mois = 0; mois < 40 && v.EvenementEnCours == null; mois++)
            {
                if (v.EvenementAnnonce != TypeEvenement.Aucun)
                {
                    annonce = v.EvenementAnnonce;
                    moisDAnnonce++;
                    Assert.IsNotEmpty(v.ConseilAvantLEvenement);
                }
                v.Tour();
            }
            Assert.IsNotNull(v.EvenementEnCours, "un événement finit par survenir");
            Assert.AreEqual(annonce, v.EvenementEnCours.Type, "c'est bien l'événement annoncé qui survient");
            Assert.GreaterOrEqual(moisDAnnonce, 5, "annoncé plusieurs mois à l'avance");
            Assert.IsTrue(journal.Exists(m => m.StartsWith("Alerte")), "le journal porte l'alerte");
            Assert.AreEqual(TypeEvenement.Aucun, v.EvenementAnnonce, "plus d'annonce pendant l'événement");
        }

        [Test]
        public void AvecLOptionDesEvenementsSurviennentEtSeTerminent()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Tous Allo", 1);
            Outils.AuDessus(v, "Parc Eolienne", 5);
            Outils.AuDessus(v, "Ferme Bio", 7);
            for (int i = 0; i < 6; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);
            v.AppliquerOptions(new OptionsPartie { Evenements = true, Graine = 3, NombreDeTours = 120 });
            int debuts = 0;
            bool enCours = false;
            for (int i = 0; i < 100; i++)
            {
                v.Tour();
                if (v.EvenementEnCours != null && !enCours) debuts++;
                enCours = v.EvenementEnCours != null;
            }
            Assert.GreaterOrEqual(debuts, 3, "plusieurs événements en cent mois");
        }

        [Test]
        public void LaCaniculeAugmenteLaDemandeEnEau()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 10);
            v.CalculRessourcesConsomme();
            float avant = v.EauConsomme;
            v.DeclencherEvenement(TypeEvenement.Canicule);
            v.CalculRessourcesConsomme();
            Assert.Greater(v.EauConsomme, avant);
            Outils.Tours(v, 4);
            Assert.IsNull(v.EvenementEnCours, "la canicule dure quatre mois");
        }

        [Test]
        public void LIncendieCouteToutDeSuite()
        {
            Ville v = Outils.PetiteVille();
            float avant = v.Argent;
            v.DeclencherEvenement(TypeEvenement.Incendie);
            Assert.AreEqual(avant - (Equilibrage.DegatsIncendieFixes + avant * Equilibrage.DegatsIncendiePart), v.Argent, avant * 0.0001f);
        }

        [Test]
        public void LaCaserneContientLIncendie()
        {
            Ville v = Outils.PetiteVille();
            Outils.AuDessus(v, "Caserne de pompiers", 14);
            Assert.IsTrue(v.AUneCaserne);
            float avant = v.Argent;
            v.DeclencherEvenement(TypeEvenement.Incendie);
            float pleinsDegats = Equilibrage.DegatsIncendieFixes + avant * Equilibrage.DegatsIncendiePart;
            Assert.AreEqual(avant - pleinsDegats * Equilibrage.DegatsIncendieAvecCaserne, v.Argent, avant * 0.0001f);

            // Sans caserne, le moral baisse ; avec, non.
            Ville sans = Outils.PetiteVille();
            Ville avec = Outils.PetiteVille();
            Outils.AuDessus(avec, "Caserne de pompiers", 14);
            Outils.Tours(sans, 6);
            Outils.Tours(avec, 6);
            sans.DeclencherEvenement(TypeEvenement.Incendie);
            avec.DeclencherEvenement(TypeEvenement.Incendie);
            Outils.Tours(sans, 1);
            Outils.Tours(avec, 1);
            Assert.Greater(avec.Bonheur, sans.Bonheur);
        }

        [Test]
        public void UneCaserneSansRouteNeSertARien()
        {
            Ville v = Outils.PetiteVille();
            v.PlacerUnAmenagement(Catalogue.Creer("Caserne de pompiers", 30, Outils.YRue + 10));
            Assert.IsFalse(v.AUneCaserne);
            float avant = v.Argent;
            v.DeclencherEvenement(TypeEvenement.Incendie);
            Assert.AreEqual(avant - (Equilibrage.DegatsIncendieFixes + avant * Equilibrage.DegatsIncendiePart), v.Argent, avant * 0.0001f);
        }

        [Test]
        public void UneSeuleCaserneParVille()
        {
            Ville v = Outils.PetiteVille();
            Outils.AuDessus(v, "Caserne de pompiers", 14);
            Assert.IsNotNull(v.RaisonDuRefus(Catalogue.Creer("Caserne de pompiers", 20, Outils.YRue + 10)));
        }

        [Test]
        public void LaGrevePriveLaVilleDesImpotsDesEntreprises()
        {
            Ville calme = Outils.PetiteVille();
            Ville enGreve = Outils.PetiteVille();
            Outils.Tours(calme, 10);
            Outils.Tours(enGreve, 9);
            enGreve.DeclencherEvenement(TypeEvenement.Greve);
            enGreve.Tour();
            Assert.Less(enGreve.Revenu, calme.Revenu);
            Assert.Less(enGreve.Bonheur, calme.Bonheur);
        }

        [Test]
        public void LesObjectifsSEnchainentEtSeManquent()
        {
            Ville v = VilleAvecOptions(new OptionsPartie { Objectifs = true, NombreDeTours = 120 });
            Assert.AreEqual(5, v.Objectifs.Count);
            Assert.AreEqual(EtatObjectif.EnCours, v.Objectifs[0].Etat);
            Assert.AreEqual(20, v.Objectifs[0].TourLimite);
            Outils.Tours(v, 20);   // la petite ville ne loge que 48 habitants : l'objectif de 300 est manqué
            Assert.AreEqual(EtatObjectif.Manque, v.Objectifs[0].Etat);
            Assert.AreEqual(EtatObjectif.EnCours, v.Objectifs[1].Etat);
        }

        [Test]
        public void UnObjectifAtteintVerseSaPrime()
        {
            // Partie de 12 mois : le premier objectif tombe à 50 habitants avant le mois 2.
            Ville v = VilleAvecOptions(new OptionsPartie { Objectifs = true, NombreDeTours = 12 });
            Objectif premier = v.Objectifs[0];
            v.PopulationOuvriere = 30;
            v.PopulationMoyenne = 15;
            v.PopulationAisee = 3;
            v.Population = 48;
            Outils.AuDessus(v, "Cinéma", 20);
            for (int i = 0; i < 3; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 20 + i);
            float avant = v.Argent;
            v.Tour();
            if (premier.Etat != EtatObjectif.Reussi) v.Tour();
            Assert.AreEqual(EtatObjectif.Reussi, premier.Etat, "population " + v.Population);
            Assert.Greater(v.Argent, avant + premier.Prime * 0.9f);
        }

        [Test]
        public void LaFinDeMandatRencheritLEntretien()
        {
            Ville normale = Outils.PetiteVille();
            Ville finissante = VilleAvecOptions(new OptionsPartie { FinDeMandat = true, NombreDeTours = 20 });
            Outils.Tours(normale, 19);
            Outils.Tours(finissante, 19);
            Assert.IsTrue(finissante.FinDeMandat);
            Assert.IsFalse(normale.FinDeMandat);
            Assert.Less(finissante.Revenu, normale.Revenu);
        }

        [Test]
        public void LesPaliersVerrouillentLesGrandsBatiments()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Amenagement immeuble = Catalogue.Creer("Immeuble d'Ouvriers", 1, Outils.YRue + 1);
            Assert.IsNull(v.RaisonDuRefus(immeuble), "sans l'option, tout est disponible");

            v.AppliquerOptions(new OptionsPartie { Paliers = true });
            StringAssert.Contains("débloque", v.RaisonDuRefus(immeuble));
            Assert.IsFalse(v.PlacerUnAmenagement(immeuble));
            Assert.IsNull(v.RaisonDuRefus(Catalogue.Creer("maison d'ouvrier", 1, Outils.YRue + 1)));

            v.PopulationMax = immeuble.PopulationRequise;
            Assert.IsNull(v.RaisonDuRefus(immeuble), "un palier atteint le reste, même si la ville se vide");
        }

        [Test]
        public void UneMaisonSAmelioreSurPlace()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Amenagement maison = Outils.EnDessous(v, "maison d'ouvrier", 3);
            float avant = v.Argent;
            int nombre = v.Amenagements.Count;

            Amenagement residence = v.Ameliorer(maison);
            Assert.AreEqual("Résidence Ouvrière", residence.Nom);
            Assert.AreEqual(3, residence.PosX);
            Assert.AreSame(residence, v.Map.Carte[Outils.YRue + 1, 3]);
            Assert.IsFalse(v.Amenagements.Contains(maison));
            Assert.AreEqual(nombre, v.Amenagements.Count);
            Assert.IsTrue(residence.EstConnecte);
            float attendu = Catalogue.Creer("Résidence Ouvrière").Prix - Catalogue.Creer("maison d'ouvrier").Prix * Equilibrage.RepriseAmelioration;
            Assert.AreEqual(avant - attendu, v.Argent, 20f);

            Amenagement immeuble = v.Ameliorer(residence);
            Assert.AreEqual("Immeuble d'Ouvriers", immeuble.Nom);
            Assert.IsNull(v.AmeliorationPossible(immeuble), "dernier niveau");
        }

        [Test]
        public void UneAmeliorationPeutEtreRefusee()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 20);
            Amenagement immeuble = Outils.EnDessous(v, "Immeuble d'Ouvriers", 3);
            Assert.IsNull(v.AmeliorationPossible(immeuble), "dernier niveau de sa chaîne");
            Assert.IsNull(v.Ameliorer(immeuble));

            Amenagement maison = Outils.EnDessous(v, "maison d'ouvrier", 8);
            v.Argent = 1000f;
            StringAssert.Contains("argent", v.RaisonDuRefusDAmelioration(maison));
            Assert.IsNull(v.Ameliorer(maison));
            Assert.IsTrue(v.Amenagements.Contains(maison));
        }

        [Test]
        public void UnBatimentSAgranditSIlALaPlace()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 30);
            Amenagement maison = Outils.EnDessous(v, "Maison Aisée", 5);   // 3 x 3
            Assert.IsNull(v.RaisonDuRefusDAmelioration(maison));
            Amenagement immeuble = v.Ameliorer(maison);
            Assert.AreEqual("Immeuble de Luxe", immeuble.Nom);
            Assert.AreEqual(4, immeuble.Taille);
            // Toute l'ancienne emprise est recouverte, et chaque case de la nouvelle porte le nouveau bâtiment.
            Assert.LessOrEqual(immeuble.PosX, 5);
            Assert.GreaterOrEqual(immeuble.PosX + immeuble.Taille, 8);
            for (int y = immeuble.PosY; y < immeuble.PosY + 4; y++)
                for (int x = immeuble.PosX; x < immeuble.PosX + 4; x++)
                    Assert.AreSame(immeuble, v.Map.Carte[y, x]);
            Assert.IsTrue(immeuble.EstConnecte);
        }

        [Test]
        public void UnBatimentCoinceNePeutPasSAgrandir()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 30);
            Amenagement maison = Outils.EnDessous(v, "Maison Aisée", 5);          // cases 5 à 7, sous la rue
            Outils.EnDessous(v, "maison d'ouvrier", 4);                          // voisin de gauche
            Outils.EnDessous(v, "maison d'ouvrier", 8);                          // voisin de droite
            StringAssert.Contains("place", v.RaisonDuRefusDAmelioration(maison));
            float argent = v.Argent;
            Assert.IsNull(v.Ameliorer(maison));
            Assert.AreEqual(argent, v.Argent);
            Assert.AreSame(maison, v.Map.Carte[Outils.YRue + 1, 5], "rien n'a bougé");
        }

        [Test]
        public void UnAgrandissementCherchePlusieursCotes()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 30);
            Amenagement maison = Outils.EnDessous(v, "Maison Aisée", 5);
            Outils.EnDessous(v, "maison d'ouvrier", 8);   // bloque vers la droite : l'immeuble s'étend vers la gauche
            Amenagement immeuble = v.Ameliorer(maison);
            Assert.IsNotNull(immeuble);
            Assert.AreEqual(4, immeuble.PosX);
        }

        [Test]
        public void DemolirRendUnePartDuPrix()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            Amenagement ferme = Outils.AuDessus(v, "Ferme Bio", 1);
            float avant = v.Argent;
            float rendu = v.Demolir(ferme);
            Assert.AreEqual(ferme.Prix * Equilibrage.RemboursementDemolition, rendu, 1f);
            Assert.AreEqual(avant + rendu, v.Argent, 20f);
            Assert.IsFalse(v.Amenagements.Contains(ferme));
            Assert.AreEqual(0f, v.Demolir(ferme), "déjà démolie");
            Assert.AreEqual(0f, v.Demolir(v.Map.Carte[Ville.SortieY, Ville.SortieX]), "la sortie ne se démolit pas");
        }

        [Test]
        public void AnnulerUnePoseRendToutLePrix()
        {
            Ville v = Outils.VilleVide(1000000f);
            Outils.Rue(v, 10);
            float avant = v.Argent;
            Amenagement maison = Outils.EnDessous(v, "maison d'ouvrier", 2);
            Assert.Less(v.Argent, avant);
            Assert.IsTrue(v.AnnulerPose(maison));
            Assert.AreEqual(avant, v.Argent);
            Assert.IsNull(v.Map.Carte[Outils.YRue + 1, 2]);
            Assert.IsFalse(v.AnnulerPose(maison), "une pose ne s'annule qu'une fois");
        }

        [Test]
        public void LesAisesVeulentDeLaCultureLesOuvriersDesCommerces()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 10);
            Assert.Less(v.BesoinsDeClasse(ClasseSocial.aisee), 0f, "sans lieu de culture, les aisés sont frustrés");
            float ouvriersAvant = v.BesoinsDeClasse(ClasseSocial.ouvriere);

            Outils.AuDessus(v, "Cinéma", 20);
            Outils.AuDessus(v, "Caffe", 24);
            Outils.Tours(v, 2);
            Assert.Greater(v.BesoinsDeClasse(ClasseSocial.aisee), 0f);
            Assert.Greater(v.BesoinsDeClasse(ClasseSocial.ouvriere), ouvriersAvant);
        }

        [Test]
        public void LaSauvegardeGardeLeReliefEtLaProgression()
        {
            ConfigPartie config = ConfigPartie.PourJouer(ModeDeJeu.ContreLaMontre, 11);
            Ville v = Ville.NouvellePartie(config);
            v.PopulationMax = 750;
            Outils.Tours(v, 21);   // premier objectif manqué
            v.DeclencherEvenement(TypeEvenement.Canicule);

            Ville r = EtatPartie.Capturer(v).Restaurer();
            Assert.IsTrue(r.Options.Relief && r.Options.Evenements && r.Options.Objectifs && r.Options.Paliers && r.Options.FinDeMandat);
            Assert.AreEqual(11, r.Options.Graine);
            Assert.AreEqual(750, r.PopulationMax);
            Assert.AreEqual(v.Map.NombreDeForets, r.Map.NombreDeForets);
            for (int y = 0; y < v.Map.Taille; y += 3)
                for (int x = 0; x < v.Map.Taille; x += 3)
                    Assert.AreEqual(v.Map.NatureEn(x, y), r.Map.NatureEn(x, y));
            Assert.AreEqual(TypeEvenement.Canicule, r.EvenementEnCours.Type);
            Assert.AreEqual(v.EvenementEnCours.ToursRestants, r.EvenementEnCours.ToursRestants);
            Assert.AreEqual(EtatObjectif.Manque, r.Objectifs[0].Etat);
            Assert.AreEqual(EtatObjectif.EnCours, r.Objectifs[1].Etat);
            Assert.AreEqual(v.Argent, r.Argent);
        }
    }
}
