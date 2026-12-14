using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Atelier de modelage par le code : des formes simples (boîtes, cylindres, cônes, toits) rangées dans
/// un maillage par matériau, puis enregistrées en maillages, matériaux et prefab ordinaires.
/// Les fabriques de bâtiments (FabriqueCaserne, FabriqueServices) dessinent avec ces outils.
/// Unités : une case de la grille fait 10 de côté ; l'avant d'un bâtiment est vers les z négatifs.
/// </summary>
public static class Atelier
{
    class Piece
    {
        public readonly List<Vector3> sommets = new List<Vector3>();
        public readonly List<int> triangles = new List<int>();
    }

    static readonly Dictionary<string, Piece> pieces = new Dictionary<string, Piece>();

    /// <summary>Vide l'établi avant de dessiner un nouveau modèle.</summary>
    public static void Commencer()
    {
        pieces.Clear();
        repere = Matrix4x4.identity;
    }

    static Matrix4x4 repere = Matrix4x4.identity;

    /// <summary>
    /// Tout ce qui est dessiné ensuite l'est dans un repère posé en (x, z) et tourné de « cap » degrés. Pour une
    /// façade : cap 0 regarde la rue (z négatif), 90 la gauche, -90 la droite, 180 l'arrière ; on dessine alors
    /// sur le plan z = 0, l'extérieur étant vers les z négatifs.
    /// </summary>
    public static void Repere(float x, float z, float cap)
    {
        repere = Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, cap, 0f), Vector3.one);
    }

    public static void RepereNormal()
    {
        repere = Matrix4x4.identity;
    }

    static Piece Dans(string materiau)
    {
        Piece p;
        if (!pieces.TryGetValue(materiau, out p)) pieces[materiau] = p = new Piece();
        return p;
    }

    #region Formes

    /// <summary>Face à quatre coins, visible du côté indiqué ; les sommets ne sont pas partagés, pour des arêtes franches.</summary>
    public static void Face(string materiau, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 dehors)
    {
        Piece p = Dans(materiau);
        a = repere.MultiplyPoint3x4(a); b = repere.MultiplyPoint3x4(b); c = repere.MultiplyPoint3x4(c); d = repere.MultiplyPoint3x4(d);
        dehors = repere.MultiplyVector(dehors);
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), dehors) < 0f) { Vector3 t = b; b = d; d = t; }
        int i = p.sommets.Count;
        p.sommets.AddRange(new[] { a, b, c, d });
        p.triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
    }

    public static void Triangle(string materiau, Vector3 a, Vector3 b, Vector3 c, Vector3 dehors)
    {
        Piece p = Dans(materiau);
        a = repere.MultiplyPoint3x4(a); b = repere.MultiplyPoint3x4(b); c = repere.MultiplyPoint3x4(c);
        dehors = repere.MultiplyVector(dehors);
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), dehors) < 0f) { Vector3 t = b; b = c; c = t; }
        int i = p.sommets.Count;
        p.sommets.AddRange(new[] { a, b, c });
        p.triangles.AddRange(new[] { i, i + 1, i + 2 });
    }

    /// <summary>Boîte donnée par son centre et ses dimensions.</summary>
    public static void Boite(string materiau, Vector3 centre, Vector3 taille)
    {
        Vector3 m = centre - taille / 2f, M = centre + taille / 2f;
        Vector3 a = new Vector3(m.x, m.y, m.z), b = new Vector3(M.x, m.y, m.z), c = new Vector3(M.x, m.y, M.z), d = new Vector3(m.x, m.y, M.z);
        Vector3 e = new Vector3(m.x, M.y, m.z), f = new Vector3(M.x, M.y, m.z), g = new Vector3(M.x, M.y, M.z), h = new Vector3(m.x, M.y, M.z);
        Face(materiau, e, f, g, h, Vector3.up);
        Face(materiau, a, b, c, d, Vector3.down);
        Face(materiau, a, b, f, e, Vector3.back);
        Face(materiau, d, c, g, h, Vector3.forward);
        Face(materiau, a, d, h, e, Vector3.left);
        Face(materiau, b, c, g, f, Vector3.right);
    }

    /// <summary>Boîte posée : x et z du centre, y du dessous.</summary>
    public static void Pose(string materiau, float x, float bas, float z, float largeur, float hauteur, float profondeur)
    {
        Boite(materiau, new Vector3(x, bas + hauteur / 2f, z), new Vector3(largeur, hauteur, profondeur));
    }

    /// <summary>Toit à quatre pans sur une base carrée.</summary>
    public static void Pyramide(string materiau, float x, float bas, float z, float cote, float hauteur)
    {
        float r = cote / 2f;
        Vector3 s = new Vector3(x, bas + hauteur, z);
        Vector3 a = new Vector3(x - r, bas, z - r), b = new Vector3(x + r, bas, z - r), c = new Vector3(x + r, bas, z + r), d = new Vector3(x - r, bas, z + r);
        Triangle(materiau, a, b, s, new Vector3(0, 1, -1));
        Triangle(materiau, b, c, s, new Vector3(1, 1, 0));
        Triangle(materiau, c, d, s, new Vector3(0, 1, 1));
        Triangle(materiau, d, a, s, new Vector3(-1, 1, 0));
    }

    /// <summary>Cylindre vertical à pans, fermé sur le dessus.</summary>
    public static void Cylindre(string materiau, float x, float bas, float z, float rayon, float hauteur, int pans)
    {
        Vector3 centreHaut = new Vector3(x, bas + hauteur, z);
        for (int i = 0; i < pans; i++)
        {
            float a0 = i * Mathf.PI * 2f / pans, a1 = (i + 1) * Mathf.PI * 2f / pans;
            Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
            Vector3 p0 = new Vector3(x, bas, z) + d0 * rayon, p1 = new Vector3(x, bas, z) + d1 * rayon;
            Face(materiau, p0, p1, p1 + Vector3.up * hauteur, p0 + Vector3.up * hauteur, d0 + d1);
            Triangle(materiau, p0 + Vector3.up * hauteur, p1 + Vector3.up * hauteur, centreHaut, Vector3.up);
        }
    }

    /// <summary>Cône vertical à pans (toit de cuve, parasol).</summary>
    public static void Cone(string materiau, float x, float bas, float z, float rayon, float hauteur, int pans)
    {
        Vector3 sommet = new Vector3(x, bas + hauteur, z);
        for (int i = 0; i < pans; i++)
        {
            float a0 = i * Mathf.PI * 2f / pans, a1 = (i + 1) * Mathf.PI * 2f / pans;
            Vector3 d0 = new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1));
            Vector3 p0 = new Vector3(x, bas, z) + d0 * rayon, p1 = new Vector3(x, bas, z) + d1 * rayon;
            Triangle(materiau, p0, p1, sommet, d0 + d1 + Vector3.up);
            Triangle(materiau, p0, p1, new Vector3(x, bas, z), Vector3.down);
        }
    }

    /// <summary>Toit à deux pans dont le faîtage suit l'axe x ; les pignons ont leur propre matériau.</summary>
    public static void ToitDeuxPans(string materiau, string materiauPignon, float x, float bas, float z, float largeur, float profondeur, float hauteur)
    {
        float l = largeur / 2f, p = profondeur / 2f;
        Vector3 a = new Vector3(x - l, bas, z - p), b = new Vector3(x + l, bas, z - p), c = new Vector3(x + l, bas, z + p), d = new Vector3(x - l, bas, z + p);
        Vector3 f0 = new Vector3(x - l, bas + hauteur, z), f1 = new Vector3(x + l, bas + hauteur, z);
        Face(materiau, a, b, f1, f0, new Vector3(0, 1, -1));
        Face(materiau, d, c, f1, f0, new Vector3(0, 1, 1));
        Face(materiau, a, b, c, d, Vector3.down);
        Triangle(materiauPignon, a, d, f0, Vector3.left);
        Triangle(materiauPignon, b, c, f1, Vector3.right);
    }

    /// <summary>Plaque inclinée d'avant en arrière (panneau solaire, auvent) : un matériau dessus, un autre dessous.</summary>
    public static void Incline(string dessus, string dessous, float x, float z, float largeur, float profondeur, float hauteurAvant, float hauteurArriere)
    {
        float l = largeur / 2f, p = profondeur / 2f;
        Vector3 a = new Vector3(x - l, hauteurAvant, z - p), b = new Vector3(x + l, hauteurAvant, z - p);
        Vector3 c = new Vector3(x + l, hauteurArriere, z + p), d = new Vector3(x - l, hauteurArriere, z + p);
        Face(dessus, a, b, c, d, Vector3.up);
        Vector3 e = Vector3.down * 0.05f;
        Face(dessous, a + e, b + e, c + e, d + e, Vector3.down);
    }

    /// <summary>
    /// Toit à deux pans qui déborde des murs (largeur et profondeur sont celles des murs) ; le faîtage suit l'axe x,
    /// ou l'axe z si on le demande. Les pignons, au nu des murs, ont leur propre matériau.
    /// </summary>
    public static void Toit(string tuile, string pignon, float x, float bas, float z, float largeur, float profondeur, float hauteur, bool faitageEnZ = false, float debord = 0.4f)
    {
        float L = (faitageEnZ ? profondeur : largeur) / 2f, W = (faitageEnZ ? largeur : profondeur) / 2f;
        System.Func<float, float, float, Vector3> P = (s, t, y) => faitageEnZ ? new Vector3(x + t, y, z + s) : new Vector3(x + s, y, z + t);
        Vector3 travers = faitageEnZ ? Vector3.right : Vector3.forward, long_ = faitageEnZ ? Vector3.forward : Vector3.right;
        float chute = debord * hauteur / W;
        Vector3 e = Vector3.down * 0.14f;
        for (int cote = -1; cote <= 1; cote += 2)
        {
            Vector3 e0 = P(-L - debord, cote * (W + debord), bas - chute), e1 = P(L + debord, cote * (W + debord), bas - chute);
            Vector3 f0 = P(-L - debord, 0f, bas + hauteur), f1 = P(L + debord, 0f, bas + hauteur);
            Vector3 n = Vector3.up * W + travers * (cote * hauteur);
            Face(tuile, e0, e1, f1, f0, n);
            Face(tuile, e0 + e, e1 + e, f1 + e, f0 + e, -n);
            Face(tuile, e0, e1, e1 + e, e0 + e, travers * cote);
            Face(tuile, e0, f0, f0 + e, e0 + e, -long_);
            Face(tuile, e1, f1, f1 + e, e1 + e, long_);
        }
        for (int bout = -1; bout <= 1; bout += 2)
            Triangle(pignon, P(bout * L, -W, bas), P(bout * L, W, bas), P(bout * L, 0f, bas + hauteur), long_ * bout);
    }

    /// <summary>Toit à quatre pans sur un rectangle, avec un faîtage (le long de x) plus court que le bâtiment.</summary>
    public static void Croupe(string tuile, float x, float bas, float z, float largeur, float profondeur, float hauteur, float faitage, float debord = 0.4f)
    {
        float l = largeur / 2f + debord, p = profondeur / 2f + debord, f = faitage / 2f;
        Vector3 a = new Vector3(x - l, bas, z - p), b = new Vector3(x + l, bas, z - p), c = new Vector3(x + l, bas, z + p), d = new Vector3(x - l, bas, z + p);
        Vector3 f0 = new Vector3(x - f, bas + hauteur, z), f1 = new Vector3(x + f, bas + hauteur, z);
        Face(tuile, a, b, f1, f0, new Vector3(0, 1, -1));
        Face(tuile, d, c, f1, f0, new Vector3(0, 1, 1));
        Triangle(tuile, a, d, f0, new Vector3(-1, 1, 0));
        Triangle(tuile, b, c, f1, new Vector3(1, 1, 0));
        Face(tuile, a, b, c, d, Vector3.down);
    }

    /// <summary>Toit à un seul pan, plus haut à l'arrière, avec ses murs montés jusque sous la pente.</summary>
    public static void Appentis(string tuile, string mur, float x, float z, float largeur, float profondeur, float mursDepuis, float hauteurAvant, float hauteurArriere, float debord = 0.3f)
    {
        float l = largeur / 2f, p = profondeur / 2f, chute = debord * (hauteurArriere - hauteurAvant) / profondeur;
        Incline(tuile, tuile, x, z, largeur + 2f * debord, profondeur + 2f * debord, hauteurAvant - chute, hauteurArriere + chute);
        for (int cote = -1; cote <= 1; cote += 2)
            Face(mur, new Vector3(x + cote * l, mursDepuis, z - p), new Vector3(x + cote * l, mursDepuis, z + p), new Vector3(x + cote * l, hauteurArriere, z + p), new Vector3(x + cote * l, hauteurAvant, z - p), Vector3.right * cote);
        Face(mur, new Vector3(x - l, mursDepuis, z + p), new Vector3(x + l, mursDepuis, z + p), new Vector3(x + l, hauteurArriere, z + p), new Vector3(x - l, hauteurArriere, z + p), Vector3.forward);
        Face(mur, new Vector3(x - l, mursDepuis, z - p), new Vector3(x + l, mursDepuis, z - p), new Vector3(x + l, hauteurAvant, z - p), new Vector3(x - l, hauteurAvant, z - p), Vector3.back);
    }

    /// <summary>Disque plat dans le plan de la façade (cadran d'horloge, œil-de-bœuf), tourné vers les z négatifs.</summary>
    public static void Disque(string materiau, float x, float y, float z, float rayon, int pans = 14)
    {
        Vector3 centre = new Vector3(x, y, z);
        for (int i = 0; i < pans; i++)
        {
            float a0 = i * Mathf.PI * 2f / pans, a1 = (i + 1) * Mathf.PI * 2f / pans;
            Triangle(materiau, centre, centre + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * rayon, centre + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * rayon, Vector3.back);
        }
    }

    /// <summary>Baie en plein cintre, plate, dans le plan de la façade : un rectangle coiffé d'un demi-cercle.</summary>
    public static void Arche(string materiau, float x, float bas, float z, float largeur, float hauteur, int pans = 8)
    {
        float r = largeur / 2f, naissance = bas + hauteur - r;
        Face(materiau, new Vector3(x - r, bas, z), new Vector3(x + r, bas, z), new Vector3(x + r, naissance, z), new Vector3(x - r, naissance, z), Vector3.back);
        Vector3 centre = new Vector3(x, naissance, z);
        for (int i = 0; i < pans; i++)
        {
            float a0 = i * Mathf.PI / pans, a1 = (i + 1) * Mathf.PI / pans;
            Triangle(materiau, centre, centre + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * r, centre + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * r, Vector3.back);
        }
    }

    /// <summary>
    /// Fenêtre sur la façade du repère courant (plan z, extérieur vers les z négatifs) : cadre, vitre, appui de pierre,
    /// et au choix des croisillons et une paire de volets ouverts.
    /// </summary>
    public static void Fenetre(float x, float bas, float z, float largeur, float hauteur, string cadre = "Blanc", string volets = null, int croisillons = 1)
    {
        Pose(cadre, x, bas - 0.08f, z - 0.03f, largeur + 0.16f, hauteur + 0.16f, 0.06f);
        Pose("Vitre", x, bas, z - 0.05f, largeur, hauteur, 0.06f);
        if (croisillons > 0) Pose(cadre, x, bas, z - 0.06f, 0.07f, hauteur, 0.06f);
        for (int i = 1; i < croisillons + 1 && croisillons > 0; i++)
            Pose(cadre, x, bas + hauteur * i / (croisillons + 1f) + (croisillons == 1 ? hauteur * 0.08f : 0f), z - 0.06f, largeur, 0.07f, 0.06f);
        Pose("Pierre", x, bas - 0.2f, z - 0.1f, largeur + 0.3f, 0.12f, 0.24f);
        if (volets != null)
            foreach (int cote in new[] { -1, 1 })
                Pose(volets, x + cote * (largeur * 0.75f + 0.1f), bas, z - 0.04f, largeur * 0.5f, hauteur, 0.08f);
    }

    static float batX, batZ, batCap;

    /// <summary>
    /// Pose le repère d'un bâtiment entier : tout ce qui suit se dessine comme s'il était à l'origine, façade vers
    /// les z négatifs. « Facade » passe ensuite sur l'une de ses façades, « Corps » revient au bâtiment.
    /// </summary>
    public static void Batiment(float x, float z, float cap = 0f)
    {
        batX = x; batZ = z; batCap = cap;
        Repere(x, z, cap);
    }

    /// <summary>Repère d'une façade du bâtiment en cours : son milieu (dans le repère du bâtiment) et son cap (0 avant, 180 arrière, -90 droite, 90 gauche).</summary>
    public static void Facade(float dx, float dz, float cap)
    {
        Vector3 o = Quaternion.Euler(0f, batCap, 0f) * new Vector3(dx, 0f, dz);
        Repere(batX + o.x, batZ + o.z, batCap + cap);
    }

    /// <summary>Façade d'un volume centré sur le bâtiment en cours, large de « l » et profond de « p » : la face tournée vers « cap ».</summary>
    public static float FacadeDe(float l, float p, float cap, float cx = 0f, float cz = 0f)
    {
        if (cap == 0f) { Facade(cx, cz - p / 2f, 0f); return l; }
        if (cap == 180f) { Facade(cx, cz + p / 2f, 180f); return l; }
        if (cap == -90f) { Facade(cx + l / 2f, cz, -90f); return p; }
        Facade(cx - l / 2f, cz, 90f);
        return p;
    }

    public static void Corps()
    {
        Repere(batX, batZ, batCap);
    }

    /// <summary>Rectangle plat sur la façade du repère courant, décollé de « z » (négatif : vers l'extérieur).</summary>
    public static void Plaque(string materiau, float x, float bas, float largeur, float hauteur, float z = -0.03f)
    {
        Face(materiau, new Vector3(x - largeur / 2f, bas, z), new Vector3(x + largeur / 2f, bas, z), new Vector3(x + largeur / 2f, bas + hauteur, z), new Vector3(x - largeur / 2f, bas + hauteur, z), Vector3.back);
    }

    /// <summary>Fenêtre légère (une vitre plate et, au choix, son encadrement) : pour les tours, qui en ont des centaines.</summary>
    public static void Baie(float x, float bas, float largeur, float hauteur, string cadre = null)
    {
        if (cadre != null) Plaque(cadre, x, bas - 0.1f, largeur + 0.2f, hauteur + 0.2f, -0.02f);
        Plaque("Vitre", x, bas, largeur, hauteur, -0.04f);
    }

    /// <summary>Souche de cheminée et son chapeau.</summary>
    public static void Cheminee(string brique, string chapeau, float x, float bas, float z, float hauteur)
    {
        Pose(brique, x, bas, z, 0.7f, hauteur, 0.7f);
        Pose(chapeau, x, bas + hauteur, z, 0.9f, 0.14f, 0.9f);
        Pose(brique, x, bas + hauteur + 0.14f, z, 0.4f, 0.3f, 0.4f);
    }

    #endregion

    #region Enregistrement

    static Material Materiau(string dossier, string nom, Color couleur)
    {
        string chemin = dossier + "/" + nom + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, chemin);
        }
        m.color = couleur;
        bool brillant = nom == "Vitre" || nom == "Panneau" || nom == "Bassin";
        m.SetFloat("_Glossiness", brillant ? 0.45f : 0.05f);
        m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Mesh Maillage(string dossier, string nom, Piece piece)
    {
        string chemin = dossier + "/" + nom + ".asset";
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
        bool nouveau = mesh == null;
        if (nouveau) mesh = new Mesh();
        mesh.Clear();
        mesh.name = nom;
        mesh.SetVertices(piece.sommets);
        mesh.SetTriangles(piece.triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        if (nouveau) AssetDatabase.CreateAsset(mesh, chemin);
        else EditorUtility.SetDirty(mesh);
        return mesh;
    }

    /// <summary>
    /// Transforme ce qui a été dessiné en objet : un enfant par matériau. Les maillages et les matériaux sont
    /// écrits dans leurs dossiers ; ceux qui existent déjà sont réécrits sans changer d'identifiant.
    /// </summary>
    public static GameObject Assembler(string nom, string dossierMaillages, string dossierMateriaux, Dictionary<string, Color> couleurs, out int sommets)
    {
        Directory.CreateDirectory(dossierMaillages);
        Directory.CreateDirectory(dossierMateriaux);
        AssetDatabase.Refresh();
        GameObject racine = new GameObject(nom);
        sommets = 0;
        foreach (KeyValuePair<string, Piece> paire in pieces)
        {
            Color couleur;
            if (!couleurs.TryGetValue(paire.Key, out couleur))
            {
                Debug.LogError("Atelier : pas de couleur pour le matériau « " + paire.Key + " » de « " + nom + " ».");
                couleur = Color.magenta;
            }
            GameObject go = new GameObject(paire.Key);
            go.transform.SetParent(racine.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = Maillage(dossierMaillages, paire.Key, paire.Value);
            go.AddComponent<MeshRenderer>().sharedMaterial = Materiau(dossierMateriaux, paire.Key, couleur);
            sommets += paire.Value.sommets.Count;
        }
        return racine;
    }

    /// <summary>
    /// Ajoute au modèle une copie d'un prefab du projet (véhicule, arbre, bâtiment d'un pack), sans ses scripts ni ses
    /// collisions. Sa plus grande dimension au sol est ramenée à « longueur » (0 pour garder sa taille), il est tourné
    /// de « cap » degrés et posé à « cible » (x et z du centre, y du dessous). Pour un véhicule, « dansLeSensDeLaLongueur »
    /// met d'abord son grand axe le long de l'axe z, quel que soit le sens dans lequel il a été modelé.
    /// </summary>
    public static GameObject AjouterModele(Transform racine, string chemin, string nom, float longueur, Vector3 cible, float cap, bool dansLeSensDeLaLongueur = true)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
        if (source == null) { Debug.LogWarning("Atelier : modèle introuvable, " + chemin); return null; }
        GameObject copie = Object.Instantiate(source);
        copie.name = nom;
        foreach (MonoBehaviour script in copie.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);
        foreach (Collider collision in copie.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collision);
        foreach (Rigidbody corps in copie.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(corps);

        copie.transform.position = Vector3.zero;
        copie.transform.rotation = Quaternion.identity;
        Bounds volume;
        if (!Placement.Volume(copie, out volume)) { Object.DestroyImmediate(copie); return null; }
        bool enLong = !dansLeSensDeLaLongueur || volume.size.z >= volume.size.x;
        copie.transform.rotation = Quaternion.Euler(0f, cap + (enLong ? 0f : 90f), 0f);
        if (longueur > 0f) copie.transform.localScale *= longueur / Mathf.Max(volume.size.x, volume.size.z);
        Placement.Volume(copie, out volume);
        copie.transform.position += new Vector3(cible.x - volume.center.x, cible.y - volume.min.y, cible.z - volume.center.z);
        copie.transform.SetParent(racine, true);
        return copie;
    }

    /// <summary>
    /// Enregistre le modèle comme prefab de bâtiment. Ses chiffres viennent du catalogue, retrouvé par le nom ;
    /// la taille doit seulement concorder avec celle du catalogue.
    /// </summary>
    public static void Enregistrer(GameObject racine, string cheminPrefab, string nomCatalogue, int taille, int niveau, Type type, int sommets)
    {
        AmenagementPrefab lien = racine.AddComponent<AmenagementPrefab>();
        lien.nom = nomCatalogue;
        lien.taille = taille;
        lien.niveau = niveau;
        lien.type = type;

        Bounds volume;
        Placement.Volume(racine, out volume);
        Directory.CreateDirectory(Path.GetDirectoryName(cheminPrefab));
        PrefabUtility.SaveAsPrefabAsset(racine, cheminPrefab);
        Object.DestroyImmediate(racine);
        AssetDatabase.SaveAssets();
        float occupation = Mathf.Max(volume.size.x, volume.size.z) / (taille * Placement.TailleCase);
        Debug.Log("Atelier : « " + nomCatalogue + " » construit, " + sommets + " sommets, volume " + volume.size + " centre " + volume.center + ", occupation " + occupation.ToString("0.00"));
    }

    #endregion
}
