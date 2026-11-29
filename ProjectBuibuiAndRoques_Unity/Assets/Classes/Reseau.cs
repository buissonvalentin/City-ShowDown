using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>Résultat de l'examen d'un tracé de route avant sa construction.</summary>
    public class DevisRoute
    {
        /// <summary>Toutes les cases du tracé, dans l'ordre.</summary>
        public List<Vector2Int> Cases = new List<Vector2Int>();
        /// <summary>Cases où une route sera réellement posée (les cases déjà en route sont gratuites).</summary>
        public List<Vector2Int> Nouvelles = new List<Vector2Int>();
        /// <summary>Cases occupées par un bâtiment ou hors de la carte : elles empêchent le tracé.</summary>
        public List<Vector2Int> Bloquees = new List<Vector2Int>();
        public int Cout;
        public bool Finance;

        public bool Constructible
        {
            get { return Bloquees.Count == 0 && Finance && Nouvelles.Count > 0; }
        }
    }

    /// <summary>
    /// Calculs sur le réseau routier, indépendants de l'affichage : itinéraire entre deux cases,
    /// tracé d'une route d'un point à un autre, devis et construction du tracé.
    /// </summary>
    public static class Reseau
    {
        static readonly Vector2Int[] Voisins = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        public static bool EstRoute(Terrain map, int x, int y)
        {
            return x >= 0 && y >= 0 && x < map.Taille && y < map.Taille && map.Carte[y, x] is Route;
        }

        /// <summary>Plus court chemin par la route entre deux cases, extrémités comprises ; null s'il n'y en a pas.</summary>
        public static List<Vector2Int> PlusCourtChemin(Terrain map, Vector2Int depart, Vector2Int arrivee)
        {
            if (!EstRoute(map, depart.x, depart.y) || !EstRoute(map, arrivee.x, arrivee.y)) return null;
            int taille = map.Taille;
            int[] precedent = new int[taille * taille];
            for (int i = 0; i < precedent.Length; i++) precedent[i] = -1;
            Queue<Vector2Int> file = new Queue<Vector2Int>();
            file.Enqueue(depart);
            precedent[depart.y * taille + depart.x] = depart.y * taille + depart.x;
            bool atteint = false;
            while (file.Count > 0)
            {
                Vector2Int c = file.Dequeue();
                if (c == arrivee) { atteint = true; break; }
                foreach (Vector2Int d in Voisins)
                {
                    Vector2Int n = c + d;
                    if (!EstRoute(map, n.x, n.y) || precedent[n.y * taille + n.x] >= 0) continue;
                    precedent[n.y * taille + n.x] = c.y * taille + c.x;
                    file.Enqueue(n);
                }
            }
            if (!atteint) return null;

            List<Vector2Int> chemin = new List<Vector2Int>();
            int courant = arrivee.y * taille + arrivee.x;
            int origine = depart.y * taille + depart.x;
            while (true)
            {
                chemin.Add(new Vector2Int(courant % taille, courant / taille));
                if (courant == origine) break;
                courant = precedent[courant];
            }
            chemin.Reverse();
            return chemin;
        }

        /// <summary>
        /// Cases d'un tracé en équerre entre deux points : d'abord le long de l'axe le plus long,
        /// puis le long de l'autre. Deux points alignés donnent une ligne droite.
        /// </summary>
        public static List<Vector2Int> TraceEnEquerre(Vector2Int depart, Vector2Int arrivee)
        {
            List<Vector2Int> cases = new List<Vector2Int>();
            int dx = arrivee.x - depart.x, dy = arrivee.y - depart.y;
            bool horizontalDAbord = Math.Abs(dx) >= Math.Abs(dy);
            Vector2Int c = depart;
            cases.Add(c);
            for (int passe = 0; passe < 2; passe++)
            {
                bool horizontal = (passe == 0) == horizontalDAbord;
                int pas = horizontal ? Math.Sign(dx) : Math.Sign(dy);
                int longueur = horizontal ? Math.Abs(dx) : Math.Abs(dy);
                for (int i = 0; i < longueur; i++)
                {
                    c += horizontal ? new Vector2Int(pas, 0) : new Vector2Int(0, pas);
                    cases.Add(c);
                }
            }
            return cases;
        }

        /// <summary>Examine un tracé : ce qu'il coûte, ce qui le bloque, si la ville peut le payer.</summary>
        public static DevisRoute Evaluer(Ville ville, List<Vector2Int> cases)
        {
            DevisRoute devis = new DevisRoute();
            devis.Cases = cases;
            int prix = Catalogue.Creer("Route").Prix;
            Terrain map = ville.Map;
            foreach (Vector2Int c in cases)
            {
                if (c.x < 0 || c.y < 0 || c.x >= map.Taille || c.y >= map.Taille) { devis.Bloquees.Add(c); continue; }
                Amenagement occupant = map.Carte[c.y, c.x];
                if (occupant is Route) continue;
                if (occupant != null) { devis.Bloquees.Add(c); continue; }
                devis.Nouvelles.Add(c);
            }
            devis.Cout = devis.Nouvelles.Count * prix;
            devis.Finance = ville.Argent >= devis.Cout;
            return devis;
        }

        /// <summary>Pose les routes d'un tracé constructible et renvoie celles qui ont été créées.</summary>
        public static List<Amenagement> Construire(Ville ville, DevisRoute devis)
        {
            List<Amenagement> posees = new List<Amenagement>();
            if (devis == null || !devis.Constructible) return posees;
            foreach (Vector2Int c in devis.Nouvelles)
            {
                Amenagement route = Catalogue.Creer("Route", c.x, c.y);
                if (ville.PlacerUnAmenagement(route)) posees.Add(route);
            }
            return posees;
        }
    }
}
