using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>Ce que porte une case avant toute construction.</summary>
    public enum Nature { Aucune, Eau, Foret }

    public class Terrain
    {
        Amenagement[,] carte;
        int taille;
        Nature[,] nature;
        int nombreDeForets;

        /// <summary>Vrai si la carte a un relief (rivière et forêts).</summary>
        public bool AUnRelief { get { return nature != null; } }
        /// <summary>Cases de forêt encore debout.</summary>
        public int NombreDeForets { get { return nombreDeForets; } }

        public Nature NatureEn(int x, int y)
        {
            if (nature == null || x < 0 || y < 0 || x >= taille || y >= taille) return Nature.Aucune;
            return nature[y, x];
        }

        /// <summary>Cases de forêt dans l'emprise élargie de <paramref name="rayon"/> cases.</summary>
        public int ForetsAutour(int x, int y, int tailleEmprise, int rayon)
        {
            if (nature == null) return 0;
            int n = 0;
            for (int j = Math.Max(0, y - rayon); j < Math.Min(taille, y + tailleEmprise + rayon); j++)
                for (int i = Math.Max(0, x - rayon); i < Math.Min(taille, x + tailleEmprise + rayon); i++)
                    if (nature[j, i] == Nature.Foret) n++;
            return n;
        }

        /// <summary>
        /// Dessine le relief : une rivière qui traverse la carte du nord au sud en serpentant, et des bois épars.
        /// Les abords de la sortie de la ville restent dégagés. Une même graine redonne la même carte.
        /// </summary>
        public void GenererRelief(int graine)
        {
            nature = new Nature[taille, taille];
            nombreDeForets = 0;
            Random hasard = new Random(graine);

            // Rivière : large de deux cases, elle dérive d'une case de temps en temps.
            int x = taille * 2 / 5 + hasard.Next(-8, 9);
            int derive = 0;
            for (int y = 0; y < taille; y++)
            {
                if (hasard.Next(3) == 0) derive = hasard.Next(-1, 2);
                x = Math.Max(taille / 5, Math.Min(taille * 4 / 5, x + derive));
                nature[y, x] = Nature.Eau;
                nature[y, x + 1] = Nature.Eau;
            }

            // Bois : une douzaine de taches irrégulières.
            for (int b = 0; b < 12; b++)
            {
                int cx = hasard.Next(6, taille - 6), cy = hasard.Next(6, taille - 6), rayon = hasard.Next(3, 7);
                for (int j = cy - rayon; j <= cy + rayon; j++)
                    for (int i = cx - rayon; i <= cx + rayon; i++)
                    {
                        if (i < 0 || j < 0 || i >= taille || j >= taille || nature[j, i] != Nature.Aucune) continue;
                        float d = (float)Math.Sqrt((i - cx) * (i - cx) + (j - cy) * (j - cy));
                        if (d > rayon - hasard.NextDouble() * 1.5) continue;
                        // Abords de la sortie dégagés, pour que la partie puisse démarrer.
                        if (i < 12 && Math.Abs(j - Ville.SortieY) < 8) continue;
                        nature[j, i] = Nature.Foret;
                        nombreDeForets++;
                    }
            }
        }

        public Terrain(int taille)
        {
            this.taille = taille;
            carte = new Amenagement[taille, taille];
        }

        public Terrain()
        {

        }

        public int Taille
        {
            get { return taille; }
            set { taille = value; }
        }

        public Amenagement[,] Carte
        {
            get { return carte; }
        }

        public void PlacerUnBatiment(Amenagement a, Ville v)
        {
            PoserAmenagement(a);
            RecalculerConnexions(v.Amenagements);
            v.CalculLogements();
        }

        public bool VerifierPlace(Amenagement a)
        {
            if (a.PosY + a.Taille > taille || a.PosX + a.Taille > taille || a.PosX < 0 || a.PosY < 0) return false;
            

            for (int i = a.PosY; i < a.PosY + a.Taille; i++)
            {
                for (int j = a.PosX; j < a.PosX + a.Taille; j++)
                {
                    if (carte[i, j] != null) return false;
                    // Sur l'eau, seule une route peut passer : c'est un pont.
                    if (nature != null && nature[i, j] == Nature.Eau && !(a is Route)) return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Vrai si l'aménagement tient à sa position en considérant comme libres les cases de <paramref name="ignore"/>
        /// (celui qu'il remplacerait). Ne modifie rien.
        /// </summary>
        public bool PlaceLibreEnIgnorant(Amenagement a, Amenagement ignore)
        {
            if (a.PosY + a.Taille > taille || a.PosX + a.Taille > taille || a.PosX < 0 || a.PosY < 0) return false;
            for (int i = a.PosY; i < a.PosY + a.Taille; i++)
                for (int j = a.PosX; j < a.PosX + a.Taille; j++)
                {
                    if (carte[i, j] != null && !ReferenceEquals(carte[i, j], ignore)) return false;
                    if (nature != null && nature[i, j] == Nature.Eau && !(a is Route)) return false;
                }
            return true;
        }

        public Amenagement RecupererAmenagement(int z, int x)
        {
            if (z < 0 || z >= taille || x < 0 || x >= taille) return null;
            return carte[z, x];
        }

        void PoserAmenagement(Amenagement a)
        {
            for (int i = a.PosY; i < a.PosY + a.Taille; i++)
            {
                for (int j = a.PosX; j < a.PosX + a.Taille; j++)
                {
                    carte[i, j] = a;
                    // Construire sur un bois le rase, définitivement.
                    if (nature != null && nature[i, j] == Nature.Foret)
                    {
                        nature[i, j] = Nature.Aucune;
                        nombreDeForets--;
                    }
                }
            }
        }

        public void SupprimerBatiment(Amenagement a)
        {
            
            if (a != null)
            {

                for (int i = Math.Max(0, a.PosY); i < Math.Min(taille, a.PosY + a.Taille); i++)
                {
                    for (int j = Math.Max(0, a.PosX); j < Math.Min(taille, a.PosX + a.Taille); j++)
                    {
                        if (ReferenceEquals(carte[i, j], a)) carte[i, j] = null;
                    }
                }
            }
            
        }

        /// <summary>
        /// Recalcule, pour tous les bâtiments, s'ils sont reliés à une sortie de la ville par la route.
        /// Un seul parcours en largeur depuis les routes de sortie, puis un test d'adjacence par bâtiment.
        /// </summary>
        public void RecalculerConnexions(List<Amenagement> amenagements)
        {
            bool[,] routeReliee = new bool[taille, taille];
            Queue<Route> aVisiter = new Queue<Route>();

            foreach (Amenagement a in amenagements)
            {
                Route r = a as Route;
                if (r != null && r.EstSortie && DansLaCarte(r.PosY, r.PosX) && !routeReliee[r.PosY, r.PosX])
                {
                    routeReliee[r.PosY, r.PosX] = true;
                    aVisiter.Enqueue(r);
                }
            }

            int[] dy = { 0, 0, 1, -1 };
            int[] dx = { 1, -1, 0, 0 };
            while (aVisiter.Count > 0)
            {
                Route actuel = aVisiter.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int y = actuel.PosY + dy[d];
                    int x = actuel.PosX + dx[d];
                    if (!DansLaCarte(y, x) || routeReliee[y, x]) continue;
                    Route voisine = carte[y, x] as Route;
                    if (voisine == null) continue;
                    routeReliee[y, x] = true;
                    aVisiter.Enqueue(voisine);
                }
            }

            foreach (Amenagement a in amenagements)
            {
                if (a is Route)
                {
                    a.EstConnecte = DansLaCarte(a.PosY, a.PosX) && routeReliee[a.PosY, a.PosX];
                    continue;
                }
                a.EstConnecte = ToucheUneRouteReliee(a, routeReliee);
            }
        }

        bool DansLaCarte(int y, int x)
        {
            return y >= 0 && y < taille && x >= 0 && x < taille;
        }

        /// <summary>Vrai si chaque entrée du bâtiment a, juste devant elle, une route reliée à la sortie.</summary>
        bool ToucheUneRouteReliee(Amenagement a, bool[,] routeReliee)
        {
            foreach (Cote entree in a.Entrees)
            {
                bool desservie = false;
                foreach (int[] c in a.CasesDevant(entree))
                    if (DansLaCarte(c[1], c[0]) && routeReliee[c[1], c[0]]) { desservie = true; break; }
                if (!desservie) return false;
            }
            return a.Entrees.Length > 0;
        }

        /// <summary>
        /// Vrai si, à la position où on le tient, chaque entrée du bâtiment donne sur une route déjà reliée à la
        /// sortie. Ne modifie rien : sert à juger un emplacement avant d'y poser ou d'y déplacer le bâtiment.
        /// </summary>
        public bool SeraitRelie(Amenagement a)
        {
            foreach (Cote entree in a.Entrees)
            {
                bool desservie = false;
                foreach (int[] c in a.CasesDevant(entree))
                {
                    if (!DansLaCarte(c[1], c[0])) continue;
                    Route r = carte[c[1], c[0]] as Route;
                    if (r != null && r.EstConnecte) { desservie = true; break; }
                }
                if (!desservie) return false;
            }
            return a.Entrees.Length > 0;
        }

        /// <summary>Nombre d'entrées du bâtiment qui ont une route (reliée ou non) juste devant elles.</summary>
        public int EntreesSurUneRoute(Amenagement a)
        {
            int n = 0;
            foreach (Cote entree in a.Entrees)
                foreach (int[] c in a.CasesDevant(entree))
                    if (DansLaCarte(c[1], c[0]) && carte[c[1], c[0]] is Route) { n++; break; }
            return n;
        }
    }
}
