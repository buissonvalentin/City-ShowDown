using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Voisinage et trafic : ce qui fait que l'emplacement d'un bâtiment compte.
    /// - Voisinage : une usine ou une centrale gêne les logements proches, un parc, un monument,
    ///   un lieu de culture ou une forêt les valorise. Chaque logement reçoit une note d'agrément.
    /// - Trafic : chaque bâtiment envoie des véhicules vers la sortie de la ville par le plus court chemin ;
    ///   une route trop chargée crée des embouteillages, une avenue en absorbe bien plus.
    /// </summary>
    public partial class Ville
    {
        float agrementAisee, agrementMoyenne, agrementOuvriere;
        float embouteillage;
        float[,] charge;
        int[] distanceSortie;

        #region Voisinage

        /// <summary>Distance, en cases, entre les emprises de deux aménagements (0 s'ils se touchent).</summary>
        public static int Distance(int x, int y, int taille, Amenagement b)
        {
            int dx = Math.Max(0, Math.Max(x - (b.PosX + b.Taille - 1), b.PosX - (x + taille - 1)));
            int dy = Math.Max(0, Math.Max(y - (b.PosY + b.Taille - 1), b.PosY - (y + taille - 1)));
            return Math.Max(0, Math.Max(dx, dy) - 1);
        }

        /// <summary>Rayon, en cases, jusqu'où un bâtiment polluant gêne ses voisins (0 s'il ne gêne pas).</summary>
        public static int RayonDeNuisance(Amenagement a)
        {
            return a.Pollution > 0 ? Equilibrage.RayonNuisanceDeBase + a.Pollution / 4 : 0;
        }

        /// <summary>Rayon, en cases, jusqu'où un bâtiment valorise ses voisins (0 s'il ne valorise pas).</summary>
        public static int RayonDAgrement(Amenagement a)
        {
            Tourisme t = a as Tourisme;
            if (t != null) return Math.Min(10, 4 + t.ImpactTourisme / 2);
            if (a is Culture) return 5;
            return 0;
        }

        /// <summary>Force de l'agrément apporté par un bâtiment à un voisin qui le touche.</summary>
        public static float ForceDAgrement(Amenagement a)
        {
            Tourisme t = a as Tourisme;
            if (t != null) return Math.Min(40f, t.ImpactTourisme * 5f);
            Culture c = a as Culture;
            if (c != null) return c.NiveauCulture * 6f;
            return 0f;
        }

        /// <summary>
        /// Effet d'un bâtiment sur un emplacement donné : négatif pour une nuisance, positif pour un agrément,
        /// nul s'il est trop loin. L'effet décroît avec la distance.
        /// </summary>
        public static float EffetSurVoisin(Amenagement source, int x, int y, int taille)
        {
            int d = Distance(x, y, taille, source);
            float effet = 0f;
            int rayonNuisance = RayonDeNuisance(source);
            if (rayonNuisance > 0 && d <= rayonNuisance)
                effet -= source.Pollution * Equilibrage.NuisanceParPointDePollution * (1f - d / (rayonNuisance + 1f));
            int rayonAgrement = RayonDAgrement(source);
            if (rayonAgrement > 0 && d <= rayonAgrement)
                effet += ForceDAgrement(source) * (1f - d / (rayonAgrement + 1f));
            return effet;
        }

        /// <summary>
        /// Agrément d'un emplacement, de -100 (invivable) à +100 (très recherché), d'après les bâtiments reliés
        /// alentour et les forêts proches. Sert aux logements posés comme à l'aperçu avant la pose.
        /// </summary>
        public float AgrementEn(int x, int y, int taille, Amenagement ignore = null)
        {
            float total = 0f;
            foreach (Amenagement b in amenagements)
            {
                if (ReferenceEquals(b, ignore) || b is Route || b is Logement || !b.EstConnecte) continue;
                total += EffetSurVoisin(b, x, y, taille);
            }
            total += Math.Min(Equilibrage.AgrementMaxDesForets, map.ForetsAutour(x, y, taille, 2) * Equilibrage.AgrementParCaseDeForet);
            return Math.Max(-100f, Math.Min(100f, total));
        }

        /// <summary>Note chaque logement relié et calcule l'agrément moyen de chaque classe, pondéré par les places.</summary>
        void CalculVoisinage()
        {
            float sommeA = 0, sommeM = 0, sommeO = 0;
            int placesA = 0, placesM = 0, placesO = 0;
            foreach (Amenagement a in amenagements)
            {
                Logement l = a as Logement;
                if (l == null) continue;
                l.Agrement = l.EstConnecte ? AgrementEn(l.PosX, l.PosY, l.Taille, l) : 0f;
                if (!l.EstConnecte) continue;
                if (l.Classe == ClasseSocial.aisee) { sommeA += l.Agrement * l.CapaciteMax; placesA += l.CapaciteMax; }
                else if (l.Classe == ClasseSocial.moyenne) { sommeM += l.Agrement * l.CapaciteMax; placesM += l.CapaciteMax; }
                else { sommeO += l.Agrement * l.CapaciteMax; placesO += l.CapaciteMax; }
            }
            agrementAisee = placesA > 0 ? sommeA / placesA : 0f;
            agrementMoyenne = placesM > 0 ? sommeM / placesM : 0f;
            agrementOuvriere = placesO > 0 ? sommeO / placesO : 0f;
        }

        /// <summary>Agrément moyen des logements d'une classe, de -100 à +100.</summary>
        public float AgrementDeClasse(ClasseSocial classe)
        {
            return classe == ClasseSocial.aisee ? agrementAisee : classe == ClasseSocial.moyenne ? agrementMoyenne : agrementOuvriere;
        }

        /// <summary>Agrément moyen de toute la ville, pondéré par la population de chaque classe.</summary>
        public float AgrementMoyen
        {
            get
            {
                if (population <= 0) return 0f;
                return (populationAisee * agrementAisee + populationMoyenne * agrementMoyenne + populationOuvriere * agrementOuvriere) / population;
            }
        }

        #endregion

        #region Trafic

        /// <summary>Embouteillages de la ville, de 0 (fluide) à 100 (tout est bloqué).</summary>
        public float Embouteillage { get { return embouteillage; } }

        /// <summary>Véhicules qu'un aménagement envoie chaque mois vers la sortie de la ville.</summary>
        public float TraficDe(Amenagement a)
        {
            if (a is Route || !a.EstConnecte) return 0f;
            Logement l = a as Logement;
            if (l != null)
            {
                int capacite = l.Classe == ClasseSocial.aisee ? capaciteLogementAisee : l.Classe == ClasseSocial.moyenne ? capaciteLogementMoyenne : capaciteLogementOuvriere;
                int pop = l.Classe == ClasseSocial.aisee ? populationAisee : l.Classe == ClasseSocial.moyenne ? populationMoyenne : populationOuvriere;
                float occupation = capacite > 0 ? Math.Min(1f, (float)pop / capacite) : 0f;
                return l.CapaciteMax * occupation / Equilibrage.PersonnesParVehicule;
            }
            IEmployable e = a as IEmployable;
            if (e != null) return (e.NbrEmployeActuelAise + e.NbrEmployeActuelMoyenne + e.NbrEmployeActuelOuvriere) / Equilibrage.PersonnesParVehicule;
            Bureau b = a as Bureau;
            if (b != null) return (b.EmploisAises + b.EmploisMoyens) / Equilibrage.PersonnesParVehicule;
            Tourisme t = a as Tourisme;
            if (t != null) return t.ImpactTourisme * 2f;
            return 1f;
        }

        /// <summary>Capacité d'une case de route, en véhicules par mois (0 s'il n'y a pas de route).</summary>
        public float CapaciteEn(int x, int y)
        {
            if (x < 0 || y < 0 || x >= map.Taille || y >= map.Taille) return 0f;
            Route r = map.Carte[y, x] as Route;
            if (r == null) return 0f;
            return r.EstSortie ? float.MaxValue : r.Capacite;
        }

        /// <summary>Véhicules qui passent chaque mois par une case de route.</summary>
        public float ChargeEn(int x, int y)
        {
            if (charge == null || x < 0 || y < 0 || x >= map.Taille || y >= map.Taille) return 0f;
            return charge[y, x];
        }

        /// <summary>Charge d'une case de route rapportée à sa capacité : au-delà de 1, elle est saturée.</summary>
        public float SaturationEn(int x, int y)
        {
            float capacite = CapaciteEn(x, y);
            return capacite > 0f ? ChargeEn(x, y) / capacite : 0f;
        }

        /// <summary>
        /// Fait rouler la ville : chaque bâtiment relié envoie son trafic vers la sortie par le plus court chemin,
        /// puis on mesure la part du trafic qui passe par des routes saturées.
        /// </summary>
        void CalculTrafic()
        {
            int taille = map.Taille;
            if (charge == null || charge.GetLength(0) != taille) charge = new float[taille, taille];
            else Array.Clear(charge, 0, charge.Length);
            if (distanceSortie == null || distanceSortie.Length != taille * taille) distanceSortie = new int[taille * taille];
            int[] precedent = new int[taille * taille];
            for (int i = 0; i < precedent.Length; i++) { precedent[i] = -1; distanceSortie[i] = int.MaxValue; }

            // Parcours en largeur depuis les sorties : chaque case de route connaît sa voisine vers la sortie.
            Queue<int> file = new Queue<int>();
            foreach (Amenagement a in amenagements)
            {
                Route r = a as Route;
                if (r == null || !r.EstSortie) continue;
                int cle = r.PosY * taille + r.PosX;
                distanceSortie[cle] = 0;
                precedent[cle] = cle;
                file.Enqueue(cle);
            }
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };
            while (file.Count > 0)
            {
                int c = file.Dequeue();
                int cx = c % taille, cy = c / taille;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d], ny = cy + dy[d];
                    if (nx < 0 || ny < 0 || nx >= taille || ny >= taille) continue;
                    int n = ny * taille + nx;
                    if (precedent[n] >= 0 || !(map.Carte[ny, nx] is Route)) continue;
                    precedent[n] = c;
                    distanceSortie[n] = distanceSortie[c] + 1;
                    file.Enqueue(n);
                }
            }

            // Chaque bâtiment envoie son trafic vers la sortie. Les conducteurs ne prennent pas tous le plus court
            // chemin : le trafic part par tranches, et chaque tranche choisit l'itinéraire le moins coûteux compte
            // tenu de ce que les précédentes ont déjà chargé. Une artère saturée se déleste ainsi sur les rues
            // parallèles ; quand il n'y a qu'un chemin, tout y passe comme avant.
            List<int> departs = new List<int>();
            List<float> trafics = new List<float>();
            float surLaRoute = PartDuTraficSurLaRoute;
            foreach (Amenagement a in amenagements)
            {
                float trafic = TraficDe(a) * surLaRoute;
                if (trafic <= 0f) continue;
                int depart = RouteLaPlusProcheDeLaSortie(a, taille);
                if (depart < 0) continue;
                departs.Add(depart);
                trafics.Add(trafic);
            }
            if (versLaSortie == null || versLaSortie[0].Length != taille * taille)
            {
                versLaSortie = new int[TranchesDeTrafic][];
                for (int k = 0; k < TranchesDeTrafic; k++) versLaSortie[k] = new int[taille * taille];
                coutVersLaSortie = new float[taille * taille];
            }
            for (int k = 0; k < TranchesDeTrafic; k++)
            {
                // Charge attendue une fois tout le trafic parti, d'après les tranches déjà réparties.
                TracerVersLaSortie(versLaSortie[k], taille, k == 0 ? 0f : TranchesDeTrafic / (float)k);
                for (int i = 0; i < departs.Count; i++)
                {
                    float part = trafics[i] / TranchesDeTrafic;
                    for (int c = departs[i]; ; c = versLaSortie[k][c])
                    {
                        charge[c / taille, c % taille] += part;
                        if (versLaSortie[k][c] == c) break;
                    }
                }
            }

            // Part du trafic prise dans un bouchon : pour chaque trajet, sa case la plus saturée.
            float total = 0f, bloque = 0f;
            for (int i = 0; i < departs.Count; i++)
                for (int k = 0; k < TranchesDeTrafic; k++)
                {
                    float pire = 0f;
                    for (int c = departs[i]; ; c = versLaSortie[k][c])
                    {
                        pire = Math.Max(pire, SaturationEn(c % taille, c / taille));
                        if (versLaSortie[k][c] == c) break;
                    }
                    float part = trafics[i] / TranchesDeTrafic;
                    total += part;
                    bloque += part * Math.Max(0f, Math.Min(1f, pire - 1f));
                }
            embouteillage = total > 0f ? 100f * bloque / total : 0f;
            if (CarteEnVigueur(TypeCarte.PlanMobilite)) embouteillage *= 1f - Equilibrage.BouchonsEvitesParLePlan;
        }

        /// <summary>Nombre de tranches entre lesquelles chaque bâtiment répartit son trafic.</summary>
        const int TranchesDeTrafic = 5;
        int[][] versLaSortie;
        float[] coutVersLaSortie;
        readonly Tas tasDuTrafic = new Tas();

        /// <summary>
        /// Pour chaque case de route, sa voisine sur l'itinéraire le moins coûteux vers la sortie, en comptant la
        /// charge déjà posée (multipliée par « projection » pour estimer la charge finale).
        /// </summary>
        void TracerVersLaSortie(int[] vers, int taille, float projection)
        {
            for (int i = 0; i < vers.Length; i++) { vers[i] = -1; coutVersLaSortie[i] = float.MaxValue; }
            tasDuTrafic.Vider();
            foreach (Amenagement a in amenagements)
            {
                Route r = a as Route;
                if (r == null || !r.EstSortie) continue;
                int cle = r.PosY * taille + r.PosX;
                coutVersLaSortie[cle] = 0f;
                vers[cle] = cle;
                tasDuTrafic.Ajouter(cle, 0f);
            }
            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };
            while (tasDuTrafic.Count > 0)
            {
                float cout;
                int c = tasDuTrafic.Retirer(out cout);
                if (cout > coutVersLaSortie[c]) continue;
                int cx = c % taille, cy = c / taille;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d], ny = cy + dy[d];
                    if (nx < 0 || ny < 0 || nx >= taille || ny >= taille) continue;
                    Route route = map.Carte[ny, nx] as Route;
                    if (route == null) continue;
                    int n = ny * taille + nx;
                    float saturation = route.EstSortie ? 0f : charge[ny, nx] * projection / route.Capacite;
                    float total = cout + Reseau.CoutDePassage(saturation);
                    if (total >= coutVersLaSortie[n]) continue;
                    coutVersLaSortie[n] = total;
                    vers[n] = c;
                    tasDuTrafic.Ajouter(n, total);
                }
            }
        }

        /// <summary>Case de route devant une entrée du bâtiment, la plus proche de la sortie ; -1 s'il n'y en a pas.</summary>
        int RouteLaPlusProcheDeLaSortie(Amenagement a, int taille)
        {
            int meilleure = -1;
            foreach (Cote entree in a.Entrees)
                foreach (int[] c in a.CasesDevant(entree))
                    Essayer(c[0], c[1], taille, ref meilleure);
            return meilleure;
        }

        void Essayer(int x, int y, int taille, ref int meilleure)
        {
            if (x < 0 || y < 0 || x >= taille || y >= taille) return;
            int c = y * taille + x;
            if (distanceSortie[c] == int.MaxValue) return;
            if (meilleure < 0 || distanceSortie[c] < distanceSortie[meilleure]) meilleure = c;
        }

        #endregion
    }
}
