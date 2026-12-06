using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Les vues de la carte, à la manière des cartes thématiques des jeux de gestion : la ville passe en gris, une
/// carte de chaleur se pose sur tout le terrain et les bâtiments concernés prennent la couleur de leur valeur.
/// Trois lectures : pollution (ce qui salit, jusqu'où), voisinage (où il fait bon habiter), bonheur (chaque logement).
/// Une légende avec son dégradé reste à l'écran, et sert aussi à passer d'une vue à l'autre.
/// En dehors des vues, un voile brun épaissit sur l'écran quand la ville est polluée.
/// </summary>
public class Vues : MonoBehaviour
{
    public static Vues Instance { get; private set; }

    public enum Vue { Aucune, Pollution, Voisinage, Bonheur }

    public Vue Courante { get; private set; }

    static readonly Color Gris = new Color(0.50f, 0.51f, 0.55f);
    static readonly Color Fond = new Color(0.20f, 0.21f, 0.25f, 0.46f);
    static readonly Color RougeVif = new Color(0.86f, 0.13f, 0.12f), VertVif = new Color(0.16f, 0.68f, 0.26f), JauneVif = new Color(1f, 0.86f, 0.25f);

    Image voile;
    Transform racine;
    float prochainDessin;

    // La carte de chaleur : un pixel par case.
    int cote;
    Texture2D chaleur;
    Color32[] pixels;
    float[] champ, poids;
    GameObject nappe;

    // Les bâtiments teints.
    readonly List<Renderer> teints = new List<Renderer>();
    MaterialPropertyBlock bloc;

    // La légende.
    RectTransform legende;
    Text titre, explication, gauche, droite;
    Image degrade;
    readonly Dictionary<Vue, Sprite> degrades = new Dictionary<Vue, Sprite>();
    readonly Dictionary<Vue, Button> onglets = new Dictionary<Vue, Button>();

