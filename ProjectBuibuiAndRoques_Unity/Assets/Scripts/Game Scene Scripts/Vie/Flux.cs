using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Les flux d'un bâtiment sélectionné, dessinés sur la carte : une flèche courbe par logement d'où viennent
/// ses employés (ou, pour un logement, vers chaque lieu où travaillent ses habitants), et une flèche par camion
/// en route vers lui, rouge quand le camion est retenu dans un bouchon. Les flèches suivent les personnes du
/// registre et les camions réellement sur la chaussée : rien n'est tiré au sort.
/// </summary>
public class Flux : MonoBehaviour
{
    public static Flux Instance { get; private set; }

    const int Segments = 20;
    const int MaxLiens = 40;
    const float Hauteur = 1.4f;
    static readonly Color Encre = new Color(0.30f, 0.58f, 0.95f, 0.95f);
    static readonly Color Brun = new Color(0.98f, 0.78f, 0.25f, 0.95f);
    static readonly Color Rouge = new Color(0.86f, 0.14f, 0.10f, 0.95f);

    struct Lien
    {
        public Vector3 de, vers;
        public int poids;
    }

    readonly List<LineRenderer> traits = new List<LineRenderer>();
    readonly List<Lien> liens = new List<Lien>();
    readonly List<Circulation.Livraison> camions = new List<Circulation.Livraison>();
    readonly Dictionary<Amenagement, int> compte = new Dictionary<Amenagement, int>();
    MouseRayCast souris;
    Amenagement courant;
    Vector3 porte;
    float prochain;
    Material materiau;
    AnimationCurve profil;

    /// <summary>Flèches affichées (logements ou lieux de travail, puis camions).</summary>
    public int Fleches { get; private set; }
    /// <summary>Parmi les camions fléchés, ceux qui sont retenus dans la circulation.</summary>
    public int CamionsRetenus { get; private set; }

    void Awake()
    {
        Instance = this;
        // Un trait d'épaisseur constante, puis une pointe : la flèche tient dans une seule ligne.
        profil = new AnimationCurve(new Keyframe(0f, 0.5f, 0f, 0f), new Keyframe(0.84f, 0.5f, 0f, 0f), new Keyframe(0.85f, 1.7f, 0f, -11f), new Keyframe(1f, 0f, -11f, 0f));
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("flèches de flux", chrono);
    }

    void Actualiser()
    {
        if (souris == null) souris = FindObjectOfType<MouseRayCast>();
        Ville ville = GameManager.VilleActive;
        Amenagement a = souris != null && souris.OutilActif == MouseRayCast.Outil.Aucun ? souris.Selection : null;
        if (a == null || ville == null || !ville.Amenagements.Contains(a))
        {
            Montrer(0);
            courant = null;
            Fleches = 0;
            CamionsRetenus = 0;
            return;
        }
        if (a != courant || Time.unscaledTime >= prochain)
        {
            courant = a;
            prochain = Time.unscaledTime + 0.5f;
            Relier(ville, a);
        }

        // Plus la caméra est haute, plus le trait est épais : il reste lisible de loin.
        float largeur = Camera.main != null ? Mathf.Clamp(Camera.main.transform.position.y / 32f, 1.4f, 6f) : 1f;
        int n = 0;
        foreach (Lien lien in liens)
            Tracer(n++, lien.de, lien.vers, Encre, largeur * (1f + 0.2f * Mathf.Min(lien.poids - 1, 5)));
        int retenus = 0;
        if (Circulation.Instance != null)
        {
            Circulation.Instance.Livraisons(camions);
            foreach (Circulation.Livraison camion in camions)
            {
                if (camion.client != a) continue;
                if (camion.retenu) retenus++;
                Vector3 depart = camion.position;
                depart.y = Hauteur + 1.5f;
                Tracer(n++, depart, porte, camion.retenu ? Rouge : Brun, largeur * (camion.retenu ? 2f : 1.3f));
            }
        }
        Montrer(n);
        Fleches = n;
        CamionsRetenus = retenus;
    }

    /// <summary>Un lien par bâtiment d'où viennent (ou vers où partent) les personnes du registre.</summary>
    void Relier(Ville ville, Amenagement a)
    {
        liens.Clear();
        compte.Clear();
        porte = PorteDe(ville, a);
        bool logement = a is Logement;
        foreach (Habitant h in ville.Registre.Habitants)
        {
            if (h.Emploi == null || h.Logement == null) continue;
            Amenagement autre = logement ? (h.Logement == a ? h.Emploi : null) : (h.Emploi == a ? h.Logement : null);
            if (autre == null || autre == a) continue;
            int n;
            compte.TryGetValue(autre, out n);
            compte[autre] = n + 1;
        }
        foreach (KeyValuePair<Amenagement, int> paire in compte)
        {
            if (liens.Count >= MaxLiens) break;
            Vector3 la = PorteDe(ville, paire.Key);
            liens.Add(logement ? new Lien { de = porte, vers = la, poids = paire.Value } : new Lien { de = la, vers = porte, poids = paire.Value });
        }
    }

    static Vector3 PorteDe(Ville ville, Amenagement a)
    {
        int[] c = ville.PorteSurLaRue(a);
        if (c == null) return Placement.CentreEmprise(a, Hauteur);
        Vector3 bord, dedans;
        Pietons.Seuil(a, new Vector2Int(c[0], c[1]), out bord, out dedans);
        bord.y = Hauteur;
        return bord;
    }

    void Tracer(int rang, Vector3 de, Vector3 vers, Color couleur, float largeur)
    {
        while (rang >= traits.Count) traits.Add(Creer());
        LineRenderer trait = traits[rang];
        trait.gameObject.SetActive(true);
        Vector3 ecart = vers - de;
        float distance = ecart.magnitude;
        Vector3 cote = distance > 0.01f ? Vector3.Cross(Vector3.up, ecart / distance) : Vector3.right;
        // Courbe de Bézier : le trait s'élève et s'écarte un peu, comme tracé à main levée.
        Vector3 controle = (de + vers) * 0.5f + Vector3.up * Mathf.Clamp(distance * 0.28f, 5f, 70f) + cote * distance * 0.14f;
        for (int i = 0; i <= Segments; i++)
        {
            float t = i / (float)Segments, u = 1f - t;
            trait.SetPosition(i, u * u * de + 2f * u * t * controle + t * t * vers);
        }
        trait.widthMultiplier = largeur;
        trait.startColor = trait.endColor = couleur;
    }

    LineRenderer Creer()
    {
        if (materiau == null) materiau = new Material(Shader.Find("Sprites/Default"));
        GameObject go = new GameObject("Flux");
        go.transform.SetParent(transform, false);
        go.layer = 2;   // pas de clic sur une flèche
        LineRenderer trait = go.AddComponent<LineRenderer>();
        trait.useWorldSpace = true;
        trait.positionCount = Segments + 1;
        trait.sharedMaterial = materiau;
        trait.widthCurve = profil;
        trait.numCapVertices = 2;
        trait.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trait.receiveShadows = false;
        return trait;
    }

    void Montrer(int nombre)
    {
        for (int i = nombre; i < traits.Count; i++)
            if (traits[i].gameObject.activeSelf) traits[i].gameObject.SetActive(false);
    }
}
