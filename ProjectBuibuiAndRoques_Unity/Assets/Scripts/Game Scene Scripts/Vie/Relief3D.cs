using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Donne corps au relief de la simulation : la rivière (un lit creusé dans le sol, où l'eau coule en contrebas
/// des berges), les ponts que deviennent les routes posées sur l'eau, et les bois (un arbre par case de forêt).
/// Un arbre disparaît dès que sa case est construite. Tout est refait quand la ville change (nouvelle partie,
/// sauvegarde chargée). Les routes saturées sont aussi signalées ici, par une dalle rouge.
/// </summary>
public class Relief3D : MonoBehaviour
{
    static readonly Color CouleurEau = new Color(0.27f, 0.50f, 0.66f);
    static readonly Color CouleurBouchon = new Color(0.90f, 0.22f, 0.18f, 0.55f);
    static readonly Color CouleurCharge = new Color(0.95f, 0.62f, 0.15f, 0.40f);

    Ville villeMontree;
    Transform racine;
    readonly Dictionary<Vector2Int, GameObject> arbres = new Dictionary<Vector2Int, GameObject>();
    readonly List<DalleAuSol> dallesTrafic = new List<DalleAuSol>();
    readonly List<DalleAuSol> dallesTampon = new List<DalleAuSol>();
    MouseRayCast souris;
    static readonly Color RougeTampon = new Color(0.78f, 0.12f, 0.10f), BlancTampon = new Color(0.96f, 0.95f, 0.92f), VertTampon = new Color(0.25f, 0.62f, 0.30f);
    readonly List<DalleAuSol> dallesLogements = new List<DalleAuSol>();
    static readonly Color CouleurGene = new Color(0.86f, 0.20f, 0.15f, 0.42f);
    float prochainControle;

    // ----- Le lit de la rivière et les ponts -----
    /// <summary>Demi-largeur de la tranchée ouverte dans le sol, de part et d'autre du milieu de la rivière.</summary>
    const float DemiLit = 11.5f;
    const float NiveauDeLEau = -0.75f;
    // Au sud de la carte, la rivière gagne la mer du décor par le vallon qui s'ouvre entre deux collines.
    const float XDuVallon = 520f, ZDuCoude = -120f, ZDeLaMer = -218f, ZDeLEmbouchure = -226f, NiveauDeLaMer = 0.1f;
    /// <summary>Une section du lit tous les cinq mètres : la courbe reste douce.</summary>
    const float PasDuLit = 5f;
    // Profil en travers du lit : écart au milieu de la rivière, et profondeur à cet endroit.
    static readonly float[] EcartsDuLit = { -12.2f, -10.6f, -9.2f, -6.5f, 0f, 6.5f, 9.2f, 10.6f, 12.2f };
    static readonly float[] CreuxDuLit = { -0.03f, -0.45f, -1.15f, -1.9f, -2.2f, -1.9f, -1.15f, -0.45f, -0.03f };

    class Pont
    {
        public GameObject objet;
        public int voisinage;
    }

    MeshFilter terrain, solDuDecor;
    Mesh maillageDuTerrain, maillageDuSolDuDecor;
    readonly List<Mesh> maillagesPerces = new List<Mesh>();
    readonly List<float> zDuLit = new List<float>(), xDuLit = new List<float>();
    readonly List<Vector2Int> casesDEau = new List<Vector2Int>();
    readonly Dictionary<Vector2Int, Pont> ponts = new Dictionary<Vector2Int, Pont>();
    readonly Dictionary<Color, Material> peintures = new Dictionary<Color, Material>();
    Material materiauEau;

    public static Relief3D Instance { get; private set; }
    /// <summary>Vrai quand la rivière coule dans un lit creusé (faux : pas de rivière, ou sol impossible à percer).</summary>
    public bool LitCreuse { get; private set; }
    /// <summary>Cases de route posées sur l'eau, et ponts construits pour elles : les deux nombres doivent être égaux.</summary>
    public int RoutesSurLEau { get; private set; }
    public int PontsPoses { get { return ponts.Count; } }
    /// <summary>Niveau de l'eau et milieu de la rivière à une abscisse z donnée (pour les contrôles et les captures).</summary>
    public float HauteurDeLEau { get { return LitCreuse ? NiveauDeLEau : 0.035f; } }
    /// <summary>Glissement de la texture de l'eau (NaN : pas de rivière). Il doit changer d'une image à l'autre.</summary>
    public float Courant { get { return materiauEau != null ? materiauEau.mainTextureOffset.y : float.NaN; } }

    /// <summary>Abscisse x du milieu de la rivière à cette profondeur z de la carte (NaN sans rivière).</summary>
    public float MilieuDuLit(float z)
    {
        if (zDuLit.Count == 0) return float.NaN;
        if (zDuLit.Count == 1) return xDuLit[0];
        int i = 0;
        while (i < zDuLit.Count - 2 && zDuLit[i + 1] < z) i++;
        return Mathf.Lerp(xDuLit[i], xDuLit[i + 1], Mathf.InverseLerp(zDuLit[i], zDuLit[i + 1], z));
    }

    void Awake() { Instance = this; }

    void OnDestroy()
    {
        RendreLeSol();
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("relief, ponts, vues", chrono);
    }

    void Actualiser()
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null) return;
        if (ville != villeMontree) Construire(ville);
        MontrerLesTampons(ville);
        // Le courant : la texture de l'eau glisse vers l'aval, au même rythme quelle que soit la vitesse du jeu.
        if (materiauEau != null) materiauEau.mainTextureOffset = new Vector2(0f, -Time.unscaledTime * 0.07f);
        if (Time.unscaledTime < prochainControle) return;
        prochainControle = Time.unscaledTime + 0.5f;
        TenirLesPonts(ville);
        RetirerLesArbresRases(ville);
        MontrerLeTrafic(ville);
        MontrerLesLogementsGenes(ville);
    }

    void Construire(Ville ville)
    {
        villeMontree = ville;
        if (racine != null) Destroy(racine.gameObject);
        arbres.Clear();
        dallesTrafic.Clear();
        dallesTampon.Clear();
        dallesLogements.Clear();
        ponts.Clear();
        casesDEau.Clear();
        RoutesSurLEau = 0;
        materiauEau = null;
        RendreLeSol();
        racine = new GameObject("Relief").transform;
        racine.SetParent(transform.parent, false);
        if (!ville.Map.AUnRelief) return;

        ConstruireLaRiviere(ville);
        PlanterLesBois(ville);
    }

    /// <summary>
    /// La rivière de la simulation suit les cases, en escalier. On la dessine comme un lit lissé qui passe par le
    /// milieu de ces cases : le sol est ouvert le long de son cours, des berges de sable descendent vers un fond
    /// plus sombre, et l'eau coule en contrebas. Les cases réellement inondées restent celles de la simulation
    /// (l'aperçu de pose fait foi).
    /// </summary>
    void ConstruireLaRiviere(Ville ville)
    {
        int taille = ville.Map.Taille;
        float c = Placement.TailleCase;
        // Milieu de la rivière sur chaque rangée (elle fait deux cases de large).
        List<float> milieux = new List<float>();
        for (int y = 0; y < taille; y++)
        {
            int debut = -1, fin = -1;
            for (int x = 0; x < taille; x++)
            {
                if (ville.Map.NatureEn(x, y) != Nature.Eau) continue;
                if (debut < 0) debut = x;
                fin = x;
                casesDEau.Add(new Vector2Int(x, y));
            }
            if (debut < 0) { casesDEau.Clear(); return; }
            milieux.Add((debut + fin + 1) * c / 2f);
        }
        // Lissage : moyenne pondérée avec les deux rangées voisines de chaque côté, sans s'écarter de plus
        // d'un quart de case du vrai milieu (les berges ne mordent presque pas sur les cases voisines).
        float[] poids = { 1f, 2f, 3f, 2f, 1f };
        List<float> lisses = new List<float>();
        for (int y = 0; y < taille; y++)
        {
            float somme = 0f, total = 0f;
            for (int k = -2; k <= 2; k++)
            {
                int j = Mathf.Clamp(y + k, 0, taille - 1);
                somme += milieux[j] * poids[k + 2];
                total += poids[k + 2];
            }
            lisses.Add(Mathf.Clamp(somme / total, milieux[y] - c * 0.25f, milieux[y] + c * 0.25f));
        }

        zDuLit.Clear();
        xDuLit.Clear();
        float longueur = taille * c;
        for (float z = 0f; z <= longueur + 0.01f; z += PasDuLit)
        {
            // Les milieux sont connus au centre de chaque rangée : on interpole entre deux rangées.
            float rang = Mathf.Clamp(z / c - 0.5f, 0f, taille - 1);
            int i = Mathf.Min(taille - 2, Mathf.FloorToInt(rang));
            zDuLit.Add(z);
            xDuLit.Add(Mathf.Lerp(lisses[i], lisses[i + 1], rang - i));
        }

        // Au-delà du bord sud : une courbe douce jusqu'au vallon, puis tout droit jusqu'à la mer.
        float xAuBord = xDuLit[0];
        List<float> zAval = new List<float>(), xAval = new List<float>();
        for (float z = ZDeLEmbouchure; z < -0.01f; z += PasDuLit)
        {
            float t = Mathf.InverseLerp(ZDuCoude, 0f, z);
            zAval.Add(z);
            xAval.Add(Mathf.Lerp(XDuVallon, xAuBord, t * t * (3f - 2f * t)));
        }
        zDuLit.InsertRange(0, zAval);
        xDuLit.InsertRange(0, xAval);

        // Le sol du jeu et le grand sol du décor (posé juste dessous) sont ouverts le long du lit.
        Transform parent = transform.parent;
        if (terrain == null && parent != null)
        {
            Transform t = parent.Find("Terrain");
            terrain = t != null ? t.GetComponent<MeshFilter>() : null;
            maillageDuTerrain = terrain != null ? terrain.sharedMesh : null;
        }
        if (solDuDecor == null && parent != null)
        {
            Transform decor = parent.Find("Alentour");
            Transform t = decor != null ? decor.Find("Terrain (1)") : null;
            solDuDecor = t != null ? t.GetComponent<MeshFilter>() : null;
            maillageDuSolDuDecor = solDuDecor != null ? solDuDecor.sharedMesh : null;
        }
        Mesh solPerce = Percer(terrain, maillageDuTerrain);
        Mesh decorPerce = solPerce != null && solDuDecor != null ? Percer(solDuDecor, maillageDuSolDuDecor) : null;
        if (solPerce == null || (solDuDecor != null && decorPerce == null))
        {
            // Sol impossible à percer : la rivière reste une nappe au ras du sol, comme avant.
            if (solPerce != null) Destroy(solPerce);
            if (decorPerce != null) Destroy(decorPerce);
            Ruban("Berge", 15.5f, 0.025f, MateriauUni(new Color(0.70f, 0.64f, 0.46f), 0f));
            Ruban("Riviere", 10.5f, 0.035f, MateriauDeLEau());
            Debug.Log("Relief : le sol n'a pas pu être percé, la rivière reste à plat.");
            return;
        }
        terrain.sharedMesh = solPerce;
        maillagesPerces.Add(solPerce);
        if (decorPerce != null)
        {
            solDuDecor.sharedMesh = decorPerce;
            maillagesPerces.Add(decorPerce);
        }
        LitCreuse = true;
        ConstruireLeLit();
        Ruban("Riviere", 10.3f, NiveauDeLEau, MateriauDeLEau());
        FermerLeBout(zDuLit.Count - 1, 1f);
        Debug.Log("Relief : lit de la rivière creusé sur " + zDuLit.Count + " sections, " + casesDEau.Count + " cases d'eau.");
    }

    /// <summary>Le sol retrouve son maillage d'origine (avant de recreuser, ou quand la carte n'a pas de rivière).</summary>
    void RendreLeSol()
    {
        if (terrain != null && maillageDuTerrain != null) terrain.sharedMesh = maillageDuTerrain;
        if (solDuDecor != null && maillageDuSolDuDecor != null) solDuDecor.sharedMesh = maillageDuSolDuDecor;
        foreach (Mesh m in maillagesPerces) if (m != null) Destroy(m);
        maillagesPerces.Clear();
        LitCreuse = false;
    }

    /// <summary>
    /// Refait un sol plat (un plan, à l'origine) en laissant une tranchée ouverte le long de la rivière : une bande
    /// à gauche du lit, une bande à droite, et le reste du plan avant et après la carte. La texture garde sa place.
    /// Renvoie null si le maillage d'origine n'est pas un plan lisible.
    /// </summary>
    Mesh Percer(MeshFilter filtre, Mesh origine)
    {
        if (filtre == null || origine == null || !origine.isReadable || zDuLit.Count < 2) return null;
        Vector3[] v = origine.vertices;
        Vector2[] uv = origine.uv;
        Bounds b = origine.bounds;
        if (v.Length < 3 || uv.Length != v.Length || b.size.y > 0.01f || b.size.x <= 0f || b.size.z <= 0f) return null;
        Transform t = filtre.transform;
        if (Mathf.Abs(Mathf.DeltaAngle(t.eulerAngles.y, 0f)) > 0.1f) return null;

        // Sur un plan, la texture suit la position de façon régulière : trois coins suffisent à la retrouver.
        int i00 = Coin(v, b.min.x, b.min.z), i10 = Coin(v, b.max.x, b.min.z), i01 = Coin(v, b.min.x, b.max.z);
        Vector2 uv00 = uv[i00], parX = (uv[i10] - uv00) / b.size.x, parZ = (uv[i01] - uv00) / b.size.z;
        Vector3 m0 = t.TransformPoint(new Vector3(b.min.x, b.center.y, b.min.z)), m1 = t.TransformPoint(new Vector3(b.max.x, b.center.y, b.max.z));
        float x0 = Mathf.Min(m0.x, m1.x), x1 = Mathf.Max(m0.x, m1.x), z0 = Mathf.Min(m0.z, m1.z), z1 = Mathf.Max(m0.z, m1.z);
        float hauteur = m0.y;

        List<Vector3> sommets = new List<Vector3>();
        List<Vector2> textures = new List<Vector2>();
        List<int> triangles = new List<int>();
        System.Action<float, float> point = (x, z) =>
        {
            Vector3 local = t.InverseTransformPoint(new Vector3(x, hauteur, z));
            local.y = b.center.y;
            sommets.Add(local);
            textures.Add(uv00 + parX * (local.x - b.min.x) + parZ * (local.z - b.min.z));
        };
        // Une bande : une paire de points (gauche, droite) par section, reliée à la paire précédente.
        System.Action<bool> relier = premiere =>
        {
            if (premiere) return;
            int i = sommets.Count - 4;
            triangles.AddRange(new[] { i, i + 2, i + 3, i, i + 3, i + 1 });
        };

        // Seules les sections qui tombent sur ce sol le concernent (la carte s'arrête à son bord, le décor va jusqu'à la mer).
        int premiere = 0, n = zDuLit.Count;
        while (premiere < n - 1 && zDuLit[premiere] < z0 - 0.01f) premiere++;
        while (n > premiere + 1 && zDuLit[n - 1] > z1 + 0.01f) n--;
        if (n - premiere < 2) return null;
        float zDebut = zDuLit[premiere], zFin = zDuLit[n - 1];
        if (z0 < zDebut - 0.01f) { point(x0, z0); point(x1, z0); relier(true); point(x0, zDebut); point(x1, zDebut); relier(false); }
        for (int j = premiere; j < n; j++) { point(x0, zDuLit[j]); point(Mathf.Max(x0, xDuLit[j] - DemiLit), zDuLit[j]); relier(j == premiere); }
        for (int j = premiere; j < n; j++) { point(Mathf.Min(x1, xDuLit[j] + DemiLit), zDuLit[j]); point(x1, zDuLit[j]); relier(j == premiere); }
        if (z1 > zFin + 0.01f) { point(x0, zFin); point(x1, zFin); relier(true); point(x0, z1); point(x1, z1); relier(false); }

        Mesh perce = new Mesh();
        perce.name = origine.name + " (lit de la rivière)";
        perce.SetVertices(sommets);
        perce.SetUVs(0, textures);
        perce.SetTriangles(triangles, 0);
        perce.RecalculateNormals();
        perce.RecalculateBounds();
        return perce;
    }

    static int Coin(Vector3[] v, float x, float z)
    {
        int meilleur = 0;
        float plusPres = float.MaxValue;
        for (int i = 0; i < v.Length; i++)
        {
            float d = (v[i].x - x) * (v[i].x - x) + (v[i].z - z) * (v[i].z - z);
            if (d < plusPres) { plusPres = d; meilleur = i; }
        }
        return meilleur;
    }

    /// <summary>Les berges et le fond : neuf points par section, du sable clair en haut au limon sombre au fond.</summary>
    void ConstruireLeLit()
    {
        int largeur = EcartsDuLit.Length;
        List<Vector3> sommets = new List<Vector3>();
        List<Vector2> textures = new List<Vector2>();
        List<int> triangles = new List<int>();
        for (int j = 0; j < zDuLit.Count; j++)
        {
            for (int k = 0; k < largeur; k++)
            {
                sommets.Add(new Vector3(xDuLit[j] + EcartsDuLit[k], CreuxDuLit[k], zDuLit[j]));
                textures.Add(new Vector2((k + 0.5f) / largeur, zDuLit[j] / 20f));
            }
            if (j == 0) continue;
            for (int k = 0; k < largeur - 1; k++)
            {
                int a = (j - 1) * largeur + k, b = a + 1, c = j * largeur + k, d = c + 1;
                triangles.AddRange(new[] { a, c, d, a, d, b });
            }
        }
        // Une texture d'un pixel par point du profil : sable sec, sable mouillé, limon.
        Color sec = new Color(0.72f, 0.66f, 0.47f), mouille = new Color(0.52f, 0.47f, 0.33f), limon = new Color(0.30f, 0.33f, 0.27f);
        Color[] teintes = { sec, sec, mouille, limon, limon, limon, mouille, sec, sec };
        Texture2D degrade = new Texture2D(largeur, 1, TextureFormat.RGB24, false);
        degrade.wrapMode = TextureWrapMode.Clamp;
        degrade.filterMode = FilterMode.Bilinear;
        degrade.SetPixels(teintes);
        degrade.Apply();
        Material materiau = new Material(Shader.Find("Standard"));
        materiau.mainTexture = degrade;
        materiau.SetFloat("_Glossiness", 0.05f);
        Maillage("Lit", sommets, textures, triangles, 0f, materiau, true);
    }

    /// <summary>Ruban plat qui suit le milieu de la rivière, une paire de points par section.</summary>
    void Ruban(string nom, float demiLargeur, float hauteur, Material materiau)
    {
        List<Vector3> sommets = new List<Vector3>();
        List<Vector2> textures = new List<Vector2>();
        List<int> triangles = new List<int>();
        for (int j = 0; j < zDuLit.Count; j++)
        {
            // À l'approche de la mer, l'eau remonte jusqu'à son niveau : la rivière s'y jette sans marche.
            float remontee = hauteur < 0f ? Mathf.SmoothStep(0f, NiveauDeLaMer + 0.03f - hauteur, Mathf.InverseLerp(-140f, ZDeLaMer + 6f, zDuLit[j])) : 0f;
            sommets.Add(new Vector3(xDuLit[j] - demiLargeur, remontee, zDuLit[j]));
            sommets.Add(new Vector3(xDuLit[j] + demiLargeur, remontee, zDuLit[j]));
            textures.Add(new Vector2(0f, zDuLit[j] / 40f));
            textures.Add(new Vector2(1f, zDuLit[j] / 40f));
            if (j == 0) continue;
            int i = sommets.Count - 4;
            triangles.AddRange(new[] { i, i + 2, i + 3, i, i + 3, i + 1 });
        }
        Maillage(nom, sommets, textures, triangles, hauteur, materiau, false);
    }

    void Maillage(string nom, List<Vector3> sommets, List<Vector2> textures, List<int> triangles, float hauteur, Material materiau, bool recoitLesOmbres)
    {
        Mesh maillage = new Mesh();
        maillage.name = nom;
        maillage.SetVertices(sommets);
        maillage.SetUVs(0, textures);
        maillage.SetTriangles(triangles, 0);
        maillage.RecalculateNormals();
        maillage.RecalculateBounds();

        GameObject go = new GameObject(nom);
        go.layer = 2;
        go.transform.SetParent(racine, false);
        go.transform.position = new Vector3(0f, hauteur, 0f);
        go.AddComponent<MeshFilter>().sharedMesh = maillage;
        MeshRenderer rendu = go.AddComponent<MeshRenderer>();
        rendu.sharedMaterial = materiau;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = recoitLesOmbres;
    }

    Material MateriauUni(Color couleur, float brillance)
    {
        Material m;
        if (peintures.TryGetValue(couleur, out m) && m != null) return m;
        m = new Material(Shader.Find("Standard"));
        m.color = couleur;
        m.SetFloat("_Glossiness", brillance);
        peintures[couleur] = m;
        return m;
    }

    /// <summary>L'eau : un bleu parcouru de filets plus clairs, que l'on fait glisser pour donner le courant.</summary>
    Material MateriauDeLEau()
    {
        const int cote = 64;
        Texture2D filets = new Texture2D(cote, cote, TextureFormat.RGB24, true);
        filets.wrapMode = TextureWrapMode.Repeat;
        filets.filterMode = FilterMode.Trilinear;
        Color fonce = CouleurEau * 0.90f, clair = Color.Lerp(CouleurEau, Color.white, 0.22f);
        Color[] pixels = new Color[cote * cote];
        for (int y = 0; y < cote; y++)
            for (int x = 0; x < cote; x++)
            {
                // Des filets allongés dans le sens du courant, qui se raccordent d'un bord à l'autre de la texture.
                float u = x / (float)cote * 6.2832f, w = y / (float)cote * 6.2832f;
                float filet = Mathf.Sin(u * 3f + 1.6f * Mathf.Sin(w)) * 0.5f + Mathf.Sin(u * 5f - 1.1f * Mathf.Sin(w * 2f) + 1.7f) * 0.5f;
                pixels[y * cote + x] = Color.Lerp(fonce, clair, Mathf.SmoothStep(0.25f, 1f, filet * 0.5f + 0.5f));
            }
        filets.SetPixels(pixels);
        filets.Apply(true);
        materiauEau = new Material(Shader.Find("Standard"));
        materiauEau.mainTexture = filets;
        materiauEau.SetFloat("_Glossiness", 0.55f);
        return materiauEau;
    }

    /// <summary>
    /// Aux deux bouts de la carte, la rivière sort d'un ouvrage (ou y entre) : un mur de tête en pierre percé d'une
    /// arche sombre, qui ferme proprement la tranchée.
    /// </summary>
    void FermerLeBout(int section, float sens)
    {
        Transform t = new GameObject("TeteDeRiviere").transform;
        t.SetParent(racine, false);
        float x = xDuLit[section], z = zDuLit[section];
        Color pierre = new Color(0.62f, 0.60f, 0.55f), ombre = new Color(0.07f, 0.08f, 0.09f);
        Boite(t, pierre, new Vector3(x, -0.9f, z + sens * 0.6f), new Vector3(DemiLit * 2f + 3f, 3f, 1.2f));
        Boite(t, pierre, new Vector3(x, 0.72f, z + sens * 0.6f), new Vector3(DemiLit * 2f + 4f, 0.25f, 1.6f));
        Boite(t, ombre, new Vector3(x, -0.95f, z - sens * 0.04f), new Vector3(15f, 1.9f, 0.1f));
    }

    Transform Boite(Transform parent, Color couleur, Vector3 centre, Vector3 taille)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.layer = 2;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = MateriauUni(couleur, 0.1f);
        return go.transform;
    }

    static readonly Vector2Int[] Cotes = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

    /// <summary>
    /// Une route posée sur l'eau est un pont : chaque case reçoit son tablier, sa pile dans le lit, des garde-corps
    /// sur les côtés libres et une culée là où elle rejoint la terre ferme. Les ponts suivent les routes : posés
    /// avec elles, retirés avec elles, refaits quand le voisinage change.
    /// </summary>
    void TenirLesPonts(Ville ville)
    {
        if (!LitCreuse || racine == null) return;
        int routes = 0;
        foreach (Vector2Int c in casesDEau)
        {
            Pont pont;
            ponts.TryGetValue(c, out pont);
            if (!Reseau.EstRoute(ville.Map, c.x, c.y))
            {
                if (pont != null) { Destroy(pont.objet); ponts.Remove(c); }
                continue;
            }
            routes++;
            int voisinage = 0;
            for (int k = 0; k < Cotes.Length; k++)
            {
                int x = c.x + Cotes[k].x, y = c.y + Cotes[k].y;
                if (!Reseau.EstRoute(ville.Map, x, y)) continue;
                voisinage |= 1 << k;
                if (ville.Map.NatureEn(x, y) == Nature.Eau) voisinage |= 16 << k;
            }
            if (pont != null && pont.voisinage == voisinage) continue;
            if (pont != null) Destroy(pont.objet);
            ponts[c] = new Pont { objet = ConstruireUnPont(c, voisinage), voisinage = voisinage };
        }
        RoutesSurLEau = routes;
    }

    GameObject ConstruireUnPont(Vector2Int c, int voisinage)
    {
        Transform t = new GameObject("Pont").transform;
        t.SetParent(racine, false);
        float cote = Placement.TailleCase;
        Vector3 centre = Placement.CentreCase(c.x, c.y, 0f);
        Color beton = new Color(0.70f, 0.68f, 0.63f), pile = new Color(0.50f, 0.49f, 0.47f), garde = new Color(0.27f, 0.29f, 0.32f);

        // Le tablier, sous la dalle de la route, et sa pile plantée dans le lit (allongée dans le sens du courant).
        Boite(t, beton, centre + new Vector3(0f, -0.23f, 0f), new Vector3(cote, 0.5f, cote));
        Boite(t, pile, centre + new Vector3(0f, -1.45f, 0f), new Vector3(1.8f, 2.4f, 5.6f));
        Boite(t, pile, centre + new Vector3(0f, -0.62f, 0f), new Vector3(2.6f, 0.3f, 7f));

        for (int k = 0; k < Cotes.Length; k++)
        {
            Vector3 dehors = new Vector3(Cotes[k].x, 0f, Cotes[k].y);
            bool selonX = Cotes[k].x != 0;
            bool route = (voisinage & (1 << k)) != 0, eau = (voisinage & (16 << k)) != 0;
            if (route && !eau)
            {
                // La culée : un massif sous la route de la rive, qui ferme la berge sous le pont.
                Vector3 taille = selonX ? new Vector3(5f, 2.5f, cote) : new Vector3(cote, 2.5f, 5f);
                Boite(t, beton, centre + dehors * (cote / 2f + 2.5f) + new Vector3(0f, -1.26f, 0f), taille);
            }
            if (route) continue;
            // Côté libre : une bordure, une lisse et ses poteaux.
            Vector3 bord = centre + dehors * (cote / 2f - 0.22f);
            Boite(t, beton, bord + new Vector3(0f, 0.24f, 0f), selonX ? new Vector3(0.44f, 0.3f, cote) : new Vector3(cote, 0.3f, 0.44f));
            Boite(t, garde, bord + new Vector3(0f, 1.12f, 0f), selonX ? new Vector3(0.12f, 0.1f, cote) : new Vector3(cote, 0.1f, 0.12f));
            Boite(t, garde, bord + new Vector3(0f, 0.74f, 0f), selonX ? new Vector3(0.08f, 0.06f, cote) : new Vector3(cote, 0.06f, 0.08f));
            for (float d = -cote / 2f + 1.25f; d < cote / 2f; d += 2.5f)
                Boite(t, garde, bord + (selonX ? new Vector3(0f, 0.75f, d) : new Vector3(d, 0.75f, 0f)), new Vector3(0.14f, 0.8f, 0.14f));
        }
        Lots.Absorber(t);
        return t.gameObject;
    }

    void PlanterLesBois(Ville ville)
    {
        BanqueInterface banque = BanqueInterface.Instance;
        if (banque == null || banque.arbres.Count == 0) return;
        System.Random hasard = new System.Random(ville.Options.Graine + 1);
        int taille = ville.Map.Taille;
        for (int y = 0; y < taille; y++)
            for (int x = 0; x < taille; x++)
            {
                if (ville.Map.NatureEn(x, y) != Nature.Foret) continue;
                GameObject modele = banque.arbres[hasard.Next(banque.arbres.Count)];
                if (modele == null) continue;
                Vector3 position = Placement.CentreCase(x, y, 0f) + new Vector3((float)hasard.NextDouble() * 5f - 2.5f, 0f, (float)hasard.NextDouble() * 5f - 2.5f);
                GameObject arbre = Instantiate(modele, position, Quaternion.Euler(0f, hasard.Next(360), 0f), racine);
                arbre.transform.localScale *= 0.85f + (float)hasard.NextDouble() * 0.5f;
                foreach (Collider col in arbre.GetComponentsInChildren<Collider>()) Destroy(col);
                foreach (Transform t in arbre.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
                arbres[new Vector2Int(x, y)] = arbre;
            }
    }

    void RetirerLesArbresRases(Ville ville)
    {
        if (arbres.Count == 0) return;
        List<Vector2Int> rases = null;
        foreach (KeyValuePair<Vector2Int, GameObject> paire in arbres)
        {
            if (ville.Map.NatureEn(paire.Key.x, paire.Key.y) == Nature.Foret) continue;
            if (rases == null) rases = new List<Vector2Int>();
            rases.Add(paire.Key);
        }
        if (rases == null) return;
        foreach (Vector2Int c in rases)
        {
            Destroy(arbres[c]);
            arbres.Remove(c);
        }
    }

    /// <summary>Halo rouge autour des logements dont le voisinage est mauvais (usine ou centrale trop proche).</summary>
    void MontrerLesLogementsGenes(Ville ville)
    {
        int utilisees = 0;
        foreach (Amenagement a in ville.Amenagements)
        {
            Logement l = a as Logement;
            if (l == null || !l.EstConnecte || l.Agrement > -5f) continue;
            if (utilisees >= dallesLogements.Count) dallesLogements.Add(Placement.CreerDalle(racine, "LogementGene"));
            DalleAuSol dalle = dallesLogements[utilisees++];
            dalle.gameObject.SetActive(true);
            dalle.Couvrir(l.PosX, l.PosY, l.Taille, 0.12f, -1.6f);
            dalle.Couleur(CouleurGene);
        }
        for (int i = utilisees; i < dallesLogements.Count; i++) dallesLogements[i].gameObject.SetActive(false);
    }

    DalleAuSol Tampon(ref int utilisees)
    {
        if (utilisees >= dallesTampon.Count) dallesTampon.Add(Placement.CreerDalle(racine, "Tampon"));
        DalleAuSol dalle = dallesTampon[utilisees++];
        dalle.gameObject.SetActive(true);
        return dalle;
    }

    /// <summary>
    /// Le tampon « Interdit aux camions », peint sur chaque case frappée : un carré rouge barré de blanc.
    /// Outil en main, le tronçon visé se surligne (rouge : il sera interdit ; vert : il sera rouvert).
    /// </summary>
    void MontrerLesTampons(Ville ville)
    {
        if (racine == null) return;
        if (souris == null) souris = FindObjectOfType<MouseRayCast>();
        int utilisees = 0;
        float t = Placement.TailleCase;
        foreach (Amenagement a in ville.Amenagements)
        {
            Route route = a as Route;
            if (route == null || !route.SansCamions) continue;
            float cx = (route.PosX + 0.5f) * t, cz = (route.PosY + 0.5f) * t;
            bool selonX = Reseau.EstRoute(ville.Map, route.PosX - 1, route.PosY) || Reseau.EstRoute(ville.Map, route.PosX + 1, route.PosY);
            DalleAuSol fond = Tampon(ref utilisees);
            fond.CouvrirRectangle(cx - 1.7f, cz - 1.7f, cx + 1.7f, cz + 1.7f, 0.30f);
            fond.Couleur(RougeTampon);
            DalleAuSol barre = Tampon(ref utilisees);
            if (selonX) barre.CouvrirRectangle(cx - 0.4f, cz - 1.25f, cx + 0.4f, cz + 1.25f, 0.32f);
            else barre.CouvrirRectangle(cx - 1.25f, cz - 0.4f, cx + 1.25f, cz + 0.4f, 0.32f);
            barre.Couleur(BlancTampon);
        }
        if (souris != null && souris.OutilActif == MouseRayCast.Outil.Tampon && souris.TronconVise != null)
            foreach (Vector2Int c in souris.TronconVise)
            {
                DalleAuSol vise = Tampon(ref utilisees);
                vise.CouvrirRectangle(c.x * t + 0.6f, c.y * t + 0.6f, (c.x + 1) * t - 0.6f, (c.y + 1) * t - 0.6f, 0.28f);
                Color teinte = souris.TamponPoserait ? RougeTampon : VertTampon;
                teinte.a = 0.45f;
                vise.Couleur(teinte);
            }
        for (int i = utilisees; i < dallesTampon.Count; i++) dallesTampon[i].gameObject.SetActive(false);
    }

    /// <summary>Bande orange sur les rues chargées à plus de 80 %, rouge sur les rues saturées, continue d'une case à l'autre.</summary>
    void MontrerLeTrafic(Ville ville)
    {
        int utilisees = 0;
        foreach (Amenagement a in ville.Amenagements)
        {
            Route r = a as Route;
            if (r == null || r.EstSortie) continue;
            float saturation = ville.SaturationEn(r.PosX, r.PosY);
            if (saturation < 0.8f) continue;
            if (utilisees >= dallesTrafic.Count) dallesTrafic.Add(Placement.CreerDalle(racine, "Bouchon"));
            DalleAuSol dalle = dallesTrafic[utilisees++];
            dalle.gameObject.SetActive(true);
            // La bande suit la rue sans coupure : elle va jusqu'au bord de la case du côté où la rue continue,
            // et reste en retrait de la bordure ailleurs.
            float t = Placement.TailleCase, retrait = 1.5f;
            float xMin = r.PosX * t + (Reseau.EstRoute(ville.Map, r.PosX - 1, r.PosY) ? 0f : retrait);
            float xMax = (r.PosX + 1) * t - (Reseau.EstRoute(ville.Map, r.PosX + 1, r.PosY) ? 0f : retrait);
            float zMin = r.PosY * t + (Reseau.EstRoute(ville.Map, r.PosX, r.PosY - 1) ? 0f : retrait);
            float zMax = (r.PosY + 1) * t - (Reseau.EstRoute(ville.Map, r.PosX, r.PosY + 1) ? 0f : retrait);
            dalle.CouvrirRectangle(xMin, zMin, xMax, zMax, 0.26f);
            dalle.Couleur(saturation > 1f ? CouleurBouchon : CouleurCharge);
        }
        for (int i = utilisees; i < dallesTrafic.Count; i++) dallesTrafic[i].gameObject.SetActive(false);
    }
}
