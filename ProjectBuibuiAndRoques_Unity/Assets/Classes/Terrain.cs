using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ProjectRoquesAndBuiBui
{
    public class Terrain
    {
        Amenagement[,] carte;
        int taille;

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
                }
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

        bool ToucheUneRouteReliee(Amenagement a, bool[,] routeReliee)
        {
            for (int i = a.PosY; i < a.PosY + a.Taille; i++)
            {
                if (DansLaCarte(i, a.PosX - 1) && routeReliee[i, a.PosX - 1]) return true;
                if (DansLaCarte(i, a.PosX + a.Taille) && routeReliee[i, a.PosX + a.Taille]) return true;
            }
            for (int j = a.PosX; j < a.PosX + a.Taille; j++)
            {
                if (DansLaCarte(a.PosY - 1, j) && routeReliee[a.PosY - 1, j]) return true;
                if (DansLaCarte(a.PosY + a.Taille, j) && routeReliee[a.PosY + a.Taille, j]) return true;
            }
            return false;
        }
    }
}
