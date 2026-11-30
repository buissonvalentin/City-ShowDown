using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Posé sur le modèle d'un passant : relie ce que l'on voit dans la rue à l'habitant qu'il représente.</summary>
public class Passant : MonoBehaviour
{
    public Habitant habitant;
}

/// <summary>
/// Les habitants dans la rue. Chacun est une personne tirée du <see cref="Recensement"/> : elle a un logement,
/// une classe et un emploi (ou pas). Le matin elle marche jusqu'à son travail en suivant les rues, le soir elle
/// rentre ; si c'est trop loin elle prend sa voiture et on ne la voit pas à pied. Une personne sans emploi
/// sort se promener vers un parc, un commerce ou un lieu de culture. Un clic sur un passant dit qui il est.
/// </summary>
public class Pietons : MonoBehaviour
{
    const int MaxVisibles = 160;
    /// <summary>Au-delà de ce nombre de cases de trajet, on ne va plus au travail à pied.</summary>
    public const int MarcheMax = 40;
    const int PromenadeMax = 28;
    const float Trottoir = 4.0f;
    const float Hauteur = 0.22f;
    const float Taille = 1.0f;

    enum Etat { ALaMaison, VersLeTravail, AuTravail, VersLaMaison, VersLaPromenade, EnPromenade, RetourDePromenade }

    class Personne
    {
        public Habitant h;
        public Etat etat;
        public float depart, retour;      // heures de la journée (0 à 1) où elle part travailler et où elle en revient
        public bool enVoiture;
        public int casesDuTrajet;
        public Amenagement lieu;          // but de la promenade
        public float pause;               // secondes restantes sur place
        public float prochaineEnvie;      // heure du jeu (Time.time) de la prochaine promenade possible
        public Transform t;
        public Transform jambeG, jambeD, brasG, brasD;
        public List<Vector3> points;
        public int prochain;
        public float vitesse, phase, age;
        public float ecart;               // chacun sa ligne sur le trottoir, pour ne pas marcher les uns dans les autres
    }

    public static Pietons Instance { get; private set; }

    readonly Dictionary<string, Personne> personnes = new Dictionary<string, Personne>();
    readonly List<Personne> liste = new List<Personne>();
    Transform racine;
    int dernierTour = -1, derniersAmenagements = -1;
    int visibles;
    Personne suivie;
    RectTransform panneau;
    Text textePanneau;
    Transform repere;

