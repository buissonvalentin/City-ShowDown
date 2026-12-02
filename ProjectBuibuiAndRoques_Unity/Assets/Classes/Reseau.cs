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
        /// <summary>Cases de route ordinaire que le tracé d'une avenue vient remplacer.</summary>
        public List<Vector2Int> ARemplacer = new List<Vector2Int>();
        /// <summary>Nombre de cases posées sur l'eau (ponts).</summary>
        public int Ponts;
        /// <summary>« Route » ou « Avenue ».</summary>
        public string NomRoute = "Route";
        /// <summary>Vrai si la ville n'a pas encore débloqué ce type de voie.</summary>
        public bool Verrouille;
        public int Cout;
        public bool Finance;

        public bool Constructible
        {
            get { return Bloquees.Count == 0 && Finance && !Verrouille && Nouvelles.Count + ARemplacer.Count > 0; }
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

        /// <summary>
        /// Une avenue tient dans la même case qu'une route : ses quatre voies sont prises sur les trottoirs.
        /// On peut donc élargir une rue sans toucher aux bâtiments qui la bordent.
        /// </summary>
        public static bool EstAvenue(Terrain map, int x, int y)
        {
            if (x < 0 || y < 0 || x >= map.Taille || y >= map.Taille) return false;
            Route route = map.Carte[y, x] as Route;
            return route != null && route.Capacite >= Equilibrage.CapaciteAvenue;
        }

        /// <summary>Plus court chemin par la route entre deux cases, extrémités comprises ; null s'il n'y en a pas.</summary>
        /// <summary>Vrai si la case est une route frappée du tampon « Interdit aux camions ».</summary>
        public static bool SansCamions(Terrain map, int x, int y)
        {
            if (x < 0 || y < 0 || x >= map.Taille || y >= map.Taille) return false;
            Route route = map.Carte[y, x] as Route;
            return route != null && route.SansCamions;
        }

        /// <summary>Pose ou retire le tampon sur une case de route (jamais sur la sortie de la ville). Rend vrai si la case a changé.</summary>
        public static bool InterdireAuxCamions(Terrain map, int x, int y, bool interdit)
        {
            if (x < 0 || y < 0 || x >= map.Taille || y >= map.Taille) return false;
            Route route = map.Carte[y, x] as Route;
            if (route == null || route.EstSortie || route.SansCamions == interdit) return false;
            route.SansCamions = interdit;
            return true;
        }

        static int VoisinsEnRoute(Terrain map, Vector2Int c)
        {
            int n = 0;
            foreach (Vector2Int d in Voisins) if (EstRoute(map, c.x + d.x, c.y + d.y)) n++;
            return n;
        }

        /// <summary>
        /// Le tronçon auquel appartient une case de route : la rue, virages compris, d'un carrefour au suivant
        /// (carrefours et sortie de la ville exclus). Un carrefour est un tronçon à lui seul.
        /// </summary>
        public static List<Vector2Int> Troncon(Terrain map, int x, int y)
        {
            List<Vector2Int> cases = new List<Vector2Int>();
            if (!EstRoute(map, x, y) || (map.Carte[y, x] as Route).EstSortie) return cases;
            Vector2Int origine = new Vector2Int(x, y);
            cases.Add(origine);
            if (VoisinsEnRoute(map, origine) > 2) return cases;
            HashSet<Vector2Int> vus = new HashSet<Vector2Int> { origine };
            foreach (Vector2Int d in Voisins)
            {
                Vector2Int c = origine + d;
                while (EstRoute(map, c.x, c.y) && !vus.Contains(c) && VoisinsEnRoute(map, c) <= 2 && !(map.Carte[c.y, c.x] as Route).EstSortie)
                {
                    vus.Add(c);
                    cases.Add(c);
                    Vector2Int suite = c;
                    foreach (Vector2Int e in Voisins)
                        if (EstRoute(map, c.x + e.x, c.y + e.y) && !vus.Contains(c + e)) { suite = c + e; break; }
                    if (suite == c) break;
                    c = suite;
                }
            }
            return cases;
        }

        /// <summary>Frappe (ou rouvre) tout un tronçon d'un seul geste. Rend le nombre de cases changées.</summary>
        public static int InterdireLeTroncon(Terrain map, int x, int y, bool interdit)
        {
            int n = 0;
            foreach (Vector2Int c in Troncon(map, x, y)) if (InterdireAuxCamions(map, c.x, c.y, interdit)) n++;
            return n;
        }

        /// <param name="camion">Vrai pour un camion : il évite les tronçons interdits (sauf la première et la dernière case).</param>
        public static List<Vector2Int> PlusCourtChemin(Terrain map, Vector2Int depart, Vector2Int arrivee, bool camion = false)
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
                    if (camion && n != arrivee && SansCamions(map, n.x, n.y)) continue;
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

        /// <summary>
        /// Examine un tracé : ce qu'il coûte, ce qui le bloque, si la ville peut le payer.
        /// Une case sur l'eau est un pont, plus cher. Une avenue tracée sur une route ordinaire la remplace.
        /// </summary>
        public static DevisRoute Evaluer(Ville ville, List<Vector2Int> cases, string nomRoute = "Route")
        {
            DevisRoute devis = new DevisRoute();
            devis.Cases = cases;
            devis.NomRoute = nomRoute;
            Amenagement modele = Catalogue.Creer(nomRoute);
            devis.Verrouille = !ville.EstDebloque(modele);
            int prix = modele.Prix;
            Terrain map = ville.Map;
            foreach (Vector2Int c in cases)
            {
                if (c.x < 0 || c.y < 0 || c.x >= map.Taille || c.y >= map.Taille) { devis.Bloquees.Add(c); continue; }
                Amenagement occupant = map.Carte[c.y, c.x];
                Route route = occupant as Route;
                if (route != null)
                {
                    if (route.Nom != nomRoute && nomRoute == "Avenue" && !route.EstSortie)
                    {
                        devis.ARemplacer.Add(c);
                        devis.Cout += prix;
                    }
                    continue;
                }
                if (occupant != null) { devis.Bloquees.Add(c); continue; }
                devis.Nouvelles.Add(c);
                bool pont = map.NatureEn(c.x, c.y) == Nature.Eau;
                if (pont) devis.Ponts++;
                devis.Cout += prix * (pont ? Equilibrage.MultiplicateurPont : 1);
            }
            devis.Finance = ville.Argent >= devis.Cout;
            return devis;
        }

        /// <summary>
        /// Devis pour passer en avenue, d'un seul geste, toutes les routes ordinaires chargées
        /// à plus de <paramref name="seuil"/> de leur capacité.
        /// </summary>
        public static DevisRoute DevisDesRoutesSaturees(Ville ville, float seuil = 0.8f)
        {
            List<Vector2Int> cases = new List<Vector2Int>();
            foreach (Amenagement a in ville.Amenagements)
            {
                Route r = a as Route;
                if (r == null || r.EstSortie || r.Nom != "Route") continue;
                if (ville.SaturationEn(r.PosX, r.PosY) >= seuil) cases.Add(new Vector2Int(r.PosX, r.PosY));
            }
            return Evaluer(ville, cases, "Avenue");
        }

        /// <summary>
        /// Pose les voies d'un tracé constructible et renvoie celles qui ont été créées.
        /// Les routes remplacées par une avenue sont ajoutées à <paramref name="retirees"/>.
        /// </summary>
        public static List<Amenagement> Construire(Ville ville, DevisRoute devis, List<Amenagement> retirees = null)
        {
            List<Amenagement> posees = new List<Amenagement>();
            if (devis == null || !devis.Constructible) return posees;
            foreach (Vector2Int c in devis.ARemplacer)
            {
                Amenagement ancienne = ville.Map.Carte[c.y, c.x];
                ville.SupprimerAmenagement(ancienne);
                if (retirees != null) retirees.Add(ancienne);
            }
            List<Vector2Int> aPoser = new List<Vector2Int>(devis.Nouvelles);
            aPoser.AddRange(devis.ARemplacer);
            foreach (Vector2Int c in aPoser)
            {
                Amenagement route = Catalogue.Creer(devis.NomRoute, c.x, c.y);
                if (ville.Map.NatureEn(c.x, c.y) == Nature.Eau) route.Prix *= Equilibrage.MultiplicateurPont;
                if (ville.PlacerUnAmenagement(route)) posees.Add(route);
            }
            return posees;
        }
    }
}
