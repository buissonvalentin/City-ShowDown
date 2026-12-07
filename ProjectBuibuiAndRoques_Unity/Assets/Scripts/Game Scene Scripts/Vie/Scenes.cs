using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// La vie à l'intérieur des parcelles. Les rues ont leurs passants et leurs voitures ; ici, ce sont les modèles
/// eux-mêmes qui s'animent, là où ils ont de quoi : on nage dans la piscine d'une résidence et on s'allonge sur ses
/// transats, on prend l'air dans la cour d'un grand ensemble, on s'assoit sur les bancs d'un mausolée, les enfants
/// courent dans la cour de l'école à l'heure de la récréation, et un match se joue chaque soir sur la pelouse du stade.
/// Les baigneurs, les flâneurs et ceux qui s'assoient sont les habitants suivis qui se trouvent à ce moment-là dans
/// le bâtiment (voir <see cref="Pietons"/>) : un clic dit qui ils sont, et ils disparaissent quand ils en sortent.
/// Les écoliers et les joueurs, eux, ne sont personne en particulier.
/// Les emplacements sont relevés sur les modèles, dans le repère des portes (décalage le long de la façade de la
/// première entrée, profondeur depuis le bord de la parcelle) : voir les plans de « captures.sh dossier -plans ».
/// Loin de la caméra, une scène n'est ni affichée ni animée.
/// </summary>
public class Scenes : MonoBehaviour
{
    public static Scenes Instance { get; private set; }

    /// <summary>Faux pour comparer la fluidité avec et sans scènes (essais lancés avec « -sansscenes »).</summary>
    public static bool Actif = true;
    /// <summary>Captures de contrôle : chaque scène est jouée par des figurants, de jour comme de nuit, habitants ou pas.</summary>
    public static bool Demonstration;

    const float Portee = 460f;
    const int MaxFigurants = 110;
    const float DebutDuJour = 0.05f, FinDuJour = 0.84f;
    /// <summary>Le match du soir, et les deux récréations (heures de la journée, de 0 à 1).</summary>
    public const float DebutDuMatch = 0.56f, FinDuMatch = 0.80f;
    static readonly Vector2[] Recreations = { new Vector2(0.30f, 0.36f), new Vector2(0.47f, 0.53f) };

    public enum Role { Nage, Transat, Flane, Banc, Enfant, Joueur, Arbitre }
    enum Phase { Entre, Actif, Sort }

    /// <summary>Ce qu'un modèle offre, relevé sur son plan. Les rectangles sont (décalage min, profondeur min, largeur, longueur).</summary>
    class Plan
    {
        public Rect[] bassins = new Rect[0];
        public float niveau = 0.2f;                      // hauteur de l'eau
        public Vector2[] bords = new Vector2[0];         // où l'on entre dans l'eau et où l'on en sort, sur la margelle
        public Vector4[] transats = new Vector4[0];      // décalage, profondeur, puis direction de la tête
        public float hauteurTransat = 0.55f;
        public Vector4[] bancs = new Vector4[0];         // décalage, profondeur, puis direction où l'on regarde
        public float assise = 0.6f;
        public Rect[] promenades = new Rect[0];
        public Vector3[] obstacles = new Vector3[0];     // décalage, profondeur, rayon : ce que l'on contourne
        public Rect cour;                                // la cour de récréation
        public Vector2 porteDeLaCour;
        public Rect terrain;                             // la pelouse
        public float sol = 0.32f;                        // hauteur du sol où l'on marche
        public int baigneurs, flaneurs, enfants;
    }

    static readonly Dictionary<string, Plan> plans = new Dictionary<string, Plan>
    {
        { "Immeuble de Luxe", new Plan {
            bassins = new[] { Rect.MinMaxRect(-15.5f, 19.5f, -3.8f, 33f) }, niveau = 0.22f, baigneurs = 4,
            bords = new[] { new Vector2(-17.6f, 25f), new Vector2(-17.6f, 31.5f) },
            transats = new[] { new Vector4(-18.5f, 27.8f, -1f, 0f), new Vector4(-18.5f, 22.6f, -1f, 0f), new Vector4(-11.8f, 37.2f, 0f, 1f) } } },
        { "Pool Résidence", new Plan {
            bassins = new[] { Rect.MinMaxRect(-13f, 33.5f, 13f, 47.5f) }, niveau = 0.5f, baigneurs = 8, flaneurs = 6, sol = 0.5f,
            bords = new[] { new Vector2(-16.6f, 40f), new Vector2(16.6f, 40f), new Vector2(0f, 29.8f), new Vector2(0f, 51.2f) },
            transats = new[] { new Vector4(-12f, 28.5f, 0f, -1f), new Vector4(-18f, 28.5f, 0f, -1f), new Vector4(12f, 28.5f, 0f, -1f), new Vector4(18f, 28.5f, 0f, -1f),
                new Vector4(-12f, 53.2f, 0f, 1f), new Vector4(-18f, 53.2f, 0f, 1f), new Vector4(12f, 53.2f, 0f, 1f), new Vector4(18f, 53.2f, 0f, 1f) },
            promenades = new[] { Rect.MinMaxRect(-21f, 31f, -16.8f, 50f), Rect.MinMaxRect(16.8f, 31f, 21f, 50f), Rect.MinMaxRect(-9f, 26.8f, 9f, 29.6f), Rect.MinMaxRect(-9f, 51.4f, 9f, 54.4f), Rect.MinMaxRect(-2.2f, 4f, 2.2f, 26f) } } },
        { "Clos des Tilleuls", new Plan {
            flaneurs = 6, promenades = new[] { Rect.MinMaxRect(-8.4f, 22.6f, 8.4f, 39.4f), Rect.MinMaxRect(-2f, 4f, 2f, 22f) },
            obstacles = new[] { new Vector3(0f, 31f, 2.4f), new Vector3(-7f, 37.5f, 2.4f), new Vector3(7.2f, 37.5f, 2.4f), new Vector3(-7f, 23.6f, 2.4f), new Vector3(7f, 23.4f, 2.4f) } } },
        { "Poor Dream", new Plan {
            flaneurs = 5, promenades = new[] { Rect.MinMaxRect(-12f, 23.5f, -7.6f, 52.5f), Rect.MinMaxRect(7.6f, 23.5f, 12f, 52.5f) },
            bancs = new[] { new Vector4(-9.8f, 44f, 0f, -1f), new Vector4(-9.8f, 32f, 0f, -1f), new Vector4(9.8f, 44f, 0f, -1f), new Vector4(9.8f, 32f, 0f, -1f) }, assise = 0.5f,
            obstacles = new[] { new Vector3(-9.8f, 44f, 1.5f), new Vector3(-9.8f, 32f, 1.5f), new Vector3(9.8f, 44f, 1.5f), new Vector3(9.8f, 32f, 1.5f) } } },
        { "Le Buisson", Mausolee() },
        { "Le Roques", Mausolee() },
        { "Ecole", new Plan {
            enfants = 14, cour = Rect.MinMaxRect(-17f, 2.6f, 17f, 19f), porteDeLaCour = new Vector2(0f, 20.6f),
            obstacles = new[] { new Vector3(0f, 10.7f, 5.2f), new Vector3(-14.6f, 5.2f, 3.6f), new Vector3(14.6f, 5.2f, 3.6f) } } },
        { "Groupe Hama Stade", new Plan { terrain = Rect.MinMaxRect(-22.4f, 83.2f, 18.4f, 108.4f), sol = 0.45f } },
    };

