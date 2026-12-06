using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>Un habitant de la ville que l'on peut suivre : son logement, sa classe, son emploi.</summary>
    public class Habitant
    {
        /// <summary>Identifiant stable tant que le logement existe : il permet de retrouver la même personne d'un mois à l'autre.</summary>
        public string Cle;
        public string Nom;
        public ClasseSocial Classe;
        public Amenagement Logement;
        /// <summary>Bâtiment où la personne travaille, ou null si elle est au chômage.</summary>
        public Amenagement Emploi;
        /// <summary>Rang d'arrivée en ville : les plus anciens gardent leur place quand il faut choisir.</summary>
        public int Numero;
        /// <summary>Dernier changement dans sa vie (arrivée, déménagement, embauche, emploi perdu) et sa cause.</summary>
        public string Histoire;
        /// <summary>Mois de son arrivée, et ce qu'elle a vécu depuis : la gazette de fin de mandat le raconte.</summary>
        public int Arrivee, Demenagements, EmploisPerdus, Greves, Evenements;
    }

    /// <summary>
    /// Tire de la ville un échantillon d'habitants à montrer dans les rues : un pour quelques habitants réels,
    /// répartis comme eux entre les logements, les classes, les employeurs et le chômage.
    /// Le tirage est déterministe : la même ville donne les mêmes personnes.
    /// </summary>
    public static class Recensement
    {
        /// <summary>Une personne suivie pour autant d'habitants réels, quelle que soit la taille de la ville.</summary>
        public const int HabitantsParPersonne = 10;

        static readonly string[] prenoms =
        {
            "Camille", "Dominique", "Claude", "Sacha", "Alix", "Charlie", "Morgan", "Lou", "Noa", "Andréa",
            "Maxime", "Stéphane", "Yaël", "Eden", "Louison", "Marley", "Swann", "Ange", "Jade", "Léo",
            "Inès", "Hugo", "Nina", "Paul", "Zoé", "Marius", "Rose", "Jules", "Elsa", "Basile",
        };

        public static float Ratio(Ville v)
        {
            return HabitantsParPersonne;
        }

        public static List<Habitant> Echantillon(Ville v)
        {
            List<Habitant> liste = new List<Habitant>();
            if (v == null || v.Population <= 0) return liste;
            float ratio = Ratio(v);
            Classe(v, ClasseSocial.ouvriere, v.PopulationOuvriere, v.CapaciteLogementOuvriere, v.PersonneChomageOuvriere, ratio, liste);
            Classe(v, ClasseSocial.moyenne, v.PopulationMoyenne, v.CapaciteLogementMoyenne, v.PersonneChomageMoyenne, ratio, liste);
            Classe(v, ClasseSocial.aisee, v.PopulationAisee, v.CapaciteLogementAisee, v.PersonneChomageAisee, ratio, liste);
            return liste;
        }

        /// <summary>Emplois qu'un bâtiment donne en ce moment à une classe.</summary>
        public static int EmploisDe(Amenagement a, ClasseSocial classe)
        {
            if (!a.EstConnecte) return 0;
            IEmployable e = a as IEmployable;
            if (e != null)
                return classe == ClasseSocial.aisee ? e.NbrEmployeActuelAise : classe == ClasseSocial.moyenne ? e.NbrEmployeActuelMoyenne : e.NbrEmployeActuelOuvriere;
            Bureau b = a as Bureau;
            if (b != null) return classe == ClasseSocial.aisee ? b.EmploisAises : classe == ClasseSocial.moyenne ? b.EmploisMoyens : 0;
            return 0;
        }

        /// <summary>Personnes à montrer par logement pour une classe : chaque logement envoie sa part.</summary>
        internal static List<KeyValuePair<Amenagement, int>> PlacesParLogement(Ville v, ClasseSocial classe, int population, int capacite)
        {
            List<KeyValuePair<Amenagement, int>> places = new List<KeyValuePair<Amenagement, int>>();
            if (population <= 0 || capacite <= 0) return places;
            float occupation = Math.Min(1f, population / (float)capacite);
            float cumul = 0f;
            int total = 0;
            foreach (Amenagement a in v.Amenagements)
            {
                Logement l = a as Logement;
                if (l == null || !l.EstConnecte || l.Classe != classe) continue;
                cumul += l.CapaciteMax * occupation;
                int n = (int)Math.Round(cumul / HabitantsParPersonne) - total;
                if (n > 0) places.Add(new KeyValuePair<Amenagement, int>(l, n));
                total += Math.Max(0, n);
            }
            return places;
        }

        /// <summary>Postes à montrer par employeur pour une classe, dans la même proportion.</summary>
        internal static List<KeyValuePair<Amenagement, int>> PostesParEmployeur(Ville v, ClasseSocial classe)
        {
            List<KeyValuePair<Amenagement, int>> postes = new List<KeyValuePair<Amenagement, int>>();
            float cumul = 0f;
            int total = 0;
            foreach (Amenagement a in v.Amenagements)
            {
                int emplois = EmploisDe(a, classe);
                if (emplois <= 0) continue;
                cumul += emplois;
                int n = (int)Math.Round(cumul / HabitantsParPersonne) - total;
                if (n > 0) postes.Add(new KeyValuePair<Amenagement, int>(a, n));
                total += Math.Max(0, n);
            }
            return postes;
        }

        internal static string NomPour(int numero)
        {
            return NomDe(numero, 3);
        }

        static void Classe(Ville v, ClasseSocial classe, int population, int capacite, int chomeurs, float ratio, List<Habitant> liste)
        {
            if (population <= 0 || capacite <= 0) return;

            // Les logements se remplissent tous au même taux : chacun envoie sa part de personnes.
            List<Habitant> membres = new List<Habitant>();
            float occupation = Math.Min(1f, population / (float)capacite);
            float cumul = 0f;
            foreach (Amenagement a in v.Amenagements)
            {
                Logement l = a as Logement;
                if (l == null || !l.EstConnecte || l.Classe != classe) continue;
                cumul += l.CapaciteMax * occupation;
                int rang = 0;
                while (membres.Count < (int)Math.Round(cumul / ratio))
                {
                    Habitant h = new Habitant { Classe = classe, Logement = l, Cle = l.IdAmenagement + ":" + rang };
                    h.Nom = NomDe(l.IdAmenagement, rang);
                    rang++;
                    membres.Add(h);
                }
            }
            if (membres.Count == 0) return;

            // Les postes, employeur par employeur, dans la même proportion.
            List<Amenagement> postes = new List<Amenagement>();
            cumul = 0f;
            foreach (Amenagement a in v.Amenagements)
            {
                int emplois = EmploisDe(a, classe);
                if (emplois <= 0) continue;
                cumul += emplois;
                while (postes.Count < (int)Math.Round(cumul / ratio)) postes.Add(a);
            }

            // Les chômeurs sont répartis entre tous les logements, pas regroupés dans les derniers.
            int n = membres.Count;
            int sansEmploi = Math.Min(n, (int)Math.Round(chomeurs / ratio));
            int poste = 0;
            for (int i = 0; i < n; i++)
            {
                bool chomage = (i + 1) * sansEmploi / n > i * sansEmploi / n;
                if (!chomage && poste < postes.Count) membres[i].Emploi = postes[poste++];
            }
            liste.AddRange(membres);
        }

        static string NomDe(int idLogement, int rang)
        {
            int h = Math.Abs(idLogement * 7919 + rang * 104729 + 31);
            return prenoms[h % prenoms.Length] + " " + (char)('A' + (h / prenoms.Length) % 26) + ".";
        }
    }

    /// <summary>
    /// Le registre des habitants suivis : les mêmes personnes d'un mois à l'autre. Chacune garde son logement et
    /// son emploi tant que le bâtiment existe et garde de la place pour elle ; rien ne change sans cause, et la
    /// cause est écrite dans son <see cref="Habitant.Histoire"/>. Les effectifs suivent ceux de la simulation
    /// (une personne pour <see cref="Recensement.HabitantsParPersonne"/> habitants) : quand la ville grandit, des
    /// personnes arrivent ; quand elle se vide, les dernières arrivées repartent.
    /// </summary>
    public class Registre
    {
        readonly List<Habitant> habitants = new List<Habitant>();
        int prochainNumero = 1;
        int dernierTour = -1, derniersAmenagements = -1;

        public List<Habitant> Habitants { get { return habitants; } }
        /// <summary>Mouvements depuis le début : pour les contrôles.</summary>
        public int Arrivees, Departs, Demenagements, Embauches, EmploisPerdus;
        /// <summary>Échanges de postes faits par la bourse à l'emploi de proximité.</summary>
        public int Echanges;
        /// <summary>Ouvriers repoussés plus loin par l'embourgeoisement de leur immeuble.</summary>
        public int Evictions;

        /// <summary>Le registre part dans la sauvegarde : chaque personne avec son histoire, son logement et son emploi.</summary>
        internal void Capturer(EtatMandat e)
        {
            foreach (Habitant h in habitants)
                e.Habitants.Add(new EtatHabitant
                {
                    Nom = h.Nom, Histoire = h.Histoire, Classe = (int)h.Classe, Numero = h.Numero, Arrivee = h.Arrivee,
                    Demenagements = h.Demenagements, EmploisPerdus = h.EmploisPerdus, Greves = h.Greves, Evenements = h.Evenements,
                    LogementX = h.Logement != null ? h.Logement.PosX : -1, LogementY = h.Logement != null ? h.Logement.PosY : -1,
                    EmploiX = h.Emploi != null ? h.Emploi.PosX : -1, EmploiY = h.Emploi != null ? h.Emploi.PosY : -1,
                });
            e.ProchainNumero = prochainNumero;
            e.Arrivees = Arrivees; e.Departs = Departs; e.Demenagements = Demenagements; e.Embauches = Embauches;
            e.EmploisPerdus = EmploisPerdus; e.Echanges = Echanges; e.Evictions = Evictions;
        }

        /// <summary>Relit le registre : les bâtiments sont retrouvés par leur case ; une personne dont le logement a disparu n'est pas reprise.</summary>
        internal void Restaurer(EtatMandat e, Ville v)
        {
            habitants.Clear();
            Dictionary<long, Amenagement> parCase = new Dictionary<long, Amenagement>();
            foreach (Amenagement a in v.Amenagements)
                if (!(a is Route)) parCase[a.PosX * 100000L + a.PosY] = a;
            foreach (EtatHabitant eh in e.Habitants)
            {
                Amenagement logement, emploi = null;
                if (!parCase.TryGetValue(eh.LogementX * 100000L + eh.LogementY, out logement)) continue;
                if (eh.EmploiX >= 0) parCase.TryGetValue(eh.EmploiX * 100000L + eh.EmploiY, out emploi);
                habitants.Add(new Habitant
                {
                    Cle = "h" + eh.Numero, Nom = eh.Nom, Histoire = eh.Histoire, Classe = (ClasseSocial)eh.Classe, Numero = eh.Numero, Arrivee = eh.Arrivee,
                    Demenagements = eh.Demenagements, EmploisPerdus = eh.EmploisPerdus, Greves = eh.Greves, Evenements = eh.Evenements,
                    Logement = logement, Emploi = emploi,
                });
            }
            prochainNumero = Math.Max(1, e.ProchainNumero);
            Arrivees = e.Arrivees; Departs = e.Departs; Demenagements = e.Demenagements; Embauches = e.Embauches;
            EmploisPerdus = e.EmploisPerdus; Echanges = e.Echanges; Evictions = e.Evictions;
            dernierTour = -1;
            derniersAmenagements = -1;
        }

        /// <summary>Met le registre en accord avec la ville et rend les habitants (toujours les mêmes objets).</summary>
        public List<Habitant> MettreAJour(Ville v)
        {
            if (v == null) return habitants;
            if (v.NumeroTour == dernierTour && v.Amenagements.Count == derniersAmenagements) return habitants;
            // La bourse à l'emploi se tient tous les six mois, et chaque fois qu'un logement ou un employeur est posé.
            bool bourse = (v.NumeroTour != dernierTour && v.NumeroTour % 6 == 0) || v.Amenagements.Count > derniersAmenagements;
            dernierTour = v.NumeroTour;
            derniersAmenagements = v.Amenagements.Count;
            HashSet<Amenagement> debout = new HashSet<Amenagement>(v.Amenagements);
            Classe(v, debout, ClasseSocial.ouvriere, v.PopulationOuvriere, v.CapaciteLogementOuvriere, v.PersonneChomageOuvriere);
            Classe(v, debout, ClasseSocial.moyenne, v.PopulationMoyenne, v.CapaciteLogementMoyenne, v.PersonneChomageMoyenne);
            Classe(v, debout, ClasseSocial.aisee, v.PopulationAisee, v.CapaciteLogementAisee, v.PersonneChomageAisee);
            if (bourse)
            {
                Bourse(v, ClasseSocial.ouvriere);
                Bourse(v, ClasseSocial.moyenne);
                Bourse(v, ClasseSocial.aisee);
            }
            return habitants;
        }

        static int Trajet(Habitant h, Amenagement emploi)
        {
            return Ville.Distance(h.Logement.PosX, h.Logement.PosY, h.Logement.Taille, emploi);
        }

        /// <summary>
        /// Bourse à l'emploi de proximité : deux personnes de la même classe échangent leurs postes quand, à elles
        /// deux, elles y gagnent au moins <see cref="Equilibrage.GainMinDeLaBourse"/> cases et qu'aucune n'y perd.
        /// Chacune garde son nom, son logement et son rang ; seul l'employeur change, et la raison est écrite dans
        /// son histoire. Au plus une personne sur dix change de poste à chaque bourse.
        /// </summary>
        public int Bourse(Ville v, ClasseSocial classe)
        {
            List<Habitant> actifs = new List<Habitant>();
            foreach (Habitant h in habitants)
                if (h.Classe == classe && h.Emploi != null && h.Logement != null) actifs.Add(h);
            int plafond = Math.Max(1, actifs.Count / 20), faits = 0;
            HashSet<Habitant> servis = new HashSet<Habitant>();
            for (int i = 0; i < actifs.Count && faits < plafond; i++)
            {
                Habitant a = actifs[i];
                if (servis.Contains(a)) continue;
                int da = Trajet(a, a.Emploi);
                if (da < Equilibrage.GainMinDeLaBourse) continue;
                Habitant meilleur = null;
                int gainMax = Equilibrage.GainMinDeLaBourse - 1, gainDeA = 0, gainDeB = 0;
                foreach (Habitant b in actifs)
                {
                    if (b == a || b.Emploi == a.Emploi || servis.Contains(b)) continue;
                    int nda = Trajet(a, b.Emploi);
                    if (nda >= da) continue;
                    int db = Trajet(b, b.Emploi), ndb = Trajet(b, a.Emploi);
                    if (ndb > db) continue;
                    int gain = da - nda + db - ndb;
                    if (gain > gainMax) { gainMax = gain; meilleur = b; gainDeA = da - nda; gainDeB = db - ndb; }
                }
                if (meilleur == null) continue;
                Amenagement ancien = a.Emploi;
                a.Emploi = meilleur.Emploi;
                meilleur.Emploi = ancien;
                a.Histoire = "a changé d'employeur au mois " + v.NumeroTour + " pour se rapprocher de chez soi : « " + a.Emploi.NomAffiche + " », " + gainDeA + " cases de moins";
                meilleur.Histoire = gainDeB > 0
                    ? "a changé d'employeur au mois " + v.NumeroTour + " pour se rapprocher de chez soi : « " + meilleur.Emploi.NomAffiche + " », " + gainDeB + " cases de moins"
                    : "a échangé son poste au mois " + v.NumeroTour + " avec un collègue qui habitait loin du sien : « " + meilleur.Emploi.NomAffiche + " », pas plus loin de chez soi";
                servis.Add(a);
                servis.Add(meilleur);
                faits++;
                Echanges++;
            }
            return faits;
        }

        static string Pourquoi(Amenagement a, HashSet<Amenagement> debout, string sinon)
        {
            if (!debout.Contains(a)) return "« " + a.NomAffiche + " » a été démoli";
            if (!a.EstConnecte) return "« " + a.NomAffiche + " » n'est plus relié à la route";
            return sinon;
        }

        /// <summary>Personnes qu'un bâtiment peut loger ou employer, à raison d'une pour dix places.</summary>
        static int Part(int places)
        {
            return places <= 0 ? 0 : (places + Recensement.HabitantsParPersonne - 1) / Recensement.HabitantsParPersonne;
        }

        /// <summary>Parmi les bâtiments qui ont encore de la place, le moins rempli.</summary>
        static Amenagement LeMoinsRempli(List<Amenagement> lieux, Dictionary<Amenagement, int> places, Dictionary<Amenagement, int> occupes)
        {
            Amenagement choisi = null;
            float taux = float.MaxValue;
            foreach (Amenagement a in lieux)
            {
                int n;
                occupes.TryGetValue(a, out n);
                if (n >= places[a]) continue;
                float t = n / (float)places[a];
                if (t < taux) { taux = t; choisi = a; }
            }
            return choisi;
        }

        void Classe(Ville v, HashSet<Amenagement> debout, ClasseSocial classe, int population, int capacite, int chomeurs)
        {
            string mois = "au mois " + v.NumeroTour;
            List<Habitant> membres = new List<Habitant>();
            foreach (Habitant h in habitants) if (h.Classe == classe) membres.Add(h);

            // --- Les logements. Personne ne bouge tant que son logement est debout et relié : seul le nombre
            // total de personnes suit la population de la classe.
            List<Amenagement> logements = new List<Amenagement>();
            Dictionary<Amenagement, int> places = new Dictionary<Amenagement, int>(), loges = new Dictionary<Amenagement, int>();
            int placesEnTout = 0;
            foreach (Amenagement a in v.Amenagements)
            {
                Logement l = a as Logement;
                if (l == null || !l.EstConnecte || l.Classe != classe) continue;
                logements.Add(l);
                places[l] = Part(l.CapaciteMax);
                placesEnTout += places[l];
            }
            int cible = Math.Min(placesEnTout, (int)Math.Round(Math.Min(population, capacite) / (float)Recensement.HabitantsParPersonne));

            List<Habitant> aReloger = new List<Habitant>();
            foreach (Habitant h in membres)
            {
                int n;
                loges.TryGetValue(h.Logement, out n);
                if (places.ContainsKey(h.Logement) && n < places[h.Logement]) loges[h.Logement] = n + 1;
                else aReloger.Add(h);
            }
            // Qui a perdu son toit emménage au plus près, là où il reste de la place ; sinon il quitte la ville.
            foreach (Habitant h in aReloger)
            {
                Amenagement nouveau = null;
                int plusPres = int.MaxValue;
                foreach (Amenagement l in logements)
                {
                    int n;
                    loges.TryGetValue(l, out n);
                    if (n >= places[l]) continue;
                    int d = Ville.Distance(h.Logement.PosX, h.Logement.PosY, h.Logement.Taille, l);
                    if (d < plusPres) { plusPres = d; nouveau = l; }
                }
                if (nouveau == null) { Partir(h, membres); continue; }
                Logement quitte = h.Logement as Logement;
                bool chasse = quitte != null && quitte.Gentrifie && classe == ClasseSocial.ouvriere && debout.Contains(quitte);
                string cause = chasse ? "« " + quitte.NomAffiche + " » s'est embourgeoisé, les loyers ont trop monté (" + plusPres + " cases plus loin)"
                    : Pourquoi(h.Logement, debout, "son logement n'a plus de place");
                if (chasse) Evictions++;
                loges[nouveau] = (loges.ContainsKey(nouveau) ? loges[nouveau] : 0) + 1;
                h.Logement = nouveau;
                h.Histoire = "a déménagé " + mois + " : " + cause;
                h.Demenagements++;
                Demenagements++;
            }
            // La classe a moins d'habitants : les derniers arrivés repartent.
            for (int i = membres.Count - 1; i >= 0 && membres.Count > cible; i--)
            {
                loges[membres[i].Logement]--;
                Partir(membres[i], membres);
            }
            // Elle en a plus : de nouvelles personnes s'installent, dans les logements les moins remplis.
            while (membres.Count < cible)
            {
                Amenagement l = LeMoinsRempli(logements, places, loges);
                if (l == null) break;
                loges[l] = (loges.ContainsKey(l) ? loges[l] : 0) + 1;
                Habitant h = new Habitant { Classe = classe, Logement = l, Numero = prochainNumero++ };
                h.Cle = "h" + h.Numero;
                h.Nom = Recensement.NomPour(h.Numero);
                h.Histoire = "en ville depuis le mois " + v.NumeroTour;
                h.Arrivee = v.NumeroTour;
                habitants.Add(h);
                membres.Add(h);
                Arrivees++;
            }

            // --- Les emplois. Chacun garde son poste tant que son employeur emploie encore sa classe : seul le
            // nombre total de personnes au travail suit celui de la simulation.
            List<Amenagement> employeurs = new List<Amenagement>();
            Dictionary<Amenagement, int> postes = new Dictionary<Amenagement, int>(), pourvus = new Dictionary<Amenagement, int>();
            int postesEnTout = 0;
            foreach (Amenagement a in v.Amenagements)
            {
                int n = Part(Recensement.EmploisDe(a, classe));
                if (n <= 0) continue;
                employeurs.Add(a);
                postes[a] = n;
                postesEnTout += n;
            }
            int sansEmploi = Math.Min(membres.Count, (int)Math.Round(chomeurs / (float)Recensement.HabitantsParPersonne));
            int aEmployer = Math.Min(membres.Count - sansEmploi, postesEnTout);
            int employes = 0;
            foreach (Habitant h in membres)
            {
                if (h.Emploi == null) continue;
                int n;
                pourvus.TryGetValue(h.Emploi, out n);
                if (postes.ContainsKey(h.Emploi) && n < postes[h.Emploi])
                {
                    pourvus[h.Emploi] = n + 1;
                    employes++;
                    continue;
                }
                h.Histoire = "a perdu son emploi " + mois + " : " + Pourquoi(h.Emploi, debout, "« " + h.Emploi.NomAffiche + " » a réduit ses effectifs");
                h.Emploi = null;
                h.EmploisPerdus++;
                EmploisPerdus++;
            }
            // Plus de chômage dans la classe : les derniers embauchés perdent leur poste.
            for (int i = membres.Count - 1; i >= 0 && employes > aEmployer; i--)
            {
                Habitant h = membres[i];
                if (h.Emploi == null) continue;
                pourvus[h.Emploi]--;
                h.Histoire = "a perdu son emploi " + mois + " : l'emploi recule dans sa classe";
                h.Emploi = null;
                h.EmploisPerdus++;
                employes--;
                EmploisPerdus++;
            }
            // Des postes à pourvoir : l'employeur le moins pourvu embauche la personne sans emploi qui habite le plus près.
            while (employes < aEmployer)
            {
                Amenagement employeur = LeMoinsRempli(employeurs, postes, pourvus);
                if (employeur == null) break;
                Habitant choisi = null;
                int plusPres = int.MaxValue;
                foreach (Habitant h in membres)
                {
                    if (h.Emploi != null) continue;
                    int d = Ville.Distance(h.Logement.PosX, h.Logement.PosY, h.Logement.Taille, employeur);
                    if (d < plusPres) { plusPres = d; choisi = h; }
                }
                if (choisi == null) break;
                choisi.Emploi = employeur;
                choisi.Histoire = "travaille à « " + employeur.NomAffiche + " » depuis le mois " + v.NumeroTour;
                pourvus[employeur] = (pourvus.ContainsKey(employeur) ? pourvus[employeur] : 0) + 1;
                employes++;
                Embauches++;
            }
        }

        void Partir(Habitant h, List<Habitant> membres)
        {
            habitants.Remove(h);
            membres.Remove(h);
            Departs++;
        }
    }

    public partial class Ville
    {
        Registre registre;
        /// <summary>Les habitants que l'on suit dans les rues, persistants d'un mois à l'autre.</summary>
        public Registre Registre { get { return registre ?? (registre = new Registre()); } }
    }
}
