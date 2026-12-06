using System.Collections.Generic;
using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    public class ConstructionTests
    {
        [Test]
        public void UneNouvellePartieADeLArgentEtUneSortie()
        {
            Ville v = Ville.NouvellePartie(ConfigPartie.Pour(ModeDeJeu.ContreLaMontre));
            Assert.AreEqual(Equilibrage.ArgentDepart, v.Argent);
            Assert.AreEqual(1800, v.TempsRestant);
            Assert.AreEqual(ModeDeJeu.ContreLaMontre, v.Mode);
            Route sortie = v.Map.RecupererAmenagement(Ville.SortieY, Ville.SortieX) as Route;
            Assert.IsNotNull(sortie);
            Assert.IsTrue(sortie.EstSortie);
            Assert.IsTrue(v.JeuEnPause, "la partie attend que le joueur lance le chrono");
        }

        [Test]
        public void ConstruireCouteLePrixDuBatiment()
        {
            Ville v = Outils.VilleVide(1000000f);
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 10, 10);
            Assert.IsTrue(v.PlacerUnAmenagement(ferme));
            Assert.AreEqual(1000000f - ferme.Prix, v.Argent);
            Assert.Contains(ferme, v.Amenagements);
        }

        [Test]
        public void SansArgentRienNestConstruit()
        {
            Ville v = Outils.VilleVide(1000f);
            int avant = v.Amenagements.Count;
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 10, 10);
            Assert.IsFalse(v.PlacerUnAmenagement(ferme));
            Assert.AreEqual(1000f, v.Argent, "aucun débit");
            Assert.AreEqual(avant, v.Amenagements.Count);
            Assert.IsNull(v.Map.RecupererAmenagement(10, 10), "la carte reste libre");
        }

        [Test]
        public void LePrixExactSuffit()
        {
            Amenagement ferme = Catalogue.Creer("Ferme Bio", 10, 10);
            Ville v = Outils.VilleVide(ferme.Prix);
            Assert.IsTrue(v.PlacerUnAmenagement(ferme));
            Assert.AreEqual(0f, v.Argent);
        }

        [Test]
        public void UnePlacePriseNeDebiteRien()
        {
            Ville v = Outils.VilleVide();
            v.PlacerUnAmenagement(Catalogue.Creer("Ferme Bio", 10, 10));
            float avant = v.Argent;
            Assert.IsFalse(v.PlacerUnAmenagement(Catalogue.Creer("Ferme Bio", 12, 12)));
            Assert.AreEqual(avant, v.Argent);
        }
    }

    public class PopulationTests
    {
        [Test]
        public void UneVilleVideResteVideEtNeutre()
        {
            Ville v = Outils.VilleVide();
            Outils.Tours(v, 5);
            Assert.AreEqual(0, v.Population);
            Assert.AreEqual(50f, v.Bonheur);
            Assert.AreEqual(5, v.NumeroTour);
        }

        [Test]
        public void DesHabitantsArriventDansLesLogementsRelies()
        {
            Ville v = Outils.PetiteVille();
            v.Tour();
            Assert.Greater(v.Population, 0);
            Assert.AreEqual(v.PopulationAisee + v.PopulationMoyenne + v.PopulationOuvriere, v.Population);
        }

        [Test]
        public void PersonneNarriveDansUnLogementSansRoute()
        {
            Ville v = Outils.VilleVide();
            v.PlacerUnAmenagement(Catalogue.Creer("Immeuble d'Ouvriers", 60, 60));
            Outils.Tours(v, 5);
            Assert.AreEqual(0, v.CapaciteLogement, "un logement isolé ne compte pas");
            Assert.AreEqual(0, v.Population);
        }

        [Test]
        public void LaPopulationNeDepasseJamaisLesLogementsDeSaClasse()
        {
            Ville v = Outils.PetiteVille();
            for (int i = 0; i < 30; i++)
            {
                v.Tour();
                Assert.LessOrEqual(v.PopulationAisee, v.CapaciteLogementAisee);
                Assert.LessOrEqual(v.PopulationMoyenne, v.CapaciteLogementMoyenne);
                Assert.LessOrEqual(v.PopulationOuvriere, v.CapaciteLogementOuvriere);
            }
            Assert.AreEqual(48, v.CapaciteLogement, "30 ouvriers + 15 classe moyenne + 3 aisés");
            Assert.AreEqual(48, v.Population, "une ville bien tenue finit par se remplir");
        }

        [Test]
        public void DetruireUnLogementFaitPartirSesHabitants()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 30);
            Assert.AreEqual(30, v.PopulationOuvriere);

            v.SupprimerAmenagement(v.Map.RecupererAmenagement(Outils.YRue + 1, 1));   // la résidence ouvrière
            v.Tour();

            Assert.AreEqual(0, v.CapaciteLogementOuvriere);
            Assert.AreEqual(0, v.PopulationOuvriere);
        }

        [Test]
        public void UnePopulationMalheureuseQuitteLaVille()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 30);
            int avant = v.Population;

            // Plus d'eau ni de nourriture : pénurie grave.
            v.SupprimerAmenagement(v.Map.RecupererAmenagement(Outils.YRue - 1, 1));   // Tous Allo
            v.SupprimerAmenagement(v.Map.RecupererAmenagement(Outils.YRue - 1, 7));   // Ferme Bio
            Outils.Tours(v, 6);

            Assert.Less(v.Bonheur, Equilibrage.BonheurDepart);
            Assert.Less(v.Population, avant);
        }

        [Test]
        public void SansMairieLaPopulationPlafonne()
        {
            Ville v = VilleSurdimensionnee();
            Outils.Tours(v, 100);
            Assert.AreEqual(Equilibrage.PopulationMaxSansMairie, v.Population);
            Assert.IsFalse(v.AUneMairie);
        }

        [Test]
        public void LaMairieLeveLePlafond()
        {
            Ville v = VilleSurdimensionnee();
            Outils.AuDessus(v, "Merry Chrismas", 100);
            Assert.IsTrue(v.AUneMairie);
            Outils.Tours(v, 100);
            Assert.Greater(v.Population, Equilibrage.PopulationMaxSansMairie);
        }

        [Test]
        public void LeManqueDeMairieEstAnnonceUneSeuleFois()
        {
            Ville v = VilleSurdimensionnee();
            int annonces = 0;
            v.Actualite += message => { if (message.Contains("mairie")) annonces++; };
            Outils.Tours(v, 100);
            Assert.AreEqual(1, annonces);
        }

        /// <summary>Ville pouvant loger et nourrir plus de 3 000 habitants, sans mairie.</summary>
        static Ville VilleSurdimensionnee()
        {
            Ville v = Outils.VilleVide(500000000f);
            Outils.Rue(v, 119);
            // Au-dessus de la rue : ressources, emplois, logements aisés, culture (les colonnes 100 à 103 restent libres pour la mairie)
            for (int i = 0; i < 4; i++) Outils.AuDessus(v, "Tous Allo", 1 + 4 * i);
            Outils.AuDessus(v, "Centrale Nucléaire", 17);
            Outils.AuDessus(v, "Ferme Eau Jé Aime", 25);
            Outils.AuDessus(v, "Usine A Monsieur Cocktail", 35);
            // Des forêts à côté de l'usine : sans elles la pollution ralentirait trop les arrivées
            for (int i = 0; i < 4; i++) Outils.AuDessus(v, "Foret", 43 + 2 * i);
            for (int i = 0; i < 8; i++) Outils.AuDessus(v, "Immeuble de Luxe", 51 + 4 * i);       // 216 aisés
            // Assez de culture pour que la ville soit heureuse et se remplisse vite
            for (int i = 0; i < 5; i++) Outils.AuDessus(v, "Cinéma", 83 + 3 * i);
            for (int i = 0; i < 4; i++) Outils.AuDessus(v, "Cinéma", 106 + 3 * i);
            // En dessous : logements ouvriers et classe moyenne
            for (int i = 0; i < 12; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);       // 1 080 ouvriers
            for (int i = 0; i < 35; i++) Outils.EnDessous(v, "Immeuble Moyenne", 13 + 3 * i);     // 1 575 classe moyenne
            return v;
        }
    }

    public class RecensementTests
    {
        static Ville VilleDuRegistre()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Tous Allo", 1);
            Outils.AuDessus(v, "Parc Eolienne", 5);
            Outils.AuDessus(v, "Ferme Bio", 7);
            for (int i = 0; i < 6; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);
            for (int i = 0; i < 30; i++) v.Tour();
            return v;
        }

        [Test]
        public void LeRegistreGardeLesMemesPersonnesDUnMoisALAutre()
        {
            Ville v = VilleDuRegistre();
            List<Habitant> avant = new List<Habitant>(v.Registre.MettreAJour(v));
            Assert.Greater(avant.Count, 5);
            Dictionary<string, Amenagement> logements = new Dictionary<string, Amenagement>(), emplois = new Dictionary<string, Amenagement>();
            foreach (Habitant h in avant) { logements[h.Cle] = h.Logement; emplois[h.Cle] = h.Emploi; }
            for (int i = 0; i < 12; i++)
            {
                v.Tour();
                foreach (Habitant h in v.Registre.MettreAJour(v))
                {
                    if (!logements.ContainsKey(h.Cle)) continue;
                    Assert.AreSame(logements[h.Cle], h.Logement, h.Nom + " n'a aucune raison de déménager");
                    // Un emploi ne change jamais sans cause écrite : le chômage, ou la bourse à l'emploi de proximité.
                    if (emplois[h.Cle] != null && h.Emploi != emplois[h.Cle] && !(h.Histoire.Contains("a changé d'employeur") || h.Histoire.Contains("a échangé son poste")))
                    {
                        Assert.IsNull(h.Emploi, h.Nom + " ne change pas d'employeur du jour au lendemain");
                        StringAssert.Contains("a perdu son emploi", h.Histoire);
                    }
                    emplois[h.Cle] = h.Emploi;
                }
            }
        }

        [Test]
        public void LeRegistreSuitLesEffectifsDeLaSimulation()
        {
            Ville v = VilleDuRegistre();
            List<Habitant> registre = v.Registre.MettreAJour(v);
            Assert.AreEqual(v.Population / 10f, registre.Count, 1.5f, "une personne pour dix habitants");
            int employes = 0;
            foreach (Habitant h in registre) if (h.Emploi != null) employes++;
            Assert.AreEqual((v.Population - v.PersonneChomage) / 10f, employes, 1.5f, "autant de personnes au travail que dans la simulation");
        }

        [Test]
        public void LeRegistreNeFaitPasValserLesHabitants()
        {
            Ville v = VilleDuRegistre();
            v.Registre.MettreAJour(v);
            int arrivees = v.Registre.Arrivees, departs = v.Registre.Departs;
            int population = v.Population;
            for (int i = 0; i < 24; i++) { v.Tour(); v.Registre.MettreAJour(v); }
            int mouvement = System.Math.Abs(v.Population - population) / 10 + 3;
            Assert.LessOrEqual(v.Registre.Arrivees - arrivees, mouvement, "pas d'arrivées sans croissance");
            Assert.LessOrEqual(v.Registre.Departs - departs, mouvement, "pas de départs sans baisse de population");
        }

        [Test]
        public void DeplacerUnLogementGardeSesHabitantsEtCouteVingtPourCent()
        {
            Ville v = VilleDuRegistre();
            int y = Outils.YRue + 1;
            Amenagement immeuble = v.Map.RecupererAmenagement(y, 1);
            Assert.IsInstanceOf<Logement>(immeuble);
            List<Habitant> residents = new List<Habitant>();
            foreach (Habitant h in v.Registre.MettreAJour(v)) if (h.Logement == immeuble) residents.Add(h);
            Assert.Greater(residents.Count, 0);
            int demenagements = v.Registre.Demenagements, departs = v.Registre.Departs;
            float argent = v.Argent;

            Assert.IsNull(v.RaisonDuRefusDeDeplacement(immeuble, 20, y, immeuble.Rotation));
            Assert.IsTrue(v.Deplacer(immeuble, 20, y, immeuble.Rotation));
            Assert.AreEqual(argent - immeuble.Prix * Equilibrage.PartPrixDeplacement, v.Argent, 1f, "20 % du prix d'achat");
            Assert.AreSame(immeuble, v.Map.RecupererAmenagement(y, 20), "c'est le même bâtiment, ailleurs");
            Assert.IsNull(v.Map.RecupererAmenagement(y, 1), "l'ancienne place est libre");
            Assert.IsTrue(immeuble.EstConnecte);

            v.Tour();
            v.Registre.MettreAJour(v);
            Assert.AreEqual(demenagements, v.Registre.Demenagements, "personne ne déménage");
            Assert.AreEqual(departs, v.Registre.Departs, "personne ne quitte la ville");
            foreach (Habitant h in residents) Assert.AreSame(immeuble, h.Logement, h.Nom + " habite toujours là");
        }

        [Test]
        public void DeplacerUneFermeGardeSonPersonnelEtSonStock()
        {
            Ville v = VilleDuRegistre();
            Amenagement ferme = v.Map.RecupererAmenagement(Outils.YRue - 1, 7);
            Assert.AreEqual("Ferme Bio", ferme.Nom.Trim());
            IEmployable e = (IEmployable)ferme;
            int personnel = e.NbrEmployeActuelOuvriere + e.NbrEmployeActuelMoyenne + e.NbrEmployeActuelAise;
            Assert.Greater(personnel, 0);
            ferme.Autonomie = 7f;
            List<Habitant> employes = new List<Habitant>();
            foreach (Habitant h in v.Registre.MettreAJour(v)) if (h.Emploi == ferme) employes.Add(h);
            int perdus = v.Registre.EmploisPerdus;

            Assert.IsTrue(v.Deplacer(ferme, 20, ferme.PosY, ferme.Rotation));
            Assert.AreEqual(7f, ferme.Autonomie, "le stock suit");
            Assert.AreEqual(personnel, e.NbrEmployeActuelOuvriere + e.NbrEmployeActuelMoyenne + e.NbrEmployeActuelAise, "le personnel suit");
            v.Tour();
            v.Registre.MettreAJour(v);
            Assert.AreEqual(perdus, v.Registre.EmploisPerdus, "personne ne perd son emploi");
            foreach (Habitant h in employes) Assert.AreSame(ferme, h.Emploi);
        }

        [Test]
        public void UnDeplacementEstRefuseSurUneCasePriseOuLoinDeLaRoute()
        {
            Ville v = VilleDuRegistre();
            int y = Outils.YRue + 1;
            Amenagement immeuble = v.Map.RecupererAmenagement(y, 1);
            float argent = v.Argent;
            Assert.IsNotNull(v.RaisonDuRefusDeDeplacement(immeuble, 2, y, immeuble.Rotation), "case prise par un autre immeuble");
            Assert.IsNotNull(v.RaisonDuRefusDeDeplacement(immeuble, 20, y + 6, immeuble.Rotation), "aucune route devant l'entrée");
            Assert.IsNotNull(v.RaisonDuRefusDeDeplacement(immeuble, 1, y, immeuble.Rotation), "déjà là");
            Assert.IsFalse(v.Deplacer(immeuble, 20, y + 6, immeuble.Rotation));
            Assert.AreEqual(1, immeuble.PosX);
            Assert.AreEqual(y, immeuble.PosY);
            Assert.AreSame(immeuble, v.Map.RecupererAmenagement(y, 1));
            Assert.AreEqual(argent, v.Argent);
            v.Argent = 10f;
            Assert.IsNotNull(v.RaisonDuRefusDeDeplacement(immeuble, 20, y, immeuble.Rotation), "pas assez d'argent");
        }

        [Test]
        public void LeBilanAvantLaPoseAnnonceEmploisVoisinageEtTrafic()
        {
            Ville v = VilleDuRegistre();
            Amenagement centrale = Catalogue.Creer("Centrale à Charbon");
            centrale.PosX = 20;
            centrale.PosY = Outils.YRue - centrale.Taille;
            if (centrale.Entrees.Length > 1) centrale.Entrees = new[] { centrale.Entrees[0] };
            v.OrienterVersLaRoute(centrale);
            Outils.EnDessous(v, "Immeuble d'Ouvriers", 20);
            List<string> notes = v.BilanDePose(centrale);
            string tout = string.Join(" | ", notes.ToArray());
            Assert.IsTrue(notes.Exists(n => n.StartsWith("emplois : +")), tout);
            Assert.IsTrue(notes.Exists(n => n.StartsWith("trafic : +") && n.Contains("% sur cette rue")), tout);
            Assert.IsTrue(notes.Exists(n => n.StartsWith("−") && n.Contains("de voisinage sur 1 logement")), tout);
            Assert.IsTrue(notes.Exists(n => n.StartsWith("pollution : +")), tout);

            Amenagement immeuble = Catalogue.Creer("Immeuble d'Ouvriers", 30, Outils.YRue + 8);
            notes = v.BilanDePose(immeuble);
            tout = string.Join(" | ", notes.ToArray());
            Assert.IsTrue(notes.Exists(n => n.StartsWith("+") && n.Contains("places ouvrières")), tout);
            Assert.IsTrue(notes.Contains("pas de route devant l'entrée"), tout);
        }

        [Test]
        public void UnLogementDemoliFaitDemenagerOuPartirAvecLaCauseEcrite()
        {
            Ville v = VilleDuRegistre();
            List<Habitant> avant = new List<Habitant>(v.Registre.MettreAJour(v));
            Amenagement demoli = avant[0].Logement;
            List<Habitant> concernes = avant.FindAll(h => h.Logement == demoli);
            v.Demolir(demoli);
            List<Habitant> apres = v.Registre.MettreAJour(v);
            foreach (Habitant h in concernes)
            {
                if (!apres.Contains(h)) continue;   // plus de place nulle part : la personne a quitté la ville
                Assert.AreNotSame(demoli, h.Logement);
                StringAssert.Contains("a été démoli", h.Histoire);
            }
            foreach (Habitant h in apres) Assert.AreNotSame(demoli, h.Logement, "personne n'habite un logement démoli");
        }

        [Test]
        public void LEchantillonRessembleALaVille()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 12);
            Assert.Greater(v.Population, 20);
            System.Collections.Generic.List<Habitant> gens = Recensement.Echantillon(v);
            Assert.AreEqual(v.Population / (float)Recensement.HabitantsParPersonne, gens.Count, 2f, "une personne suivie pour dix habitants");

            int sansEmploi = 0;
            foreach (Habitant h in gens)
            {
                Logement l = h.Logement as Logement;
                Assert.IsNotNull(l, "chacun a un logement");
                Assert.IsTrue(l.EstConnecte);
                Assert.AreEqual(l.Classe, h.Classe, "logé dans un logement de sa classe");
                if (h.Emploi == null) sansEmploi++;
                else Assert.Greater(Recensement.EmploisDe(h.Emploi, h.Classe), 0, "son employeur emploie bien sa classe");
            }
            Assert.AreEqual(v.PersonneChomage / (float)Recensement.HabitantsParPersonne, sansEmploi, 2f, "le chômage de l'échantillon suit celui de la ville");
        }

        [Test]
        public void LesMemesPersonnesDUnMoisALAutre()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 12);
            System.Collections.Generic.List<Habitant> avant = Recensement.Echantillon(v);
            System.Collections.Generic.List<Habitant> apres = Recensement.Echantillon(v);
            Assert.AreEqual(avant.Count, apres.Count);
            for (int i = 0; i < avant.Count; i++)
            {
                Assert.AreEqual(avant[i].Cle, apres[i].Cle);
                Assert.AreEqual(avant[i].Nom, apres[i].Nom);
            }
            Assert.AreEqual(0, Recensement.Echantillon(Outils.VilleVide()).Count, "ville vide, personne");
        }

        [Test]
        public void UnePersonnePourDixHabitantsMemeDansUneGrandeVille()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 60);
            for (int x = 1; x < 50; x++)
            {
                Outils.AuDessus(v, "Immeuble d'Ouvriers", x);
                Outils.EnDessous(v, "Immeuble d'Ouvriers", x);
            }
            v.CalculLogements();
            v.PopulationOuvriere = v.CapaciteLogementOuvriere;
            v.Population = v.PopulationOuvriere;
            Assert.Greater(v.Population, 5000);
            Assert.AreEqual(v.Population / 10f, Recensement.Echantillon(v).Count, 3f);
        }
    }
}