    public int NombreRecenses { get { return liste.Count; } }
    public int NombreVisibles { get { return visibles; } }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        racine = new GameObject("Passants").transform;
        racine.SetParent(transform.parent, false);
    }

    void Update()
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null || racine == null) return;

        if (ville.NumeroTour != dernierTour || ville.Amenagements.Count != derniersAmenagements)
        {
            dernierTour = ville.NumeroTour;
            derniersAmenagements = ville.Amenagements.Count;
            Recenser(ville);
        }

        float dt = ville.JeuEnPause ? 0f : Time.deltaTime;
        if (dt > 0f)
        {
            float heure = Ambiance.Heure;
            foreach (Personne p in liste)
            {
                if (p.t != null) Marcher(p, ville, dt);
                else Decider(p, ville, heure, dt);
            }
        }
        RafraichirLePanneau(ville);
    }

    #region Qui fait quoi

    /// <summary>Met la liste des personnes suivies en accord avec la ville : les mêmes gardent leur place, les partis disparaissent.</summary>
    void Recenser(Ville ville)
    {
        HashSet<string> presentes = new HashSet<string>();
        foreach (Habitant h in Recensement.Echantillon(ville))
        {
            presentes.Add(h.Cle);
            Personne p;
            if (personnes.TryGetValue(h.Cle, out p))
            {
                p.h.Emploi = h.Emploi;
                p.h.Logement = h.Logement;
                continue;
            }
            p = new Personne { h = h };
            // Chacun a ses horaires, toujours les mêmes : ils ne dépendent que de la personne.
            System.Random hasard = new System.Random(h.Cle.GetHashCode());
            p.depart = 0.04f + (float)hasard.NextDouble() * 0.24f;
            p.retour = 0.50f + (float)hasard.NextDouble() * 0.26f;
            p.vitesse = 3.6f + (float)hasard.NextDouble() * 1.4f;
            p.ecart = ((float)hasard.NextDouble() - 0.5f) * 1.1f;
            p.prochaineEnvie = Time.time + (float)hasard.NextDouble() * 25f;
            // Arrivée en cours de journée : elle est déjà là où elle doit être.
            float heure = Ambiance.Heure;
            p.etat = h.Emploi != null && heure >= p.depart && heure < p.retour ? Etat.AuTravail : Etat.ALaMaison;
            personnes[h.Cle] = p;
            liste.Add(p);
        }
        for (int i = liste.Count - 1; i >= 0; i--)
        {
            Personne p = liste[i];
            if (presentes.Contains(p.h.Cle)) continue;
            Retirer(p);
            personnes.Remove(p.h.Cle);
            liste.RemoveAt(i);
            if (suivie == p) Cacher();
        }
    }

    /// <summary>Une personne qui n'est pas dans la rue décide si elle sort, selon l'heure et sa situation.</summary>
    void Decider(Personne p, Ville ville, float heure, float dt)
    {
        if (p.etat == Etat.EnPromenade)
        {
            p.pause -= dt;
            if (p.pause <= 0f && !Partir(p, ville, p.lieu, p.h.Logement, Etat.RetourDePromenade, PromenadeMax + 10)) p.etat = Etat.ALaMaison;
            return;
        }

        if (p.h.Emploi != null)
        {
            bool heureDeTravail = heure >= p.depart && heure < p.retour;
            if (heureDeTravail && p.etat == Etat.ALaMaison)
            {
                // Trop loin, pas de rue, ou rue déjà pleine de monde : le trajet se fait sans qu'on le voie.
                if (!Partir(p, ville, p.h.Logement, p.h.Emploi, Etat.VersLeTravail, MarcheMax)) p.etat = Etat.AuTravail;
            }
            else if (!heureDeTravail && p.etat == Etat.AuTravail)
            {
                if (p.enVoiture || !Partir(p, ville, p.h.Emploi, p.h.Logement, Etat.VersLaMaison, MarcheMax)) p.etat = Etat.ALaMaison;
            }
            return;
        }

        // Sans emploi : la journée est libre, on sort de temps en temps vers un lieu agréable du quartier.
        if (p.etat == Etat.AuTravail) p.etat = Etat.ALaMaison;
        if (p.etat != Etat.ALaMaison || heure > 0.72f || Time.time < p.prochaineEnvie) return;
        p.prochaineEnvie = Time.time + Random.Range(35f, 80f);
        Amenagement lieu = LieuDePromenade(ville, p.h.Logement);
        if (lieu != null && Partir(p, ville, p.h.Logement, lieu, Etat.VersLaPromenade, PromenadeMax)) p.lieu = lieu;
    }

    /// <summary>Un parc, un lieu de culture ou un commerce relié, pas trop loin du logement.</summary>
    static Amenagement LieuDePromenade(Ville ville, Amenagement logement)
    {
        List<Amenagement> proches = new List<Amenagement>();
        foreach (Amenagement a in ville.Amenagements)
        {
            if (!a.EstConnecte || !(a is Tourisme || a is Culture || a is Commercant)) continue;
            if (Ville.Distance(logement.PosX, logement.PosY, logement.Taille, a) <= PromenadeMax / 2) proches.Add(a);
        }
        return proches.Count > 0 ? proches[Random.Range(0, proches.Count)] : null;
    }

    /// <summary>Case de route qui borde un bâtiment : sa porte sur la rue.</summary>
    static bool Porte(Ville ville, Amenagement a, out Vector2Int porte)
    {
        porte = default(Vector2Int);
        if (a == null) return false;
        for (int i = 0; i < a.Taille; i++)
        {
            Vector2Int[] bord =
            {
                new Vector2Int(a.PosX + i, a.PosY - 1), new Vector2Int(a.PosX + i, a.PosY + a.Taille),
                new Vector2Int(a.PosX - 1, a.PosY + i), new Vector2Int(a.PosX + a.Taille, a.PosY + i),
            };
            foreach (Vector2Int c in bord)
                if (Reseau.EstRoute(ville.Map, c.x, c.y)) { porte = c; return true; }
        }
        return false;
    }

    /// <summary>Met la personne dans la rue, d'un bâtiment à un autre. Faux si le trajet ne se fait pas à pied.</summary>
    bool Partir(Personne p, Ville ville, Amenagement de, Amenagement vers, Etat etat, int marcheMax)
    {
        p.enVoiture = false;
        Vector2Int depart, arrivee;
        if (!Porte(ville, de, out depart) || !Porte(ville, vers, out arrivee)) return false;
        List<Vector2Int> chemin = depart == arrivee ? new List<Vector2Int> { depart } : Reseau.PlusCourtChemin(ville.Map, depart, arrivee);
        if (chemin == null) return false;
        p.casesDuTrajet = chemin.Count;
        if (chemin.Count > marcheMax)
        {
            p.enVoiture = true;
            return false;
        }
        if (visibles >= MaxVisibles) return false;

        p.points = Trajet(chemin, Seuil(de, depart), Seuil(vers, arrivee), Trottoir + p.ecart);
        p.prochain = 1;
        p.etat = etat;
        p.age = 0f;
        GameObject go = Silhouette.Creer(p.h, racine);
        go.AddComponent<Passant>().habitant = p.h;
        p.t = go.transform;
        p.jambeG = p.t.Find("JambeG");
        p.jambeD = p.t.Find("JambeD");
        p.brasG = p.t.Find("BrasG");
        p.brasD = p.t.Find("BrasD");
        p.t.position = p.points[0];
        p.t.rotation = Quaternion.LookRotation(Horizontal(p.points[1] - p.points[0]));
        p.t.localScale = Vector3.zero;
        visibles++;
        return true;
    }

    static Vector3 Horizontal(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
    }

    static Vector3 Centre(Vector2Int c)
    {
        return new Vector3(c.x * Placement.TailleCase + Placement.TailleCase / 2f, Hauteur, c.y * Placement.TailleCase + Placement.TailleCase / 2f);
    }

    /// <summary>Point du bord de la rue devant un bâtiment : là où l'on sort, là où l'on entre.</summary>
    static Vector3 Seuil(Amenagement a, Vector2Int porte)
    {
        Vector3 centre = Centre(porte);
        Vector3 versLeBatiment = Horizontal(Placement.CentreEmprise(a, Hauteur) - centre);
        // Le bâtiment est d'un des quatre côtés de la case : on se cale sur l'axe dominant.
        Vector3 axe = Mathf.Abs(versLeBatiment.x) > Mathf.Abs(versLeBatiment.z) ? new Vector3(Mathf.Sign(versLeBatiment.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(versLeBatiment.z));
        return centre + axe * (Placement.TailleCase / 2f - 0.4f);
    }

    /// <summary>Du seuil de départ au seuil d'arrivée, en longeant le trottoir de droite de chaque rue.</summary>
    static List<Vector3> Trajet(List<Vector2Int> chemin, Vector3 seuilDepart, Vector3 seuilArrivee, float trottoir)
    {
        List<Vector3> points = new List<Vector3> { seuilDepart };
        for (int i = 0; i < chemin.Count; i++)
        {
            Vector3 centre = Centre(chemin[i]);
            Vector3 avant = i > 0 ? (centre - Centre(chemin[i - 1])).normalized : Vector3.zero;
            Vector3 apres = i < chemin.Count - 1 ? (Centre(chemin[i + 1]) - centre).normalized : Vector3.zero;
            if (avant == Vector3.zero) avant = apres;
            if (apres == Vector3.zero) apres = avant;
            if (avant == Vector3.zero) continue;   // une seule case : on va droit d'un seuil à l'autre
            Vector3 decalage = Vector3.Cross(Vector3.up, avant).normalized * trottoir;
            if (Vector3.Dot(avant, apres) < 0.9f) decalage += Vector3.Cross(Vector3.up, apres).normalized * trottoir;
            points.Add(centre + decalage);
        }
        points.Add(seuilArrivee);
        return points;
    }

    void Marcher(Personne p, Ville ville, float dt)
    {
        p.age += dt;
        p.t.localScale = Vector3.one * Taille * Mathf.Clamp01(p.age / 0.35f);

        // La rue a pu être démolie sous ses pas.
        Vector2Int ici = Placement.Case(p.points[Mathf.Min(p.prochain, p.points.Count - 1)]);
        if (p.prochain < p.points.Count - 1 && !Reseau.EstRoute(ville.Map, ici.x, ici.y))
        {
            Arriver(p);
            return;
        }

        float reste = p.vitesse * dt;
        while (reste > 0f)
        {
            Vector3 versPoint = p.points[p.prochain] - p.t.position;
            float distance = versPoint.magnitude;
            if (distance > reste)
            {
                p.t.position += versPoint / distance * reste;
                break;
            }
            p.t.position = p.points[p.prochain];
            reste -= distance;
            p.prochain++;
            if (p.prochain >= p.points.Count)
            {
                Arriver(p);
                return;
            }
        }

        Vector3 direction = Horizontal(p.points[p.prochain] - p.t.position);
        p.t.rotation = Quaternion.RotateTowards(p.t.rotation, Quaternion.LookRotation(direction), 420f * dt);

        // La marche : jambes et bras se balancent en opposition.
        p.phase += p.vitesse * dt * 1.7f;
        float balance = Mathf.Sin(p.phase);
        if (p.jambeG != null) p.jambeG.localRotation = Quaternion.Euler(balance * 34f, 0, 0);
        if (p.jambeD != null) p.jambeD.localRotation = Quaternion.Euler(-balance * 34f, 0, 0);
        if (p.brasG != null) p.brasG.localRotation = Quaternion.Euler(-balance * 26f, 0, 0);
        if (p.brasD != null) p.brasD.localRotation = Quaternion.Euler(balance * 26f, 0, 0);
    }

    void Arriver(Personne p)
    {
        Retirer(p);
        switch (p.etat)
        {
            case Etat.VersLeTravail: p.etat = Etat.AuTravail; break;
            case Etat.VersLaPromenade:
                p.etat = Etat.EnPromenade;
                p.pause = Random.Range(8f, 20f);
                break;
            default: p.etat = Etat.ALaMaison; break;
        }
    }

    void Retirer(Personne p)
    {
        if (p.t == null) return;
        Destroy(p.t.gameObject);
        p.t = null;
        visibles--;
    }

    #endregion

    #region Fiche d'un passant

    /// <summary>Passant sous la souris, ou null.</summary>
    public static Passant SousLaSouris()
    {
        if (Camera.main == null || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())) return null;
        RaycastHit touche;
        if (!Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out touche, 5000f, ~(1 << 2))) return null;
        return touche.collider.GetComponentInParent<Passant>();
    }

    public void Montrer(Habitant h)
    {
        Personne p;
        if (h == null || !personnes.TryGetValue(h.Cle, out p)) { Cacher(); return; }
        suivie = p;
        if (panneau == null && InterfaceJeu.Instance != null)
        {
            panneau = UiRuntime.CreerPanneau(InterfaceJeu.Instance.Racine, "FichePassant", UiRuntime.Fond, 16);
            UiRuntime.Placer(panneau, new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 130), new Vector2(470, 172));
            textePanneau = UiRuntime.CreerTexte(panneau, "Texte", "", 17, TextAnchor.UpperLeft, UiRuntime.Clair);
            UiRuntime.Etirer(textePanneau.rectTransform, 16, 12);
            panneau.GetComponent<Image>().raycastTarget = false;
        }
        if (repere == null)
        {
            // Un petit repère rouge au-dessus de la personne suivie.
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "RepereDuPassant";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(racine, false);
            go.transform.localScale = new Vector3(0.7f, 0.7f, 0.7f);
            go.GetComponent<MeshRenderer>().sharedMaterial = Silhouette.Materiau(UiRuntime.Rouge);
            repere = go.transform;
        }
    }

    public void Cacher()
    {
        suivie = null;
        if (panneau != null) panneau.gameObject.SetActive(false);
        if (repere != null) repere.gameObject.SetActive(false);
    }

    /// <summary>Suit la première personne visible dans la rue (captures automatiques) et rend sa position.</summary>
    public Transform SuivreUnPassant()
    {
        Personne choisie = null;
        foreach (Personne p in liste)
        {
            if (p.t == null || p.age < 2f) continue;
            // De préférence quelqu'un qui a encore du chemin devant lui.
            if (choisie == null || p.points.Count - p.prochain > choisie.points.Count - choisie.prochain) choisie = p;
        }
        if (choisie == null) return null;
        Montrer(choisie.h);
        return choisie.t;
    }

    static string EnCeMoment(Personne p)
    {
        switch (p.etat)
        {
            case Etat.VersLeTravail: return "va au travail à pied (" + p.casesDuTrajet + " cases)";
            case Etat.AuTravail: return p.enVoiture ? "au travail, en voiture ce matin : " + p.casesDuTrajet + " cases, trop loin à pied" : "au travail";
            case Etat.VersLaMaison: return "rentre à la maison à pied";
            case Etat.VersLaPromenade: return "sort se promener vers « " + p.lieu.Nom.Trim() + " »";
            case Etat.EnPromenade: return "se détend à « " + p.lieu.Nom.Trim() + " »";
            case Etat.RetourDePromenade: return "rentre de promenade";
            default: return "à la maison";
        }
    }

    void RafraichirLePanneau(Ville ville)
    {
        if (suivie == null || panneau == null) return;
        Habitant h = suivie.h;
        float bonheur = h.Classe == ClasseSocial.aisee ? ville.BonheurAisee : h.Classe == ClasseSocial.moyenne ? ville.BonheurMoyenne : ville.BonheurOuvriere;
        Logement logement = h.Logement as Logement;
        float agrement = logement != null ? logement.Agrement : 0f;
        Color teinte = bonheur >= 60f ? UiRuntime.Vert : bonheur >= Equilibrage.BonheurDepart ? UiRuntime.Orange : UiRuntime.Rouge;

        textePanneau.text = "<b><size=22>" + h.Nom + "</size></b>   <color=" + UiRuntime.Hex(UiRuntime.Gris) + ">classe " + Fiche.NomClasse(h.Classe) + "</color>\n"
            + "Habite : " + h.Logement.Nom.Trim() + "\n"
            + (h.Emploi != null ? "Travaille : " + h.Emploi.Nom.Trim() : "<color=" + UiRuntime.Hex(UiRuntime.Orange) + ">Sans emploi</color> : aucun poste libre pour sa classe") + "\n"
            + "En ce moment : " + EnCeMoment(suivie) + "\n"
            + "Moral de sa classe : <color=" + UiRuntime.Hex(teinte) + ">" + Texte.Pourcent(bonheur) + "</color>   ·   son quartier : " + (agrement >= 0 ? "+" : "") + agrement.ToString("0") + " (" + Fiche.NomAgrement(agrement) + ")";
        panneau.gameObject.SetActive(true);

        bool dansLaRue = suivie.t != null;
        repere.gameObject.SetActive(dansLaRue);
        if (dansLaRue)
        {
            repere.position = suivie.t.position + Vector3.up * (4.4f + 0.3f * Mathf.Sin(Time.unscaledTime * 3f));
            repere.rotation = Quaternion.Euler(45f, Time.unscaledTime * 90f, 45f);
        }
    }

    #endregion
}