    static Plan Mausolee()
    {
        return new Plan
        {
            assise = 1.0f,
            bancs = new[]
            {
                new Vector4(-14.6f, 12.7f, 1f, 0f), new Vector4(-14.6f, 20f, 1f, 0f), new Vector4(-14.6f, 27.3f, 1f, 0f),
                new Vector4(14.6f, 12.7f, -1f, 0f), new Vector4(14.6f, 20f, -1f, 0f), new Vector4(14.6f, 27.3f, -1f, 0f),
                new Vector4(-7.3f, 34.6f, 0f, -1f), new Vector4(0f, 34.6f, 0f, -1f), new Vector4(7.3f, 34.6f, 0f, -1f),
            },
        };
    }

    /// <summary>Vrai si ce modèle a de quoi s'animer de l'intérieur.</summary>
    public static bool AUnPlan(Amenagement a)
    {
        return a != null && plans.ContainsKey(a.Nom);
    }

    class Figurant
    {
        public Habitant h;
        public Transform t, pose, jambeG, jambeD, brasG, brasD;
        public Role role;
        public Phase phase;
        public Vector3 but, bord;
        public float age, fin, pause, allure, vitesse, taille = 1f, quitte;
        public int place = -1;
        public bool couche;
        // Le match.
        public int equipe, poste;
        public Vector2 ici, base0;
    }

    class Lieu
    {
        public Amenagement a;
        public Plan plan;
        public Transform racine;
        public Vector3 porte, axe, droite;
        public float lateralPorte;
        public int posX, posY, quarts;
        public bool visible = true;
        public readonly List<Figurant> figurants = new List<Figurant>();
        public bool[] transatsPris, bancsPris;
        public float prochaineVenue;
        // Le match.
        public Transform ballon;
        public Vector2 balle, cible;
        public Figurant porteur, destinataire;
        public bool enVol, tir, joue;
        public float tenir, fete, replacement;
        public int engage, marqueur;
        public readonly int[] score = new int[2];
        // La récréation.
        public bool recreation;

        public Vector3 Point(float lateral, float profondeur, float hauteur)
        {
            Vector3 p = porte + droite * (lateral - lateralPorte) + axe * profondeur;
            p.y = hauteur;
            return p;
        }

        public Vector3 Sens(float lateral, float profondeur)
        {
            return (droite * lateral + axe * profondeur).normalized;
        }
    }

    readonly Dictionary<Amenagement, Lieu> lieux = new Dictionary<Amenagement, Lieu>();
    readonly Dictionary<Amenagement, List<Habitant>> dedans = new Dictionary<Amenagement, List<Habitant>>();
    readonly Dictionary<Habitant, Figurant> parHabitant = new Dictionary<Habitant, Figurant>();
    readonly Dictionary<Habitant, float> repos = new Dictionary<Habitant, float>();
    readonly List<Amenagement> aRetirer = new List<Amenagement>();
    Transform racine;
    float prochainPoint;
    int total;

    /// <summary>Pour les rapports d'essai : le plus grand nombre de figurants vus à la fois, par rôle, et les buts marqués.</summary>
    public readonly Dictionary<Role, int> Maxima = new Dictionary<Role, int>();
    public int Buts { get; private set; }
    public int Matchs { get; private set; }
    public int Recres { get; private set; }

    void Awake()
    {
        Instance = this;
        racine = new GameObject("Scenes").transform;
    }

    void OnDestroy()
    {
        if (racine != null) Destroy(racine.gameObject);
        if (Instance == this) Instance = null;
    }

    /// <summary>Ce que fait en ce moment, à vue, une personne qui se trouve dans un bâtiment ; null si on ne la voit pas.</summary>
    public string Occupation(Habitant h)
    {
        Figurant f;
        if (h == null || !parHabitant.TryGetValue(h, out f) || f.t == null) return null;
        switch (f.role)
        {
            case Role.Nage: return "se baigne dans la piscine";
            case Role.Transat: return "se repose sur un transat, au bord de la piscine";
            case Role.Banc: return "s'est assise sur un banc";
            default: return "prend l'air dans la cour";
        }
    }

    /// <summary>Le modèle que l'on voit d'une personne en scène (pour le repère de sa fiche), ou null.</summary>
    public Transform Figure(Habitant h)
    {
        Figurant f;
        return h != null && parHabitant.TryGetValue(h, out f) ? f.t : null;
    }

    /// <summary>Un figurant de ce rôle, pour aller le regarder (captures) ; null s'il n'y en a pas.</summary>
    public Transform UnFigurant(Role role)
    {
        foreach (Lieu l in lieux.Values)
            foreach (Figurant f in l.figurants)
                if (f.role == role && f.t != null && f.phase == Phase.Actif) return f.t;
        return null;
    }

    /// <summary>Pour les captures : le point le plus animé de ce bâtiment (son bassin, sa cour, sa pelouse), s'il a une scène.</summary>
    public bool PointDInteret(Amenagement a, out Vector3 point)
    {
        point = Vector3.zero;
        Lieu l;
        if (a == null || !lieux.TryGetValue(a, out l)) return false;
        Plan p = l.plan;
        Rect r = p.bassins.Length > 0 ? p.bassins[0] : p.cour.width > 0f ? p.cour : p.terrain.width > 0f ? p.terrain : p.promenades.Length > 0 ? p.promenades[0] : new Rect(p.bancs[0].x, p.bancs[0].y, 0f, 0f);
        point = l.Point(r.center.x, r.center.y, p.sol);
        return true;
    }

    public int Nombre(Role role)
    {
        int n = 0;
        foreach (Lieu l in lieux.Values)
            foreach (Figurant f in l.figurants)
                if (f.role == role) n++;
        return n;
    }