    public void Installer(Transform canvas)
    {
        Instance = this;
        bloc = new MaterialPropertyBlock();
        RectTransform rt = UiRuntime.CreerPanneau(canvas, "VoileDePollution", new Color(0.45f, 0.36f, 0.20f, 0f), 0);
        UiRuntime.Etirer(rt, 0, 0);
        rt.SetAsFirstSibling();
        voile = rt.GetComponent<Image>();
        voile.sprite = null;
        voile.raycastTarget = false;
        racine = new GameObject("Vues").transform;
        racine.SetParent(transform.parent, false);
        ConstruireLaNappe();
        ConstruireLaLegende(canvas);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Opacité du voile, de 0 à 0,34 (pour les rapports automatiques).</summary>
    public float Voile { get { return voile != null ? voile.color.a : 0f; } }

    public static string Nom(Vue v)
    {
        return v == Vue.Pollution ? "Pollution" : v == Vue.Voisinage ? "Voisinage" : v == Vue.Bonheur ? "Bonheur" : "Carte normale";
    }

    public static string Legende(Vue v)
    {
        switch (v)
        {
            case Vue.Pollution: return "Ce qui salit la ville et jusqu'où : plus c'est rouge, plus c'est fort. En vert, ce qui assainit.";
            case Vue.Voisinage: return "Où il fait bon habiter : rouge près des usines et des centrales, vert près des parcs, de la culture et du tourisme.";
            case Vue.Bonheur: return "L'humeur de chaque logement : rouge, on s'en va ; vert, on s'y plaît.";
            default: return "Carte normale.";
        }
    }

    public void Suivante()
    {
        Montrer((Vue)(((int)Courante + 1) % 4));
    }

    public void Montrer(Vue v)
    {
        Courante = v;
        prochainDessin = 0f;
        bool active = v != Vue.Aucune;
        if (nappe != null) nappe.SetActive(active);
        if (legende != null) legende.gameObject.SetActive(active);
        if (!active) { Deteindre(); return; }
        titre.text = "Vue  ·  " + Nom(v);
        explication.text = Legende(v);
        degrade.sprite = Degrade(v);
        gauche.text = v == Vue.Pollution ? "air sain" : v == Vue.Voisinage ? "pénible" : "malheureux";
        droite.text = v == Vue.Pollution ? "très pollué" : v == Vue.Voisinage ? "recherché" : "heureux";
        foreach (KeyValuePair<Vue, Button> o in onglets)
            UiRuntime.Teinter(o.Value, o.Key == v ? new Color(0.62f, 0.74f, 0.86f) : UiRuntime.FondLeger);
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("vues", chrono);
    }

    void Actualiser()
    {
        Ville v = GameManager.VilleActive;
        if (v == null || voile == null) return;
        // Le voile : rien sous 10 de pollution, puis de plus en plus épais. Il s'efface pendant une vue.
        float cible = Courante != Vue.Aucune ? 0f : Mathf.Clamp01((v.Pollution - 10f) / 60f) * 0.34f;
        Color c = voile.color;
        c.a = Mathf.MoveTowards(c.a, cible, Time.unscaledDeltaTime * (Courante != Vue.Aucune ? 1f : 0.08f));
        voile.color = c;

        if (Courante == Vue.Aucune || Time.unscaledTime < prochainDessin) return;
        prochainDessin = Time.unscaledTime + 1.5f;
        Dessiner(v);
    }

    #region Couleurs

    static Color Chaud(float t)
    {
        t = Mathf.Clamp01(t);
        Color jaune = new Color(1f, 0.90f, 0.30f), orange = new Color(0.98f, 0.52f, 0.10f), violet = new Color(0.50f, 0.08f, 0.36f);
        if (t < 0.4f) return Color.Lerp(jaune, orange, t / 0.4f);
        if (t < 0.8f) return Color.Lerp(orange, RougeVif, (t - 0.4f) / 0.4f);
        return Color.Lerp(RougeVif, violet, (t - 0.8f) / 0.2f);
    }

    static Color DuRougeAuVert(float t)
    {
        t = Mathf.Clamp01(t);
        return t < 0.5f ? Color.Lerp(RougeVif, JauneVif, t * 2f) : Color.Lerp(JauneVif, VertVif, (t - 0.5f) * 2f);
    }

    Sprite Degrade(Vue v)
    {
        Sprite s;
        if (degrades.TryGetValue(v, out s)) return s;
        Texture2D t = new Texture2D(128, 1, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < 128; i++)
        {
            float f = i / 127f;
            Color c = v == Vue.Pollution ? (f < 0.18f ? Color.Lerp(VertVif, Gris, f / 0.18f) : Chaud((f - 0.18f) / 0.82f)) : DuRougeAuVert(f);
            t.SetPixel(i, 0, c);
        }
        t.Apply();
        s = Sprite.Create(t, new Rect(0, 0, 128, 1), new Vector2(0.5f, 0.5f));
        degrades[v] = s;
        return s;
    }

    #endregion

    #region Mise en place

    void ConstruireLaNappe()
    {
        cote = Equilibrage.TailleCarte;
        chaleur = new Texture2D(cote, cote, TextureFormat.RGBA32, false);
        chaleur.wrapMode = TextureWrapMode.Clamp;
        chaleur.filterMode = FilterMode.Bilinear;
        pixels = new Color32[cote * cote];
        champ = new float[cote * cote];
        poids = new float[cote * cote];

        float longueur = cote * Placement.TailleCase;
        Mesh m = new Mesh();
        m.vertices = new[] { new Vector3(0f, 0f, 0f), new Vector3(longueur, 0f, 0f), new Vector3(0f, 0f, longueur), new Vector3(longueur, 0f, longueur) };
        m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        m.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        m.RecalculateBounds();

        nappe = new GameObject("CarteDeChaleur");
        nappe.layer = 2;
        nappe.transform.SetParent(racine, false);
        nappe.transform.position = new Vector3(0f, 0.62f, 0f);
        nappe.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer rendu = nappe.AddComponent<MeshRenderer>();
        Material matiere = new Material(Shader.Find("Sprites/Default"));
        matiere.mainTexture = chaleur;
        rendu.sharedMaterial = matiere;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        nappe.SetActive(false);
    }

    void ConstruireLaLegende(Transform canvas)
    {
        legende = UiRuntime.CreerPanneau(canvas, "LegendeDesVues", UiRuntime.Fond, 10);
        UiRuntime.Placer(legende, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-18f, 132f), new Vector2(430f, 196f));

        titre = UiRuntime.CreerTexte(legende, "Titre", "", 24, TextAnchor.MiddleLeft, UiRuntime.Clair);
        UiRuntime.Placer(titre.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -8f), new Vector2(398f, 32f));