/// <summary>
/// Le modèle d'un passant, fait de quelques boîtes : assez pour lire une silhouette qui marche, dans le
/// style à facettes du jeu. La tenue dit la classe : casque et bleu de travail, chemise de couleur, ou costume.
/// </summary>
public static class Silhouette
{
    static readonly Dictionary<Color, Material> materiaux = new Dictionary<Color, Material>();
    static readonly Color[] peaux = { new Color(0.93f, 0.78f, 0.65f), new Color(0.80f, 0.60f, 0.45f), new Color(0.58f, 0.40f, 0.29f), new Color(0.97f, 0.84f, 0.72f) };
    static readonly Color[] chemises = { new Color(0.80f, 0.30f, 0.25f), new Color(0.25f, 0.50f, 0.70f), new Color(0.90f, 0.72f, 0.28f), new Color(0.38f, 0.62f, 0.40f), new Color(0.88f, 0.86f, 0.80f), new Color(0.62f, 0.38f, 0.62f) };
    static readonly Color[] pantalons = { new Color(0.22f, 0.24f, 0.32f), new Color(0.36f, 0.30f, 0.24f), new Color(0.30f, 0.34f, 0.38f) };

    public static Material Materiau(Color couleur)
    {
        Material m;
        if (materiaux.TryGetValue(couleur, out m) && m != null) return m;
        m = new Material(Shader.Find("Standard"));
        m.color = couleur;
        m.SetFloat("_Glossiness", 0f);
        materiaux[couleur] = m;
        return m;
    }

