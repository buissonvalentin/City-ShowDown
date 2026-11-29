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
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), dehors) < 0f) { Vector3 t = b; b = d; d = t; }
        int i = p.sommets.Count;
        p.sommets.AddRange(new[] { a, b, c, d });
        p.triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
    }

    public static void Triangle(string materiau, Vector3 a, Vector3 b, Vector3 c, Vector3 dehors)
    {
        Piece p = Dans(materiau);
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