        RectTransform cadre = UiRuntime.CreerPanneau(legende, "Degrade", Color.white, 0);
        UiRuntime.Placer(cadre, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -46f), new Vector2(398f, 20f));
        degrade = cadre.GetComponent<Image>();
        degrade.type = Image.Type.Simple;
        degrade.raycastTarget = false;

        gauche = UiRuntime.CreerTexte(legende, "Gauche", "", 16, TextAnchor.MiddleLeft, UiRuntime.Gris);
        UiRuntime.Placer(gauche.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -68f), new Vector2(190f, 20f));
        droite = UiRuntime.CreerTexte(legende, "Droite", "", 16, TextAnchor.MiddleRight, UiRuntime.Gris);
        UiRuntime.Placer(droite.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -68f), new Vector2(190f, 20f));

        explication = UiRuntime.CreerTexte(legende, "Explication", "", 16, TextAnchor.UpperLeft, UiRuntime.Clair);
        UiRuntime.Placer(explication.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -92f), new Vector2(398f, 44f));

        Vue[] ordre = { Vue.Pollution, Vue.Voisinage, Vue.Bonheur, Vue.Aucune };
        for (int i = 0; i < ordre.Length; i++)
        {
            Vue cible = ordre[i];
            Button b = UiRuntime.CreerBouton(legende, "Onglet" + cible, cible == Vue.Aucune ? "Fermer" : Nom(cible), 14, () => Montrer(cible), UiRuntime.FondLeger);
            UiRuntime.Placer(b.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f + i * 101f, 12f), new Vector2(97f, 36f));
            if (cible != Vue.Aucune) onglets[cible] = b;
        }
        legende.gameObject.SetActive(false);
    }

    #endregion

    #region Dessin

    /// <summary>Distance en cases entre la case (x, y) et l'emprise d'un bâtiment (0 dedans).</summary>
    static int Ecart(Amenagement a, int x, int y)
    {
        int dx = x < a.PosX ? a.PosX - x : x >= a.PosX + a.Taille ? x - (a.PosX + a.Taille - 1) : 0;
        int dy = y < a.PosY ? a.PosY - y : y >= a.PosY + a.Taille ? y - (a.PosY + a.Taille - 1) : 0;
        return Mathf.Max(dx, dy);
    }

    /// <summary>Ajoute au champ l'effet d'un bâtiment, qui décroît jusqu'à son rayon.</summary>
    void Repandre(Amenagement a, int rayon, float force, bool moyenne = false)
    {
        int x0 = Mathf.Max(0, a.PosX - rayon), x1 = Mathf.Min(cote - 1, a.PosX + a.Taille - 1 + rayon);
        int y0 = Mathf.Max(0, a.PosY - rayon), y1 = Mathf.Min(cote - 1, a.PosY + a.Taille - 1 + rayon);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float w = 1f - Ecart(a, x, y) / (rayon + 1f);
                if (w <= 0f) continue;
                int i = y * cote + x;
                if (moyenne) { champ[i] += force * w; poids[i] += w; }
                else champ[i] += force * w;
            }
    }

    void Dessiner(Ville v)
    {
        System.Array.Clear(champ, 0, champ.Length);
        System.Array.Clear(poids, 0, poids.Length);
        Dictionary<Amenagement, Color> couleurs = new Dictionary<Amenagement, Color>();

        foreach (Amenagement a in v.Amenagements)
        {
            if (a is Route) continue;
            if (Courante == Vue.Pollution)
            {
                if (a.Pollution > 0)
                {
                    Repandre(a, Ville.RayonDeNuisance(a), a.Pollution);
                    couleurs[a] = Chaud(0.35f + a.Pollution / 30f);
                }
                else if (a.Pollution < 0)
                {
                    Repandre(a, 3, a.Pollution);
                    couleurs[a] = VertVif;
                }
            }
            else if (Courante == Vue.Voisinage)
            {
                Logement l = a as Logement;
                if (l != null)
                {
                    couleurs[a] = DuRougeAuVert(0.5f + v.AgrementEn(l.PosX, l.PosY, l.Taille, l) / 60f);
                    continue;
                }
                if (!a.EstConnecte) continue;
                int nuisance = Ville.RayonDeNuisance(a), bienfait = Ville.RayonDAgrement(a);
                if (nuisance > 0) Repandre(a, nuisance, -a.Pollution * Equilibrage.NuisanceParPointDePollution);
                if (bienfait > 0) Repandre(a, bienfait, Ville.ForceDAgrement(a));
                if (nuisance > 0) couleurs[a] = new Color(0.55f, 0.10f, 0.10f);
                else if (bienfait > 0) couleurs[a] = new Color(0.10f, 0.50f, 0.22f);
            }
            else
            {
                Logement l = a as Logement;
                if (l == null) continue;
                float bonheur = v.BonheurDuLogement(l);
                Repandre(a, 2, bonheur, true);
                couleurs[a] = DuRougeAuVert((bonheur - 25f) / 60f);
            }
        }

        // Le champ devient une image : un fond gris partout, la couleur là où il se passe quelque chose.
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = Fond;
            float f = champ[i];
            if (Courante == Vue.Pollution)
            {
                if (f > 0.4f) { c = Chaud(f / 40f); c.a = Mathf.Lerp(0.45f, 0.85f, f / 14f); }
                else if (f < -0.4f) { c = VertVif; c.a = Mathf.Lerp(0.40f, 0.75f, -f / 8f); }
            }
            else if (Courante == Vue.Voisinage)
            {
                if (f < -1.5f) { c = Color.Lerp(new Color(0.98f, 0.52f, 0.10f), RougeVif, -f / 70f); c.a = Mathf.Lerp(0.40f, 0.82f, -f / 60f); }
                else if (f > 1.5f) { c = Color.Lerp(new Color(0.60f, 0.82f, 0.30f), VertVif, f / 70f); c.a = Mathf.Lerp(0.40f, 0.82f, f / 60f); }
            }
            else if (poids[i] > 0.01f)
            {
                c = DuRougeAuVert((f / poids[i] - 25f) / 60f);
                c.a = Mathf.Lerp(0.35f, 0.85f, poids[i]);
            }
            pixels[i] = c;
        }
        chaleur.SetPixels32(pixels);
        chaleur.Apply(false);

        // Les bâtiments : en couleur ceux que la vue concerne, en gris les autres.
        Deteindre();
        foreach (AmenagementPrefab lien in FindObjectsOfType<AmenagementPrefab>())
        {
            if (lien == null || lien.Amenagement == null || lien.Amenagement is Route) continue;
            Color teinte;
            if (!couleurs.TryGetValue(lien.Amenagement, out teinte)) teinte = Gris;
            else teinte = Color.Lerp(teinte, Color.white, 0.12f);
            bloc.SetColor("_Color", teinte);
            foreach (Renderer r in lien.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.GetComponent<HorsVolume>() != null) continue;
                r.SetPropertyBlock(bloc);
                teints.Add(r);
            }
        }
    }

    void Deteindre()
    {
        foreach (Renderer r in teints) if (r != null) r.SetPropertyBlock(null);
        teints.Clear();
    }

    #endregion
}