    static Transform Boite(Transform parent, string nom, Vector3 centre, Vector3 taille, Color couleur)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        go.GetComponent<MeshRenderer>().sharedMaterial = Materiau(couleur);
        return go.transform;
    }

    /// <summary>Membre qui pivote à son attache (hanche ou épaule) : un pivot vide, la boîte pend dessous.</summary>
    static Transform Membre(Transform parent, string nom, Vector3 attache, Vector3 taille, Color couleur)
    {
        Transform pivot = new GameObject(nom).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = attache;
        Boite(pivot, "Forme", new Vector3(0, -taille.y / 2f, 0), taille, couleur);
        return pivot;
    }

    public static GameObject Creer(Habitant h, Transform parent)
    {
        System.Random hasard = new System.Random(h.Cle.GetHashCode());
        GameObject racine = new GameObject("Passant " + h.Nom);
        Transform t = racine.transform;
        t.SetParent(parent, false);

        Color peau = peaux[hasard.Next(peaux.Length)];
        Color haut, bas;
        if (h.Classe == ClasseSocial.ouvriere)
        {
            haut = hasard.Next(2) == 0 ? new Color(0.24f, 0.40f, 0.62f) : new Color(0.86f, 0.50f, 0.18f);
            bas = new Color(0.22f, 0.30f, 0.46f);
        }
        else if (h.Classe == ClasseSocial.aisee)
        {
            haut = hasard.Next(2) == 0 ? new Color(0.20f, 0.21f, 0.26f) : new Color(0.34f, 0.30f, 0.36f);
            bas = haut * 0.9f;
            bas.a = 1f;
        }
        else
        {
            haut = chemises[hasard.Next(chemises.Length)];
            bas = pantalons[hasard.Next(pantalons.Length)];
        }

        Membre(t, "JambeG", new Vector3(-0.19f, 0.95f, 0), new Vector3(0.30f, 0.95f, 0.32f), bas);
        Membre(t, "JambeD", new Vector3(0.19f, 0.95f, 0), new Vector3(0.30f, 0.95f, 0.32f), bas);
        Boite(t, "Corps", new Vector3(0, 1.40f, 0), new Vector3(0.76f, 0.92f, 0.44f), haut);
        Transform brasG = Membre(t, "BrasG", new Vector3(-0.49f, 1.80f, 0), new Vector3(0.20f, 0.82f, 0.24f), haut);
        Membre(t, "BrasD", new Vector3(0.49f, 1.80f, 0), new Vector3(0.20f, 0.82f, 0.24f), haut);
        Boite(t, "Tete", new Vector3(0, 2.14f, 0), new Vector3(0.50f, 0.50f, 0.50f), peau);

        if (h.Classe == ClasseSocial.ouvriere)
        {
            Boite(t, "Casque", new Vector3(0, 2.44f, 0), new Vector3(0.58f, 0.16f, 0.58f), new Color(0.92f, 0.76f, 0.22f));
            Boite(t, "Visiere", new Vector3(0, 2.38f, 0.30f), new Vector3(0.46f, 0.06f, 0.18f), new Color(0.92f, 0.76f, 0.22f));
        }
        else
        {
            Color cheveux = new[] { new Color(0.20f, 0.16f, 0.13f), new Color(0.45f, 0.30f, 0.18f), new Color(0.80f, 0.68f, 0.40f), new Color(0.55f, 0.55f, 0.56f) }[hasard.Next(4)];
            Boite(t, "Cheveux", new Vector3(0, 2.42f, -0.03f), new Vector3(0.54f, 0.14f, 0.56f), cheveux);
        }
        if (h.Classe == ClasseSocial.aisee)
            Boite(brasG, "Mallette", new Vector3(0, -0.98f, 0.04f), new Vector3(0.12f, 0.36f, 0.52f), new Color(0.42f, 0.26f, 0.14f));

        // De quoi cliquer dessus sans viser au pixel.
        CapsuleCollider prise = racine.AddComponent<CapsuleCollider>();
        prise.center = new Vector3(0, 1.4f, 0);
        prise.height = 3.2f;
        prise.radius = 1.1f;
        return racine;
    }
}