    public string Bilan()
    {
        System.Text.StringBuilder s = new System.Text.StringBuilder();
        s.Append(lieux.Count + " lieux animés");
        foreach (Role r in System.Enum.GetValues(typeof(Role)))
        {
            int n;
            Maxima.TryGetValue(r, out n);
            s.Append(" ; " + r + " : " + n + " au plus");
        }
        s.Append(" ; " + Matchs + " matchs, " + Buts + " buts ; " + Recres + " récréations");
        if (!Actif) s.Append(" — scènes coupées");
        return s.ToString();
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("scènes des bâtiments", chrono);
    }

    void Actualiser()
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null || !Actif) return;
        float heure = Ambiance.Heure;
        if (Time.unscaledTime >= prochainPoint)
        {
            prochainPoint = Time.unscaledTime + 0.5f;
            Recenser(ville);
            Vector3 oeil = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
            foreach (Lieu l in lieux.Values)
            {
                bool visible = Demonstration || (Placement.CentreEmprise(l.a, 0f) - oeil).magnitude < Portee + l.a.Taille * 5f;
                if (visible != l.visible)
                {
                    l.visible = visible;
                    l.racine.gameObject.SetActive(visible);
                }
            }
            foreach (Role r in System.Enum.GetValues(typeof(Role)))
            {
                int n = Nombre(r), max;
                Maxima.TryGetValue(r, out max);
                if (n > max) Maxima[r] = n;
            }
        }
        float dt = ville.JeuEnPause && !Demonstration ? 0f : Time.deltaTime;
        if (dt <= 0f) return;
        foreach (Lieu l in lieux.Values)
        {
            Peupler(l, heure);
            if (l.plan.terrain.width > 0f) Jouer(l, heure, dt);
            if (l.plan.enfants > 0) Recreation(l, ville, heure);
            for (int i = l.figurants.Count - 1; i >= 0; i--)
            {
                Figurant f = l.figurants[i];
                // Qui sort du bâtiment (le travail, une course) quitte la scène à l'instant.
                if (f.h != null && f.phase != Phase.Sort && !Demonstration && (Pietons.Instance == null || !Pietons.Instance.EstDedans(f.h, l.a))) Sortir(f, true);
                if (l.visible || f.phase == Phase.Sort) Animer(l, f, dt);
                if (f.phase == Phase.Sort && f.quitte <= 0f) Retirer(l, i);
            }
        }
    }

    /// <summary>Met les lieux en accord avec la ville : un bâtiment démoli, déplacé ou coupé de la route perd sa scène.</summary>
    void Recenser(Ville ville)
    {
        aRetirer.Clear();
        foreach (Lieu l in lieux.Values)
            if (!ville.Amenagements.Contains(l.a) || !(l.a.EstConnecte || Demonstration) || l.posX != l.a.PosX || l.posY != l.a.PosY || l.quarts != l.a.QuartsDeTour) aRetirer.Add(l.a);
        foreach (Amenagement a in aRetirer)
        {
            Lieu l = lieux[a];
            for (int i = l.figurants.Count - 1; i >= 0; i--) Retirer(l, i);
            Destroy(l.racine.gameObject);
            lieux.Remove(a);
        }
        foreach (Amenagement a in ville.Amenagements)
        {
            Plan plan;
            if (lieux.ContainsKey(a) || !plans.TryGetValue(a.Nom, out plan) || !(a.EstConnecte || Demonstration)) continue;
            AmenagementPrefab lien = AmenagementPrefab.Trouver(a);
            if (lien == null || AmenagementSpawner.EnChantier(lien.transform)) continue;
            Lieu l = new Lieu { a = a, plan = plan, posX = a.PosX, posY = a.PosY, quarts = a.QuartsDeTour };
            float px, pz, ax, az;
            a.PointDeLaPorte(0, out px, out pz, out ax, out az);
            l.porte = new Vector3(px, 0f, pz);
            l.axe = new Vector3(ax, 0f, az);
            l.droite = new Vector3(az, 0f, -ax);
            l.lateralPorte = a.LateralDeLaPorte(0);
            l.racine = new GameObject("Scene " + a.Nom).transform;
            l.racine.SetParent(racine, false);
            l.transatsPris = new bool[plan.transats.Length];
            l.bancsPris = new bool[plan.bancs.Length];
            lieux[a] = l;
        }
        if (Pietons.Instance != null) Pietons.Instance.Interieurs(dedans);
    }

    #region Les habitants en scène

    int Compte(Lieu l, Role role)
    {
        int n = 0;
        foreach (Figurant f in l.figurants) if (f.role == role && f.phase != Phase.Sort) n++;
        return n;
    }

    /// <summary>De temps en temps, une personne présente dans le bâtiment sort prendre sa place dans la scène.</summary>
    void Peupler(Lieu l, float heure)
    {
        Plan plan = l.plan;
        if (plan.baigneurs + plan.flaneurs + plan.transats.Length + plan.bancs.Length == 0) return;
        bool jour = Demonstration || (heure >= DebutDuJour && heure <= FinDuJour);
        if (!jour)
        {
            foreach (Figurant f in l.figurants) if (f.phase != Phase.Sort && f.role != Role.Joueur && f.role != Role.Arbitre && f.role != Role.Enfant) Sortir(f, false);
            return;
        }
        if (Time.time < l.prochaineVenue || total >= MaxFigurants) return;
        l.prochaineVenue = Time.time + (Demonstration ? 0.15f : Random.Range(1.5f, 4f));

        Habitant qui = null;
        if (!Demonstration)
        {
            List<Habitant> presents;
            if (!dedans.TryGetValue(l.a, out presents)) return;
            int depart = presents.Count > 0 ? Random.Range(0, presents.Count) : 0;
            for (int k = 0; k < presents.Count && qui == null; k++)
            {
                Habitant h = presents[(depart + k) % presents.Count];
                float jusqua;
                if (parHabitant.ContainsKey(h) || (repos.TryGetValue(h, out jusqua) && Time.time < jusqua)) continue;
                if (Pietons.Instance == null || !Pietons.Instance.EstDedans(h, l.a)) continue;
                qui = h;
            }
            if (qui == null) return;
        }

        // Ce qui est libre, tiré au sort : l'eau d'abord, c'est elle que l'on vient chercher.
        List<Role> libres = new List<Role>();
        if (Compte(l, Role.Nage) < plan.baigneurs) { libres.Add(Role.Nage); libres.Add(Role.Nage); }
        if (System.Array.IndexOf(l.transatsPris, false) >= 0) libres.Add(Role.Transat);
        if (Compte(l, Role.Flane) < plan.flaneurs) libres.Add(Role.Flane);
        if (System.Array.IndexOf(l.bancsPris, false) >= 0) libres.Add(Role.Banc);
        if (libres.Count == 0) return;
        Role role = libres[Random.Range(0, libres.Count)];

        Figurant f2 = Creer(l, qui, role, role == Role.Nage || role == Role.Transat ? Tenue.Bain : Tenue.Ville, 1f, Color.white);
        f2.fin = Time.time + (role == Role.Nage ? Random.Range(40f, 80f) : role == Role.Flane ? Random.Range(40f, 90f) : Random.Range(60f, 120f));
        switch (role)
        {
            case Role.Nage:
            {
                Vector2 b = plan.bords[Random.Range(0, plan.bords.Length)];
                f2.bord = l.Point(b.x, b.y, plan.sol);
                f2.t.position = f2.bord;
                f2.but = DansLEau(l, f2.bord);
                f2.vitesse = Random.Range(1.9f, 2.7f);
                break;
            }
            case Role.Transat:
            case Role.Banc:
            {
                bool[] pris = role == Role.Transat ? l.transatsPris : l.bancsPris;
                Vector4[] places = role == Role.Transat ? plan.transats : plan.bancs;
                List<int> choix = new List<int>();
                for (int i = 0; i < pris.Length; i++) if (!pris[i]) choix.Add(i);
                f2.place = choix[Random.Range(0, choix.Count)];
                pris[f2.place] = true;
                Vector4 p = places[f2.place];
                Vector3 sens = l.Sens(p.z, p.w);
                if (role == Role.Transat)
                {
                    // Allongée sur le dos, la tête du côté indiqué.
                    f2.t.position = l.Point(p.x, p.y, plan.hauteurTransat);
                    f2.t.rotation = Quaternion.LookRotation(-sens);
                    f2.pose.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    f2.pose.localPosition = new Vector3(0f, 0.22f, 1.2f);
                    f2.couche = true;
                }
                else
                {
                    // Assise : les jambes à l'horizontale, le bassin à la hauteur de l'assise.
                    Vector3 leLong = Vector3.Cross(Vector3.up, sens);
                    f2.t.position = l.Point(p.x, p.y, plan.assise) + leLong * Random.Range(-1.1f, 1.1f) - sens * 0.1f;
                    f2.t.rotation = Quaternion.LookRotation(sens);
                    f2.pose.localPosition = new Vector3(0f, -0.82f, 0f);
                }
                break;
            }
            default:
                f2.t.position = PointDePromenade(l, Vector3.zero, false);
                f2.t.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                f2.but = PointDePromenade(l, f2.t.position, true);
                f2.vitesse = Random.Range(2.4f, 3.3f);
                break;
        }
        if (role != Role.Nage) f2.phase = Phase.Actif;
    }

    Vector3 DansLEau(Lieu l, Vector3 pres)
    {
        Rect bassin = l.plan.bassins[0];
        if (pres == Vector3.zero)
            return l.Point(Random.Range(bassin.xMin, bassin.xMax), Random.Range(bassin.yMin, bassin.yMax), l.plan.niveau);
        // Le point de l'eau le plus proche de la margelle où l'on se tient, un peu à l'intérieur.
        Vector3 e = pres - l.porte;
        float lateral = Mathf.Clamp(Vector3.Dot(e, l.droite) + l.lateralPorte, bassin.xMin + 0.8f, bassin.xMax - 0.8f);
        float profondeur = Mathf.Clamp(Vector3.Dot(e, l.axe), bassin.yMin + 0.8f, bassin.yMax - 0.8f);
        return l.Point(lateral, profondeur, l.plan.niveau);
    }

    static bool Coupe(Vector2 a, Vector2 b, Vector2 centre, float rayon)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector2.Dot(centre - a, ab) / ab.sqrMagnitude) : 0f;
        return (a + ab * t - centre).sqrMagnitude < rayon * rayon;
    }

    /// <summary>
    /// Un point où flâner. Avec « depuis », on n'y va qu'en ligne droite sans quitter les allées : le point est dans
    /// le même rectangle, ou dans un rectangle qui touche celui où l'on est, et le trajet n'effleure aucun obstacle.
    /// </summary>
    Vector3 PointDePromenade(Lieu l, Vector3 depuis, bool enLigne)
    {
        Plan plan = l.plan;
        Rect[] zones = plan.cour.width > 0f ? new[] { plan.cour } : plan.promenades;
        Vector2 ici = Vector2.zero;
        int zoneIci = -1;
        if (enLigne)
        {
            Vector3 e = depuis - l.porte;
            ici = new Vector2(Vector3.Dot(e, l.droite) + l.lateralPorte, Vector3.Dot(e, l.axe));
            for (int i = 0; i < zones.Length; i++) if (zones[i].Contains(ici)) zoneIci = i;
        }
        for (int essai = 0; essai < 12; essai++)
        {
            int z = Random.Range(0, zones.Length);
            if (enLigne && zoneIci >= 0 && z != zoneIci && essai < 8 && Random.value < 0.7f) z = zoneIci;
            Rect zone = zones[z];
            Vector2 p = new Vector2(Random.Range(zone.xMin, zone.xMax), Random.Range(zone.yMin, zone.yMax));
            bool bon = true;
            foreach (Vector3 o in plan.obstacles)
                if ((p - new Vector2(o.x, o.y)).sqrMagnitude < o.z * o.z || (enLigne && Coupe(ici, p, new Vector2(o.x, o.y), o.z))) bon = false;
            if (bon && enLigne && z != zoneIci)
            {
                // D'un rectangle à l'autre : tout le trajet doit rester dans l'un ou dans l'autre.
                for (int k = 1; k < 8 && bon; k++)
                {
                    Vector2 m = Vector2.Lerp(ici, p, k / 8f);
                    bool dans = false;
                    foreach (Rect r in zones) if (r.Contains(m)) dans = true;
                    if (!dans) bon = false;
                }
            }
            if (bon) return l.Point(p.x, p.y, plan.sol);
        }
        return enLigne ? depuis : l.Point(zones[0].center.x, zones[0].center.y, plan.sol);
    }

    void Sortir(Figurant f, bool toutDeSuite)
    {
        if (f.phase == Phase.Sort) return;
        // Dans l'eau, on regagne la margelle avant de disparaître ; sinon on s'efface sur place.
        if (f.role == Role.Nage && !toutDeSuite && f.phase == Phase.Actif) { f.fin = 0f; return; }
        f.phase = Phase.Sort;
        f.quitte = 0.3f;
    }

    void Retirer(Lieu l, int rang)
    {
        Figurant f = l.figurants[rang];
        if (f.place >= 0)
        {
            if (f.role == Role.Transat) l.transatsPris[f.place] = false;
            else if (f.role == Role.Banc) l.bancsPris[f.place] = false;
        }
        if (f.h != null)
        {
            parHabitant.Remove(f.h);
            repos[f.h] = Time.time + Random.Range(25f, 60f);
        }
        if (l.porteur == f) l.porteur = null;
        if (l.destinataire == f) l.destinataire = null;
        if (f.t != null) Destroy(f.t.gameObject);
        l.figurants.RemoveAt(rang);
        total--;
    }

    #endregion

    #region Gestes

    static void Poser(Figurant f, float jambeG, float jambeD, float brasG, float brasD)
    {
        f.jambeG.localRotation = Quaternion.Euler(jambeG, 0f, 0f);
        f.jambeD.localRotation = Quaternion.Euler(jambeD, 0f, 0f);
        f.brasG.localRotation = Quaternion.Euler(brasG, 0f, 0f);
        f.brasD.localRotation = Quaternion.Euler(brasD, 0f, 0f);
    }

    /// <summary>Avance vers un point en regardant où l'on va. Vrai une fois arrivé.</summary>
    static bool Aller(Figurant f, Vector3 point, float vitesse, float dt)
    {
        Vector3 vers = point - f.t.position;
        vers.y = 0f;
        float distance = vers.magnitude;
        if (distance > 0.05f) f.t.rotation = Quaternion.RotateTowards(f.t.rotation, Quaternion.LookRotation(vers), 540f * dt);
        float pas = vitesse * dt;
        if (distance <= pas)
        {
            f.t.position = new Vector3(point.x, f.t.position.y, point.z);
            return true;
        }
        f.t.position += vers / distance * pas;
        return false;
    }

    void Animer(Lieu l, Figurant f, float dt)
    {
        f.age += dt;
        if (f.phase == Phase.Sort)
        {
            f.quitte -= dt;
            f.t.localScale = Vector3.one * f.taille * Mathf.Clamp01(f.quitte / 0.3f);
            return;
        }
        f.t.localScale = Vector3.one * f.taille * Mathf.Clamp01(f.age / 0.35f);
        f.allure += dt;
        float va = Mathf.Sin(f.allure * 7f);
        switch (f.role)
        {
            case Role.Nage: Nager(l, f, dt); break;
            case Role.Transat:
                // De temps en temps un bras se lève, le temps de chasser une mouche.
                Poser(f, 0f, 0f, Mathf.Repeat(f.age, 9f) < 1.2f ? -60f - 30f * va : 0f, 0f);
                if (Time.time >= f.fin) Sortir(f, false);
                break;
            case Role.Banc:
                Poser(f, -90f, -90f, -18f, -18f);
                if (Time.time >= f.fin) Sortir(f, false);
                break;
            case Role.Flane:
                if (f.pause > 0f)
                {
                    f.pause -= dt;
                    Poser(f, 0f, 0f, 0f, 0f);
                    if (f.pause <= 0f)
                    {
                        if (Time.time >= f.fin) { Sortir(f, false); break; }
                        f.but = PointDePromenade(l, f.t.position, true);
                    }
                }
                else
                {
                    Poser(f, va * 30f, -va * 30f, -va * 24f, va * 24f);
                    if (Aller(f, f.but, f.vitesse, dt)) f.pause = Random.Range(3f, 8f);
                }
                break;
            case Role.Enfant: Courir(l, f, dt, va); break;
        }
    }

    void Nager(Lieu l, Figurant f, float dt)
    {
        Plan plan = l.plan;
        if (f.phase == Phase.Entre)
        {
            // Debout sur la margelle le temps d'apparaître, puis à l'eau.
            Poser(f, 0f, 0f, 0f, 0f);
            f.t.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(f.but - f.bord, Vector3.up).normalized);
            if (f.age < 0.8f) return;
            f.phase = Phase.Actif;
            f.t.position = f.but;
            f.but = DansLEau(l, Vector3.zero);
            f.pause = Random.Range(1f, 2.5f);
        }
        bool fini = Time.time >= f.fin;
        if (f.pause > 0f)
        {
            // À l'arrêt : debout dans l'eau jusqu'aux épaules, les bras qui battent la surface.
            f.pause -= dt;
            f.pose.localRotation = Quaternion.identity;
            f.pose.localPosition = new Vector3(0f, -1.66f + 0.05f * Mathf.Sin(f.allure * 3f), 0f);
            Poser(f, 0f, 0f, -80f + 22f * Mathf.Sin(f.allure * 4f), -80f - 22f * Mathf.Sin(f.allure * 4f));
            if (f.pause <= 0f) f.but = fini ? DansLEau(l, f.bord) : DansLEau(l, Vector3.zero);
            return;
        }
        // Le crawl : à plat ventre à fleur d'eau, les bras qui tournent l'un après l'autre.
        f.pose.localRotation = Quaternion.Euler(90f, 0f, 0f);
        f.pose.localPosition = new Vector3(0f, 0.04f, -1.3f);
        float tour = f.allure * 250f;
        Poser(f, 12f * Mathf.Sin(f.allure * 11f), -12f * Mathf.Sin(f.allure * 11f), tour, tour + 180f);
        if (!Aller(f, f.but, f.vitesse, dt)) return;
        if (fini && (f.t.position - DansLEau(l, f.bord)).sqrMagnitude < 0.3f)
        {
            // Revenue au bord : elle sort de l'eau et s'en va.
            f.pose.localRotation = Quaternion.identity;
            f.pose.localPosition = Vector3.zero;
            Poser(f, 0f, 0f, 0f, 0f);
            f.t.position = f.bord;
            f.phase = Phase.Sort;
            f.quitte = 0.5f;
            return;
        }
        f.pause = Random.value < 0.4f ? Random.Range(3f, 6f) : 0.01f;
    }

    #endregion

    #region La récréation

    void Recreation(Lieu l, Ville ville, float heure)
    {
        bool greve = ville.EvenementEnCours != null && ville.EvenementEnCours.Type == TypeEvenement.Greve;
        bool ouverte = Demonstration;
        foreach (Vector2 r in Recreations) if (heure >= r.x && heure < r.y) ouverte = true;
        if (greve && !Demonstration) ouverte = false;
        if (ouverte == l.recreation) return;
        l.recreation = ouverte;
        Plan plan = l.plan;
        if (ouverte)
        {
            Recres++;
            // La cloche sonne : tout le monde sort par la porte de la cour, à la queue leu leu.
            Vector3 porte = l.Point(plan.porteDeLaCour.x, plan.porteDeLaCour.y, plan.sol);
            for (int i = 0; i < plan.enfants && total < MaxFigurants + 20; i++)
            {
                Figurant f = Creer(l, null, Role.Enfant, Tenue.Enfant, 0.62f, Color.white);
                f.t.position = porte + l.droite * Random.Range(-2.5f, 2.5f);
                f.age = -i * 0.25f;
                f.bord = porte;
                f.but = PointDePromenade(l, Vector3.zero, false);
                f.vitesse = Random.Range(4.5f, 7f);
                f.phase = Phase.Actif;
            }
        }
        else
        {
            // Fin de la récréation : on rentre en courant.
            foreach (Figurant f in l.figurants) if (f.role == Role.Enfant) { f.fin = -1f; f.pause = 0f; f.but = f.bord; }
        }
    }

    void Courir(Lieu l, Figurant f, float dt, float va)
    {
        if (f.age < 0f) { f.t.localScale = Vector3.zero; return; }
        bool rentre = f.fin < 0f;
        if (f.pause > 0f && !rentre)
        {
            // Sur place : on saute à la corde, ou on reprend son souffle.
            f.pause -= dt;
            bool saute = f.place == 1;
            f.pose.localPosition = new Vector3(0f, saute ? Mathf.Abs(Mathf.Sin(f.allure * 6f)) * 0.5f : 0f, 0f);
            Poser(f, 0f, 0f, saute ? -150f : 0f, saute ? -150f : 0f);
            if (f.pause <= 0f)
            {
                f.pose.localPosition = Vector3.zero;
                f.but = PointDePromenade(l, f.t.position, true);
            }
            return;
        }
        Poser(f, va * 44f, -va * 44f, -va * 40f, va * 40f);
        if (!Aller(f, f.but, rentre ? 7f : f.vitesse, dt)) return;
        if (rentre) { f.phase = Phase.Sort; f.quitte = 0.3f; return; }
        if (Random.value < 0.45f)
        {
            f.pause = Random.Range(1.5f, 4f);
            f.place = Random.value < 0.4f ? 1 : 0;
        }
        else f.but = PointDePromenade(l, f.t.position, true);
    }

    #endregion

    #region Le match

    static readonly Vector2[] Formation =
    {
        new Vector2(-0.93f, 0f),
        new Vector2(-0.62f, -0.62f), new Vector2(-0.66f, -0.2f), new Vector2(-0.66f, 0.2f), new Vector2(-0.62f, 0.62f),
        new Vector2(-0.22f, -0.68f), new Vector2(-0.28f, -0.22f), new Vector2(-0.28f, 0.22f), new Vector2(-0.22f, 0.68f),
        new Vector2(0.22f, -0.3f), new Vector2(0.22f, 0.3f),
    };
    static readonly Color[] Maillots = { new Color(0.84f, 0.18f, 0.16f), new Color(0.16f, 0.34f, 0.78f) };

    Vector3 SurLaPelouse(Lieu l, Vector2 p)
    {
        Rect t = l.plan.terrain;
        return l.Point(t.center.x + p.x, t.center.y + p.y, l.plan.sol);
    }

    void Jouer(Lieu l, float heure, float dt)
    {
        Rect terrain = l.plan.terrain;
        float L = terrain.width / 2f, W = terrain.height / 2f;
        bool soir = Demonstration || (heure >= DebutDuMatch && heure < FinDuMatch);
        if (soir != l.joue)
        {
            l.joue = soir;
            if (soir)
            {
                // Coup d'envoi : deux équipes de onze et un arbitre entrent sur la pelouse.
                Matchs++;
                l.score[0] = l.score[1] = 0;
                for (int e = 0; e < 2; e++)
                    for (int i = 0; i < Formation.Length; i++)
                    {
                        Figurant f = Creer(l, null, Role.Joueur, Tenue.Sport, 0.6f, i == 0 ? new Color(0.95f, 0.80f, 0.20f) : Maillots[e]);
                        f.equipe = e;
                        f.poste = i;
                        float sens = e == 0 ? 1f : -1f;
                        f.base0 = new Vector2(Formation[i].x * L * sens, Formation[i].y * W);
                        f.ici = f.base0;
                        f.vitesse = Random.Range(5.2f, 6.4f);
                        f.phase = Phase.Actif;
                        f.t.position = SurLaPelouse(l, f.ici);
                    }
                Figurant arbitre = Creer(l, null, Role.Arbitre, Tenue.Arbitre, 0.6f, new Color(0.12f, 0.12f, 0.14f));
                arbitre.ici = new Vector2(0f, -W * 0.5f);
                arbitre.vitesse = 5f;
                arbitre.phase = Phase.Actif;
                arbitre.t.position = SurLaPelouse(l, arbitre.ici);
                GameObject ballon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(ballon.GetComponent<Collider>());
                ballon.name = "Ballon";
                ballon.layer = 2;
                ballon.transform.SetParent(l.racine, false);
                ballon.transform.localScale = Vector3.one * 0.42f;
                ballon.GetComponent<MeshRenderer>().sharedMaterial = Silhouette.Materiau(Color.white);
                l.ballon = ballon.transform;
                l.engage = Random.Range(0, 2);
                l.replacement = 1.5f;
                l.balle = Vector2.zero;
                l.enVol = false;
                l.porteur = null;
                l.fete = 0f;
            }
            else
            {
                foreach (Figurant f in l.figurants) if (f.role == Role.Joueur || f.role == Role.Arbitre) Sortir(f, true);
                if (l.ballon != null) Destroy(l.ballon.gameObject);
                l.ballon = null;
                l.porteur = null;
                l.destinataire = null;
            }
        }
        if (!l.joue || l.ballon == null) return;

        // En jeu très accéléré, le temps est découpé : un joueur ne traverse pas le terrain en une image.
        int pas = Mathf.Clamp(Mathf.CeilToInt(dt / 0.08f), 1, 6);
        for (int k = 0; k < pas; k++) PasDeJeu(l, L, W, dt / pas);

        if (!l.visible) return;
        l.ballon.position = SurLaPelouse(l, l.balle) + Vector3.up * (0.22f + (l.enVol ? 0.5f * Mathf.Abs(Mathf.Sin(Time.time * 9f)) : 0f));
        foreach (Figurant f in l.figurants)
        {
            if ((f.role != Role.Joueur && f.role != Role.Arbitre) || f.phase == Phase.Sort) continue;
            Vector3 avant = f.t.position, apres = SurLaPelouse(l, f.ici);
            Vector3 fait = apres - avant;
            f.t.position = apres;
            fait.y = 0f;
            bool bouge = fait.sqrMagnitude > 0.0004f;
            if (bouge) f.t.rotation = Quaternion.RotateTowards(f.t.rotation, Quaternion.LookRotation(fait), 720f * dt);
            float va = Mathf.Sin(f.allure * 12f);
            if (l.fete > 0f && f.role == Role.Joueur && f.equipe == l.marqueur) Poser(f, 0f, 0f, -170f + va * 12f, -170f - va * 12f);
            else if (bouge) Poser(f, va * 46f, -va * 46f, -va * 40f, va * 40f);
            else Poser(f, 0f, 0f, 0f, 0f);
        }
    }

    void PasDeJeu(Lieu l, float L, float W, float dt)
    {
        // Un but vient d'être marqué : on fête, puis chacun regagne son camp pour l'engagement.
        if (l.fete > 0f)
        {
            l.fete -= dt;
            if (l.fete <= 0f) { l.replacement = 2.5f; l.balle = Vector2.zero; }
            return;
        }
        if (l.replacement > 0f)
        {
            l.replacement -= dt;
            foreach (Figurant f in l.figurants)
                if (f.role == Role.Joueur) f.ici = Vector2.MoveTowards(f.ici, f.base0, 9f * dt);
            if (l.replacement <= 0f)
            {
                foreach (Figurant f in l.figurants)
                    if (f.role == Role.Joueur && f.equipe == l.engage && f.poste == 9) { l.porteur = f; f.ici = Vector2.zero; l.tenir = 0.6f; }
            }
            return;
        }

        if (l.enVol)
        {
            l.balle = Vector2.MoveTowards(l.balle, l.cible, 17f * dt);
            if ((l.balle - l.cible).sqrMagnitude < 0.01f)
            {
                l.enVol = false;
                if (l.tir)
                {
                    l.tir = false;
                    int attaque = l.balle.x > 0f ? 0 : 1;
                    if (Random.value < 0.5f)
                    {
                        // Le gardien l'a : il relance.
                        foreach (Figurant f in l.figurants)
                            if (f.role == Role.Joueur && f.equipe != attaque && f.poste == 0) { l.porteur = f; l.tenir = 1.2f; }
                    }
                    else
                    {
                        l.score[attaque]++;
                        Buts++;
                        l.marqueur = attaque;
                        l.engage = 1 - attaque;
                        l.fete = 3.5f;
                    }
                }
                else if (l.destinataire != null && (l.destinataire.ici - l.balle).sqrMagnitude < 4f)
                {
                    l.porteur = l.destinataire;
                    l.tenir = Random.Range(0.7f, 2f);
                }
                l.destinataire = null;
            }
        }

        // Le joueur de champ le plus proche du ballon, dans chaque équipe.
        Figurant[] proche = new Figurant[2];
        float[] dProche = { float.MaxValue, float.MaxValue };
        foreach (Figurant f in l.figurants)
        {
            if (f.role != Role.Joueur || f.poste == 0 || f.phase == Phase.Sort) continue;
            float d = (f.ici - l.balle).sqrMagnitude;
            if (d < dProche[f.equipe]) { dProche[f.equipe] = d; proche[f.equipe] = f; }
        }

        if (l.porteur != null)
        {
            Figurant p = l.porteur;
            float sens = p.equipe == 0 ? 1f : -1f;
            Figurant adversaire = proche[1 - p.equipe];
            float dAdverse = adversaire != null ? (adversaire.ici - p.ici).magnitude : 99f;
            l.tenir -= dt;
            if (adversaire != null && dAdverse < 1f && p.poste != 0 && Random.value < 1.3f * dt)
            {
                // Tacle : le ballon change de camp.
                l.porteur = adversaire;
                l.tenir = Random.Range(0.6f, 1.6f);
            }
            else if (l.tenir <= 0f || (dAdverse < 2.2f && p.poste != 0))
            {
                bool devantLeBut = (L - p.ici.x * sens) < 0.75f * L && p.poste != 0;
                if (devantLeBut && Random.value < 0.6f)
                {
                    l.cible = new Vector2(sens * (L + 0.6f), Random.Range(-2.6f, 2.6f));
                    l.tir = true;
                    l.destinataire = null;
                }
                else
                {
                    // Une passe vers l'avant, à un partenaire démarqué.
                    Figurant choisi = null;
                    float meilleur = float.MinValue;
                    foreach (Figurant f in l.figurants)
                    {
                        if (f.role != Role.Joueur || f.equipe != p.equipe || f == p || f.poste == 0) continue;
                        float note = (f.ici.x - p.ici.x) * sens - Mathf.Abs((f.ici - p.ici).magnitude - 9f) * 0.5f + Random.Range(0f, 8f);
                        if (note > meilleur) { meilleur = note; choisi = f; }
                    }
                    l.destinataire = choisi;
                    l.cible = choisi != null ? choisi.ici + new Vector2(sens * 1.5f, 0f) : p.ici + new Vector2(sens * 8f, 0f);
                    l.cible.x = Mathf.Clamp(l.cible.x, -L + 1f, L - 1f);
                    l.cible.y = Mathf.Clamp(l.cible.y, -W + 1f, W - 1f);
                    l.tir = false;
                }
                l.enVol = true;
                l.porteur = null;
            }
        }
        else if (!l.enVol)
        {
            // Ballon libre : le premier dessus le prend.
            for (int e = 0; e < 2; e++)
                if (proche[e] != null && dProche[e] < 0.8f && (l.porteur == null || dProche[e] < dProche[1 - e])) { l.porteur = proche[e]; l.tenir = Random.Range(0.7f, 2f); }
        }

        foreach (Figurant f in l.figurants)
        {
            if (f.phase == Phase.Sort) continue;
            if (f.role == Role.Arbitre)
            {
                Vector2 ou = l.balle + new Vector2(-3f, -4f);
                ou.x = Mathf.Clamp(ou.x, -L + 2f, L - 2f);
                ou.y = Mathf.Clamp(ou.y, -W + 1f, W - 1f);
                if ((ou - f.ici).sqrMagnitude > 4f) f.ici = Vector2.MoveTowards(f.ici, ou, f.vitesse * dt);
                continue;
            }
            if (f.role != Role.Joueur) continue;
            float sens = f.equipe == 0 ? 1f : -1f;
            Vector2 cible;
            float allure = f.vitesse;
            if (f == l.porteur)
            {
                // Balle au pied, vers le but adverse (le gardien, lui, ne bouge pas avant de relancer).
                cible = f.poste == 0 ? f.ici : new Vector2(sens * L * 0.9f, Mathf.Lerp(f.ici.y, 0f, 0.3f));
                allure *= 0.8f;
            }
            else if (f.poste == 0) cible = new Vector2(f.base0.x, Mathf.Clamp(l.balle.y * 0.35f, -2.6f, 2.6f));
            else if (f == l.destinataire) cible = l.cible;
            else if (f == proche[f.equipe] && (l.porteur == null ? !l.enVol || l.destinataire == null || l.destinataire.equipe != f.equipe : l.porteur.equipe != f.equipe)) cible = l.balle;
            else
            {
                // Le bloc suit le ballon : chacun garde son poste, décalé vers le jeu.
                cible = f.base0 + new Vector2(l.balle.x * 0.45f, l.balle.y * 0.25f);
                cible.x = Mathf.Clamp(cible.x, -L + 1f, L - 1f);
                cible.y = Mathf.Clamp(cible.y, -W + 1f, W - 1f);
                if ((cible - f.ici).sqrMagnitude < 1f) cible = f.ici;
            }
            f.ici = Vector2.MoveTowards(f.ici, cible, allure * dt);
        }
        if (l.porteur != null) l.balle = l.porteur.ici + new Vector2((l.porteur.equipe == 0 ? 1f : -1f) * 0.45f, 0f);
    }

    /// <summary>Le score du match en cours dans ce stade, ou null s'il ne s'y joue rien.</summary>
    public string Score(Amenagement stade)
    {
        Lieu l;
        if (stade == null || !lieux.TryGetValue(stade, out l) || !l.joue) return null;
        return "Rouges " + l.score[0] + " – " + l.score[1] + " Bleus";
    }

    #endregion

    #region Les modèles

    enum Tenue { Ville, Bain, Enfant, Sport, Arbitre }

    static readonly Color[] peaux = { new Color(0.93f, 0.78f, 0.65f), new Color(0.80f, 0.60f, 0.45f), new Color(0.58f, 0.40f, 0.29f), new Color(0.97f, 0.84f, 0.72f) };
    static readonly Color[] vifs = { new Color(0.90f, 0.26f, 0.22f), new Color(0.18f, 0.52f, 0.82f), new Color(0.96f, 0.76f, 0.18f), new Color(0.26f, 0.68f, 0.40f), new Color(0.92f, 0.46f, 0.70f), new Color(0.52f, 0.36f, 0.80f) };
    static readonly Color[] cheveux = { new Color(0.20f, 0.16f, 0.13f), new Color(0.45f, 0.30f, 0.18f), new Color(0.80f, 0.68f, 0.40f), new Color(0.55f, 0.55f, 0.56f) };

    static Transform Boite(Transform parent, Vector3 centre, Vector3 taille, Color couleur)
    {
        GameObject go = new GameObject("Forme");
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        go.AddComponent<MeshFilter>().sharedMesh = Lots.Cube;
        go.AddComponent<MeshRenderer>().sharedMaterial = Silhouette.Materiau(couleur);
        return go.transform;
    }

    static Transform Membre(Transform parent, string nom, Vector3 attache, Vector3 taille, Color couleur)
    {
        Transform pivot = new GameObject(nom).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = attache;
        Boite(pivot, new Vector3(0f, -taille.y / 2f, 0f), taille, couleur);
        return pivot;
    }

    /// <summary>
    /// Un figurant : la racine donne la place et le cap, la « pose » en dessous couche, assoit ou enfonce dans l'eau
    /// le même corps à quatre membres que les passants. En tenue de ville, c'est le modèle même du passant.
    /// </summary>
    Figurant Creer(Lieu l, Habitant h, Role role, Tenue tenue, float taille, Color maillot)
    {
        Figurant f = new Figurant { h = h, role = role, taille = taille };
        GameObject go = new GameObject(role.ToString());
        f.t = go.transform;
        f.t.SetParent(l.racine, false);
        f.t.localScale = Vector3.zero;
        System.Random hasard = new System.Random(h != null ? h.Cle.GetHashCode() : Random.Range(0, 1000000));
        if (tenue == Tenue.Ville && h != null)
        {
            f.pose = Silhouette.Creer(h, f.t).transform;
        }
        else
        {
            f.pose = new GameObject("Pose").transform;
            f.pose.SetParent(f.t, false);
            Color peau = peaux[hasard.Next(peaux.Length)];
            Color vif = vifs[hasard.Next(vifs.Length)];
            Color jambes = peau, corps = peau, bras = peau;
            switch (tenue)
            {
                case Tenue.Ville: corps = vif; bras = vif; jambes = new Color(0.26f, 0.28f, 0.36f); break;
                case Tenue.Enfant: corps = vif; break;
                case Tenue.Sport: corps = maillot; break;
                case Tenue.Arbitre: corps = maillot; bras = maillot; break;
                default: if (hasard.Next(2) == 0) corps = vif; break;
            }
            Membre(f.pose, "JambeG", new Vector3(-0.19f, 0.95f, 0f), new Vector3(0.30f, 0.95f, 0.32f), jambes);
            Membre(f.pose, "JambeD", new Vector3(0.19f, 0.95f, 0f), new Vector3(0.30f, 0.95f, 0.32f), jambes);
            Boite(f.pose, new Vector3(0f, 1.40f, 0f), new Vector3(0.76f, 0.92f, 0.44f), corps);
            // Le short, ou le maillot de bain.
            Color culotte = tenue == Tenue.Sport ? Color.white : tenue == Tenue.Arbitre ? maillot : tenue == Tenue.Enfant ? new Color(0.24f, 0.30f, 0.46f) : vif;
            if (tenue != Tenue.Ville) Boite(f.pose, new Vector3(0f, 0.86f, 0f), new Vector3(0.80f, 0.34f, 0.48f), culotte);
            Membre(f.pose, "BrasG", new Vector3(-0.49f, 1.80f, 0f), new Vector3(0.20f, 0.82f, 0.24f), bras);
            Membre(f.pose, "BrasD", new Vector3(0.49f, 1.80f, 0f), new Vector3(0.20f, 0.82f, 0.24f), bras);
            Boite(f.pose, new Vector3(0f, 2.14f, 0f), new Vector3(0.50f, 0.50f, 0.50f), peau);
            Boite(f.pose, new Vector3(0f, 2.42f, -0.03f), new Vector3(0.54f, 0.14f, 0.56f), cheveux[hasard.Next(cheveux.Length)]);
            if (h != null)
            {
                // De quoi cliquer dessus, comme sur un passant.
                CapsuleCollider prise = f.pose.gameObject.AddComponent<CapsuleCollider>();
                prise.center = new Vector3(0f, 1.4f, 0f);
                prise.height = 3.2f;
                prise.radius = 1.1f;
                f.pose.gameObject.layer = 0;
            }
        }
        if (h != null)
        {
            f.pose.gameObject.AddComponent<Passant>().habitant = h;
            parHabitant[h] = f;
        }
        f.jambeG = f.pose.Find("JambeG");
        f.jambeD = f.pose.Find("JambeD");
        f.brasG = f.pose.Find("BrasG");
        f.brasD = f.pose.Find("BrasD");
        f.allure = Random.Range(0f, 6f);
        l.figurants.Add(f);
        total++;
        return f;
    }

    #endregion
}
