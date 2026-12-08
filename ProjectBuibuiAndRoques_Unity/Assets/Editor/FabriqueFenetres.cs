using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectRoquesAndBuiBui;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Relève les fenêtres de chaque modèle de bâtiment, pour que la nuit n'allume qu'elles.
/// Dans les packs, une fenêtre est un rectangle de mur dont la texture dessine une vitre et son cadre : l'outil
/// parcourt les murs de chaque modèle, garde les rectangles où la texture montre bien une vitre (une grande plage
/// sombre et terne, ou claire et bleutée, cernée d'un cadre d'une autre clarté), et découpe un maillage qui
/// recouvre chaque vitre. Les modèles faits à l'atelier ont une matière « Vitre » : ses faces sont prises telles quelles.
/// Le résultat va dans Resources/Fenetres, un fichier par bâtiment, avec un compte rendu dans Logs/fenetres.txt.
/// </summary>
public static class FabriqueFenetres
{
    const string Dossier = "Assets/Resources/Fenetres";
    const float Ecart = 0.03f;            // la lumière est posée un rien devant la vitre
    const float LargeurDePiece = 3.4f;    // une grande baie est découpée en pièces de cette largeur
    const float HauteurDEtage = 3.3f;

    class Image
    {
        public Color32[] px;
        public int l, h;
    }

    static readonly Dictionary<string, Image> images = new Dictionary<string, Image>();

    static Image Lire(Texture texture)
    {
        if (texture == null) return null;
        string chemin = AssetDatabase.GetAssetPath(texture);
        if (string.IsNullOrEmpty(chemin)) return null;
        Image image;
        if (images.TryGetValue(chemin, out image)) return image;
        image = null;
        string ext = Path.GetExtension(chemin).ToLowerInvariant();
        if (ext == ".png" || ext == ".jpg" || ext == ".jpeg")
        {
            Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (t.LoadImage(File.ReadAllBytes(chemin)))
                image = new Image { px = t.GetPixels32(), l = t.width, h = t.height };
            Object.DestroyImmediate(t);
        }
        images[chemin] = image;
        return image;
    }

    class Releve
    {
        public readonly List<Vector3> sommets = new List<Vector3>();
        public readonly List<Vector2> uv = new List<Vector2>();
        public readonly List<Color32> couleurs = new List<Color32>();
        public readonly List<Texture2D> textures = new List<Texture2D>();
        public readonly List<List<int>> triangles = new List<List<int>>();
        public int fenetres;
        public int rectangles, uniformes, pasDeVitre, portes;
        public readonly HashSet<string> matieres = new HashSet<string>();
        public readonly List<string> plates = new List<string>();
        public readonly List<System.Action> grandsPans = new List<System.Action>();

        public List<int> Pour(Texture2D texture)
        {
            int i = textures.IndexOf(texture);
            if (i < 0) { textures.Add(texture); triangles.Add(new List<int>()); i = textures.Count - 1; }
            return triangles[i];
        }
    }

    [MenuItem("City ShowDown/Relever les fenêtres des bâtiments")]
    public static void Construire()
    {
        images.Clear();
        if (AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.DeleteAsset(Dossier);
        AssetDatabase.CreateFolder("Assets/Resources", "Fenetres");
        StringBuilder rapport = new StringBuilder();
        int total = 0, batiments = 0;
        HashSet<string> vus = new HashSet<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            AmenagementPrefab lien = prefab != null ? prefab.GetComponent<AmenagementPrefab>() : null;
            if (lien == null || string.IsNullOrEmpty(lien.nom) || !Catalogue.Contient(lien.nom) || Catalogue.Creer(lien.nom) is Route) continue;
            if (!vus.Add(lien.nom)) { rapport.AppendLine(lien.nom + " : second modèle ignoré, " + chemin); continue; }
            Releve r = Relever(prefab);
            rapport.AppendLine(lien.nom + " : " + r.fenetres + " fenêtres ; " + r.rectangles + " rectangles de mur examinés, dont " + r.uniformes + " unis, "
                + r.pasDeVitre + " sans vitre, " + r.portes + " portes   [" + chemin + "]");
            if (r.plates.Count > 0) rapport.AppendLine("      vitres unies : " + r.plates.Count + ", teintes " + string.Join(" ", new HashSet<string>(r.plates)));
            if (r.fenetres < 30) rapport.AppendLine("      matières : " + string.Join(" ; ", new List<string>(r.matieres).ToArray()));
            if (r.fenetres == 0) continue;
            Enregistrer(lien.nom, r);
            total += r.fenetres;
            batiments++;
        }
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/fenetres.txt", rapport.ToString());
        Debug.Log("Fenêtres relevées : " + total + " sur " + batiments + " bâtiments.");
    }

    static void Enregistrer(string nom, Releve r)
    {
        Mesh mesh = new Mesh { name = "Fenetres" };
        if (r.sommets.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(r.sommets);
        mesh.SetUVs(0, r.uv);
        mesh.SetColors(r.couleurs);
        mesh.subMeshCount = r.triangles.Count;
        for (int i = 0; i < r.triangles.Count; i++) mesh.SetTriangles(r.triangles[i], i);
        mesh.RecalculateBounds();
        FenetresDeNuit f = ScriptableObject.CreateInstance<FenetresDeNuit>();
        f.maillage = mesh;
        f.textures = r.textures.ToArray();
        f.fenetres = r.fenetres;
        AssetDatabase.CreateAsset(f, Dossier + "/" + FenetresDeNuit.Cle(nom) + ".asset");
        AssetDatabase.AddObjectToAsset(mesh, f);
    }

    static bool Affiche(Transform t, Transform racine)
    {
        for (; t != null; t = t.parent)
        {
            if (!t.gameObject.activeSelf) return false;
            if (t == racine) return true;
        }
        return true;
    }

    static bool EstUnVehicule(Transform t, Transform racine)
    {
        for (; t != null && t != racine; t = t.parent)
        {
            string n = t.name.ToLowerInvariant();
            if (n.Contains("vehicle") || n.Contains("voiture") || n.Contains("car_") || n.Contains("truck") || n.Contains("taxi")
                || n.Contains("camion") || n.Contains("airplane") || n.Contains("avion") || n.Contains("boat")) return true;
        }
        return false;
    }

    static Releve Relever(GameObject prefab)
    {
        Releve r = new Releve();
        Transform racine = prefab.transform;
        foreach (MeshFilter filtre in prefab.GetComponentsInChildren<MeshFilter>(true))
        {
            MeshRenderer rendu = filtre.GetComponent<MeshRenderer>();
            Mesh mesh = filtre.sharedMesh;
            if (mesh == null || rendu == null || !rendu.enabled || !Affiche(filtre.transform, racine) || EstUnVehicule(filtre.transform, racine)) continue;
            Matrix4x4 m = racine.worldToLocalMatrix * filtre.transform.localToWorldMatrix;
            Vector3[] sommets = mesh.vertices;
            Vector2[] uv = mesh.uv;
            Vector3[] p = new Vector3[sommets.Length];
            for (int i = 0; i < p.Length; i++) p[i] = m.MultiplyPoint3x4(sommets[i]);
            Material[] materiaux = rendu.sharedMaterials;
            for (int s = 0; s < mesh.subMeshCount && s < materiaux.Length; s++)
            {
                Material materiau = materiaux[s];
                if (materiau == null) continue;
                Texture2D texture = materiau.HasProperty("_MainTex") ? materiau.mainTexture as Texture2D : null;
                Image image = uv.Length == p.Length ? Lire(texture) : null;
                r.matieres.Add(materiau.name + " [" + materiau.shader.name + ", " + (texture != null ? Path.GetFileName(AssetDatabase.GetAssetPath(texture)) : "sans texture") + (image == null ? ", non lue" : "") + "]");
                string nom = materiau.name.ToLowerInvariant();
                bool verre = nom.Contains("vitre") || nom.Contains("glass") || nom.Contains("window") || nom.Contains("verre");
                if (image == null && !verre) continue;
                Murs(r, p, uv, mesh.GetTriangles(s), verre && image == null ? null : image, verre && image == null ? null : texture);
            }
        }
        // Une tour où l'on n'a presque rien trouvé : ses grands pans sombres sont ses vitres.
        float sommet = 0f;
        foreach (Renderer rendu in prefab.GetComponentsInChildren<Renderer>()) sommet = Mathf.Max(sommet, rendu.bounds.max.y - racine.position.y);
        if (r.fenetres < 40 && sommet > 18f) foreach (System.Action pan in r.grandsPans) pan();
        return r;
    }

    /// <summary>Regroupe les triangles de mur qui se touchent dans un même plan, et examine chaque rectangle obtenu.</summary>
    static void Murs(Releve r, Vector3[] p, Vector2[] uv, int[] tri, Image image, Texture2D texture)
    {
        List<int> murs = new List<int>(), plats = new List<int>();
        List<Vector3> normales = new List<Vector3>(), normalesPlates = new List<Vector3>();
        List<Color32> teintes = new List<Color32>();
        for (int t = 0; t + 2 < tri.Length; t += 3)
        {
            Vector3 n = Vector3.Cross(p[tri[t + 1]] - p[tri[t]], p[tri[t + 2]] - p[tri[t]]);
            float aire = n.magnitude / 2f;
            if (aire < 0.02f) continue;
            n.Normalize();
            if (Mathf.Abs(n.y) > 0.35f) continue;
            if (image != null)
            {
                Vector2 a = uv[tri[t]], b = uv[tri[t + 1]], c = uv[tri[t + 2]];
                // Une face d'une seule teinte (les modèles à palette) : la vitre est alors un polygone à part.
                Color32 teinte;
                if (Plat(a, b, c, image, out teinte)) { plats.Add(t); normalesPlates.Add(n); teintes.Add(teinte); continue; }
                float aireTexels = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) / 2f * image.l * image.h;
                if (aireTexels < 12f) continue;
            }
            murs.Add(t);
            normales.Add(n);
        }
        foreach (List<int> ile in Iles(p, tri, murs, normales, null))
        {
            r.rectangles++;
            List<int> faces = new List<int>();
            foreach (int i in ile) faces.Add(murs[i]);
            if (image != null) Texturee(r, p, uv, tri, faces, image, texture);
            else Unie(r, p, tri, faces);
        }
        foreach (List<int> ile in Iles(p, tri, plats, normalesPlates, teintes))
        {
            r.rectangles++;
            List<int> faces = new List<int>();
            foreach (int i in ile) faces.Add(plats[i]);
            Plate(r, p, tri, faces, teintes[ile[0]]);
        }
    }

    /// <summary>Union des triangles qui partagent un sommet (à deux millimètres près), regardent du même côté et, si on le demande, ont la même teinte.</summary>
    static List<List<int>> Iles(Vector3[] p, int[] tri, List<int> murs, List<Vector3> normales, List<Color32> teintes)
    {
        List<List<int>> resultat = new List<List<int>>();
        if (murs.Count == 0) return resultat;
        int[] parent = new int[murs.Count];
        for (int i = 0; i < parent.Length; i++) parent[i] = i;
        System.Func<int, int> racineDe = null;
        racineDe = i => { while (parent[i] != i) { parent[i] = parent[parent[i]]; i = parent[i]; } return i; };
        Dictionary<Vector3Int, List<int>> parPoint = new Dictionary<Vector3Int, List<int>>();
        for (int i = 0; i < murs.Count; i++)
            for (int k = 0; k < 3; k++)
            {
                Vector3 q = p[tri[murs[i] + k]];
                Vector3Int cle = new Vector3Int(Mathf.RoundToInt(q.x * 500f), Mathf.RoundToInt(q.y * 500f), Mathf.RoundToInt(q.z * 500f));
                List<int> liste;
                if (!parPoint.TryGetValue(cle, out liste)) parPoint[cle] = liste = new List<int>();
                foreach (int j in liste)
                    if (Vector3.Dot(normales[i], normales[j]) > 0.97f && (teintes == null || Proches(teintes[i], teintes[j]))) parent[racineDe(i)] = racineDe(j);
                liste.Add(i);
            }
        Dictionary<int, List<int>> iles = new Dictionary<int, List<int>>();
        for (int i = 0; i < murs.Count; i++)
        {
            int racine = racineDe(i);
            List<int> liste;
            if (!iles.TryGetValue(racine, out liste)) { iles[racine] = liste = new List<int>(); resultat.Add(liste); }
            liste.Add(i);
        }
        return resultat;
    }

    static bool Proches(Color32 a, Color32 b)
    {
        return Mathf.Abs(a.r - b.r) <= 10 && Mathf.Abs(a.g - b.g) <= 10 && Mathf.Abs(a.b - b.b) <= 10;
    }

    static Color32 Texel(Vector2 q, Image image)
    {
        return image.px[Modulo(Mathf.FloorToInt(q.y * image.h), image.h) * image.l + Modulo(Mathf.FloorToInt(q.x * image.l), image.l)];
    }

    /// <summary>Le triangle ne montre-t-il qu'une teinte de la texture ? (sept sondes, un peu en retrait des bords)</summary>
    static bool Plat(Vector2 a, Vector2 b, Vector2 c, Image image, out Color32 teinte)
    {
        Vector2 g = (a + b + c) / 3f;
        teinte = Texel(g, image);
        Vector2[] sondes = { Vector2.Lerp(a, g, 0.12f), Vector2.Lerp(b, g, 0.12f), Vector2.Lerp(c, g, 0.12f),
            Vector2.Lerp((a + b) / 2f, g, 0.12f), Vector2.Lerp((b + c) / 2f, g, 0.12f), Vector2.Lerp((c + a) / 2f, g, 0.12f) };
        foreach (Vector2 s in sondes) if (!Proches(Texel(s, image), teinte)) return false;
        return true;
    }

    /// <summary>
    /// Un polygone de mur d'une seule teinte : c'est une vitre s'il en a la teinte (sombre et terne, ou bleutée)
    /// et la taille (ni un pan de mur entier, ni une baguette, ni une porte).
    /// </summary>
    static void Plate(Releve r, Vector3[] p, int[] tri, List<int> ile, Color32 teinte)
    {
        float cr = teinte.r / 255f, cg = teinte.g / 255f, cb = teinte.b / 255f;
        float saturation = Mathf.Max(cr, Mathf.Max(cg, cb)) - Mathf.Min(cr, Mathf.Min(cg, cb));
        float clarte = Clarte(teinte);
        bool bleutee = cb >= cr + 0.04f && cb >= cg - 0.02f;
        bool vitre = bleutee ? (clarte < 0.45f || saturation > 0.10f) : clarte < 0.36f && saturation < 0.14f;
        if (!vitre) { r.uniformes++; return; }
        Vector3 n = Vector3.Cross(p[tri[ile[0] + 1]] - p[tri[ile[0]]], p[tri[ile[0] + 2]] - p[tri[ile[0]]]).normalized;
        Vector3 travers = Vector3.Cross(Vector3.up, n).normalized;
        float aMin = float.MaxValue, aMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue, aire = 0f;
        foreach (int t in ile)
        {
            aire += Vector3.Cross(p[tri[t + 1]] - p[tri[t]], p[tri[t + 2]] - p[tri[t]]).magnitude / 2f;
            for (int k = 0; k < 3; k++)
            {
                float a = Vector3.Dot(p[tri[t + k]], travers);
                aMin = Mathf.Min(aMin, a); aMax = Mathf.Max(aMax, a);
                yMin = Mathf.Min(yMin, p[tri[t + k]].y); yMax = Mathf.Max(yMax, p[tri[t + k]].y);
            }
        }
        float large = aMax - aMin, haut = yMax - yMin;
        // Une baguette, un pan de mur, une forme biscornue (la vitre remplit son rectangle).
        if (large < 0.55f || haut < 0.55f || aire < large * haut * 0.7f) { r.uniformes++; return; }
        bool bandeau = haut <= 4.6f && large <= 14f, colonne = large <= 3.2f && bleutee;
        if (!bandeau && !colonne && !(bleutee && clarte >= 0.3f))
        {
            // Un grand pan sombre : la façade de verre d'une tour, peut-être. On tranchera quand tout le modèle sera vu.
            r.pasDeVitre++;
            if (haut > 6f && large > 3f) r.grandsPans.Add(() => Unie(r, p, tri, ile));
            return;
        }
        if (yMin < 0.9f && haut < 3.2f && haut > 1.6f && large < 2.4f) { r.portes++; return; }
        r.plates.Add(teinte.r + "," + teinte.g + "," + teinte.b);
        Unie(r, p, tri, ile);
    }

    static float Clarte(Color32 c)
    {
        return (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;
    }

    /// <summary>Un rectangle de mur texturé : est-ce une fenêtre ? Si oui, une pièce de lumière par vitre.</summary>
    static void Texturee(Releve r, Vector3[] p, Vector2[] uv, int[] tri, List<int> ile, Image image, Texture2D texture)
    {
        // Emprise du rectangle dans la texture, en texels.
        float uMin = float.MaxValue, vMin = float.MaxValue, uMax = float.MinValue, vMax = float.MinValue;
        float yMin = float.MaxValue, yMax = float.MinValue;
        foreach (int t in ile)
            for (int k = 0; k < 3; k++)
            {
                Vector2 q = uv[tri[t + k]];
                uMin = Mathf.Min(uMin, q.x * image.l); uMax = Mathf.Max(uMax, q.x * image.l);
                vMin = Mathf.Min(vMin, q.y * image.h); vMax = Mathf.Max(vMax, q.y * image.h);
                yMin = Mathf.Min(yMin, p[tri[t + k]].y); yMax = Mathf.Max(yMax, p[tri[t + k]].y);
            }
        int x0 = Mathf.FloorToInt(uMin + 0.01f), y0 = Mathf.FloorToInt(vMin + 0.01f);
        int l = Mathf.CeilToInt(uMax - 0.01f) - x0, h = Mathf.CeilToInt(vMax - 0.01f) - y0;
        if (l < 3 || h < 3 || (long)l * h > 4000000L) { r.uniformes++; return; }

        // Quels texels sont dans le rectangle, et leur clarté.
        bool[] dedans = new bool[l * h];
        float[] clarte = new float[l * h];
        Color32[] couleur = new Color32[l * h];
        int compte = 0;
        float min = 1f, max = 0f;
        foreach (int t in ile)
        {
            Vector2 a = Texels(uv[tri[t]], image), b = Texels(uv[tri[t + 1]], image), c = Texels(uv[tri[t + 2]], image);
            int tx0 = Mathf.Max(x0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)))), tx1 = Mathf.Min(x0 + l - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int ty0 = Mathf.Max(y0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)))), ty1 = Mathf.Min(y0 + h - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));
            for (int y = ty0; y <= ty1; y++)
                for (int x = tx0; x <= tx1; x++)
                {
                    int i = (y - y0) * l + (x - x0);
                    if (dedans[i] || !DansLeTriangle(new Vector2(x + 0.5f, y + 0.5f), a, b, c)) continue;
                    dedans[i] = true;
                    Color32 texel = image.px[Modulo(y, image.h) * image.l + Modulo(x, image.l)];
                    couleur[i] = texel;
                    clarte[i] = Clarte(texel);
                    min = Mathf.Min(min, clarte[i]); max = Mathf.Max(max, clarte[i]);
                    compte++;
                }
        }
        if (compte < 12 || max - min < 0.12f) { r.uniformes++; return; }

        // Deux clartés : la vitre et son cadre. La vitre est celle qui couvre le plus.
        float sombre = min, clair = max;
        for (int tour = 0; tour < 8; tour++)
        {
            float sS = 0f, sC = 0f; int nS = 0, nC = 0;
            float milieu = (sombre + clair) / 2f;
            for (int i = 0; i < clarte.Length; i++)
            {
                if (!dedans[i]) continue;
                if (clarte[i] < milieu) { sS += clarte[i]; nS++; } else { sC += clarte[i]; nC++; }
            }
            if (nS > 0) sombre = sS / nS;
            if (nC > 0) clair = sC / nC;
        }
        float seuil = (sombre + clair) / 2f;
        int sombres = 0;
        for (int i = 0; i < clarte.Length; i++) if (dedans[i] && clarte[i] < seuil) sombres++;
        bool vitreSombre = sombres * 2 >= compte;
        int vitres = vitreSombre ? sombres : compte - sombres;
        if (clair - sombre < 0.10f || vitres < compte * 0.45f || vitres > compte * 0.985f) { r.uniformes++; return; }

        // La teinte de la vitre : sombre et terne (ou bleutée), ou bien claire et bleutée. Ni brique, ni bois, ni enseigne.
        float sr = 0f, sg = 0f, sb = 0f;
        for (int i = 0; i < clarte.Length; i++)
        {
            if (!dedans[i] || (clarte[i] < seuil) != vitreSombre) continue;
            sr += couleur[i].r; sg += couleur[i].g; sb += couleur[i].b;
        }
        sr /= vitres * 255f; sg /= vitres * 255f; sb /= vitres * 255f;
        float saturation = Mathf.Max(sr, Mathf.Max(sg, sb)) - Mathf.Min(sr, Mathf.Min(sg, sb));
        float moyenne = 0.299f * sr + 0.587f * sg + 0.114f * sb;
        bool bleutee = sb >= sr + 0.02f;
        bool vitre = vitreSombre ? moyenne < 0.5f && (saturation < 0.16f || bleutee) : bleutee && moyenne > 0.45f;
        if (!vitre) { r.pasDeVitre++; return; }

        // Une porte : étroite, basse, les pieds au sol.
        Vector3 n = Vector3.Cross(p[tri[ile[0] + 1]] - p[tri[ile[0]]], p[tri[ile[0] + 2]] - p[tri[ile[0]]]).normalized;
        Vector3 travers = Vector3.Cross(Vector3.up, n).normalized;
        float aMin = float.MaxValue, aMax = float.MinValue;
        foreach (int t in ile)
            for (int k = 0; k < 3; k++)
            {
                float a = Vector3.Dot(p[tri[t + k]], travers);
                aMin = Mathf.Min(aMin, a); aMax = Mathf.Max(aMax, a);
            }
        if (yMin < 0.9f && yMax - yMin < 3.2f && yMax - yMin > 1.6f && aMax - aMin < 2.4f) { r.portes++; return; }

        // Les vitres : plages de texels de vitre qui se touchent (un croisillon d'un texel ne les sépare pas).
        bool[] plage = new bool[l * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < l; x++)
            {
                bool trouve = false;
                for (int dy = -1; dy <= 1 && !trouve; dy++)
                    for (int dx = -1; dx <= 1 && !trouve; dx++)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || yy < 0 || xx >= l || yy >= h) continue;
                        int j = yy * l + xx;
                        trouve = dedans[j] && (clarte[j] < seuil) == vitreSombre;
                    }
                plage[y * l + x] = trouve && dedans[y * l + x];
            }
        int[] etiquette = new int[l * h];
        Stack<int> pile = new Stack<int>();
        int prochaine = 0;
        for (int depart = 0; depart < plage.Length; depart++)
        {
            if (!plage[depart] || etiquette[depart] != 0) continue;
            int e = ++prochaine;
            int bx0 = int.MaxValue, by0 = int.MaxValue, bx1 = int.MinValue, by1 = int.MinValue, texels = 0;
            pile.Push(depart);
            etiquette[depart] = e;
            while (pile.Count > 0)
            {
                int i = pile.Pop();
                int x = i % l, y = i / l;
                if ((clarte[i] < seuil) == vitreSombre)
                {
                    texels++;
                    bx0 = Mathf.Min(bx0, x); bx1 = Mathf.Max(bx1, x); by0 = Mathf.Min(by0, y); by1 = Mathf.Max(by1, y);
                }
                if (x > 0 && plage[i - 1] && etiquette[i - 1] == 0) { etiquette[i - 1] = e; pile.Push(i - 1); }
                if (x < l - 1 && plage[i + 1] && etiquette[i + 1] == 0) { etiquette[i + 1] = e; pile.Push(i + 1); }
                if (y > 0 && plage[i - l] && etiquette[i - l] == 0) { etiquette[i - l] = e; pile.Push(i - l); }
                if (y < h - 1 && plage[i + l] && etiquette[i + l] == 0) { etiquette[i + l] = e; pile.Push(i + l); }
            }
            if (texels < 9) continue;
            Rect vitreTexels = Rect.MinMaxRect(x0 + bx0, y0 + by0, x0 + bx1 + 1, y0 + by1 + 1);
            Decouper(r, p, uv, tri, ile, image, texture, vitreTexels, n, travers, seuil, vitreSombre);
        }
    }

    static Vector2 Texels(Vector2 uv, Image image)
    {
        return new Vector2(uv.x * image.l, uv.y * image.h);
    }

    static int Modulo(int a, int n)
    {
        int m = a % n;
        return m < 0 ? m + n : m;
    }

    static bool DansLeTriangle(Vector2 q, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (q.x - b.x) * (a.y - b.y) - (a.x - b.x) * (q.y - b.y);
        float d2 = (q.x - c.x) * (b.y - c.y) - (b.x - c.x) * (q.y - c.y);
        float d3 = (q.x - a.x) * (c.y - a.y) - (c.x - a.x) * (q.y - a.y);
        bool negatif = d1 < 0 || d2 < 0 || d3 < 0, positif = d1 > 0 || d2 > 0 || d3 > 0;
        return !(negatif && positif);
    }

    /// <summary>
    /// Une vitre de la texture : on la découpe dans les triangles du mur. Si elle est très large ou très haute
    /// (une façade de verre), elle est partagée en pièces de la taille d'une pièce d'habitation.
    /// </summary>
    static void Decouper(Releve r, Vector3[] p, Vector2[] uv, int[] tri, List<int> ile, Image image, Texture2D texture, Rect vitre, Vector3 n, Vector3 travers, float seuil, bool vitreSombre)
    {
        // Taille de la vitre dans le monde, d'après le premier triangle : unités par texel, en large et en haut.
        int t0 = ile[0];
        Vector2 a = Texels(uv[tri[t0]], image), b = Texels(uv[tri[t0 + 1]], image), c = Texels(uv[tri[t0 + 2]], image);
        Vector3 pa = p[tri[t0]], pb = p[tri[t0 + 1]], pc = p[tri[t0 + 2]];
        float det = (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
        if (Mathf.Abs(det) < 1e-6f) return;
        Vector3 parU = ((pb - pa) * (c.y - a.y) - (pc - pa) * (b.y - a.y)) / det;
        Vector3 parV = ((pc - pa) * (b.x - a.x) - (pb - pa) * (c.x - a.x)) / det;
        float largeur = vitre.width * parU.magnitude, hauteur = vitre.height * parV.magnitude;
        // La texture peut être couchée : on compte les pièces le long de chaque axe de la texture.
        bool uEstHorizontal = Mathf.Abs(parU.normalized.y) < 0.7f;
        int nu = Mathf.Max(1, Mathf.RoundToInt(largeur / (uEstHorizontal ? LargeurDePiece : HauteurDEtage) * 0.75f));
        int nv = Mathf.Max(1, Mathf.RoundToInt(hauteur / (uEstHorizontal ? HauteurDEtage : LargeurDePiece) * 0.75f));
        if (largeur < (uEstHorizontal ? 5f : 4.4f)) nu = 1;
        if (hauteur < (uEstHorizontal ? 4.4f : 5f)) nv = 1;
        List<int> sortie = r.Pour(texture);
        for (int iu = 0; iu < nu; iu++)
            for (int iv = 0; iv < nv; iv++)
            {
                Rect piece = Rect.MinMaxRect(
                    Mathf.Lerp(vitre.xMin, vitre.xMax, iu / (float)nu), Mathf.Lerp(vitre.yMin, vitre.yMax, iv / (float)nv),
                    Mathf.Lerp(vitre.xMin, vitre.xMax, (iu + 1) / (float)nu), Mathf.Lerp(vitre.yMin, vitre.yMax, (iv + 1) / (float)nv));
                int numero = r.fenetres + 1;
                Color32 marque = new Color32((byte)(numero & 255), (byte)Mathf.RoundToInt(seuil * 255f), (byte)(vitreSombre ? 255 : 0), (byte)((numero >> 8) & 255));
                float aire = 0f;
                foreach (int t in ile)
                {
                    Vector2 ta = Texels(uv[tri[t]], image), tb = Texels(uv[tri[t + 1]], image), tc = Texels(uv[tri[t + 2]], image);
                    List<Vector2> poly = Rogner(new List<Vector2> { ta, tb, tc }, piece);
                    if (poly.Count < 3) continue;
                    float d = (tb.x - ta.x) * (tc.y - ta.y) - (tc.x - ta.x) * (tb.y - ta.y);
                    if (Mathf.Abs(d) < 1e-6f) continue;
                    int premier = r.sommets.Count;
                    foreach (Vector2 q in poly)
                    {
                        float wb = ((q.x - ta.x) * (tc.y - ta.y) - (tc.x - ta.x) * (q.y - ta.y)) / d;
                        float wc = ((tb.x - ta.x) * (q.y - ta.y) - (q.x - ta.x) * (tb.y - ta.y)) / d;
                        Vector3 point = p[tri[t]] + (p[tri[t + 1]] - p[tri[t]]) * wb + (p[tri[t + 2]] - p[tri[t]]) * wc;
                        r.sommets.Add(point + n * Ecart);
                        r.uv.Add(new Vector2(q.x / image.l, q.y / image.h));
                        r.couleurs.Add(marque);
                    }
                    for (int k = 1; k + 1 < poly.Count; k++)
                    {
                        Vector3 s0 = r.sommets[premier], s1 = r.sommets[premier + k], s2 = r.sommets[premier + k + 1];
                        Vector3 normale = Vector3.Cross(s1 - s0, s2 - s0);
                        aire += normale.magnitude / 2f;
                        if (Vector3.Dot(normale, n) >= 0f) { sortie.Add(premier); sortie.Add(premier + k); sortie.Add(premier + k + 1); }
                        else { sortie.Add(premier); sortie.Add(premier + k + 1); sortie.Add(premier + k); }
                    }
                }
                if (aire > 0.12f) r.fenetres++;
            }
    }

    /// <summary>Rogne un polygone convexe par un rectangle (Sutherland-Hodgman).</summary>
    static List<Vector2> Rogner(List<Vector2> poly, Rect r)
    {
        for (int bord = 0; bord < 4 && poly.Count >= 3; bord++)
        {
            List<Vector2> sortie = new List<Vector2>();
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], b = poly[(i + 1) % poly.Count];
                float da = Distance(a, r, bord), db = Distance(b, r, bord);
                if (da >= 0f) sortie.Add(a);
                if ((da >= 0f) != (db >= 0f)) sortie.Add(a + (b - a) * (da / (da - db)));
            }
            poly = sortie;
        }
        return poly;
    }

    static float Distance(Vector2 q, Rect r, int bord)
    {
        switch (bord)
        {
            case 0: return q.x - r.xMin;
            case 1: return r.xMax - q.x;
            case 2: return q.y - r.yMin;
            default: return r.yMax - q.y;
        }
    }

    /// <summary>Une face de matière « Vitre », sans texture : la face entière est une fenêtre, partagée en pièces si elle est longue.</summary>
    static void Unie(Releve r, Vector3[] p, int[] tri, List<int> ile)
    {
        Vector3 n = Vector3.Cross(p[tri[ile[0] + 1]] - p[tri[ile[0]]], p[tri[ile[0] + 2]] - p[tri[ile[0]]]).normalized;
        Vector3 travers = Vector3.Cross(Vector3.up, n).normalized;
        Vector3 haut = Vector3.Cross(n, travers).normalized;
        Vector3 origine = p[tri[ile[0]]];
        float aMin = float.MaxValue, aMax = float.MinValue, bMin = float.MaxValue, bMax = float.MinValue;
        foreach (int t in ile)
            for (int k = 0; k < 3; k++)
            {
                Vector3 q = p[tri[t + k]] - origine;
                float a = Vector3.Dot(q, travers), b = Vector3.Dot(q, haut);
                aMin = Mathf.Min(aMin, a); aMax = Mathf.Max(aMax, a); bMin = Mathf.Min(bMin, b); bMax = Mathf.Max(bMax, b);
            }
        if (aMax - aMin < 0.5f || bMax - bMin < 0.5f) { r.uniformes++; return; }
        int na = aMax - aMin < 5f ? 1 : Mathf.Max(1, Mathf.RoundToInt((aMax - aMin) / LargeurDePiece));
        int nb = bMax - bMin < 4.4f ? 1 : Mathf.Max(1, Mathf.RoundToInt((bMax - bMin) / HauteurDEtage));
        List<int> sortie = r.Pour(null);
        for (int ia = 0; ia < na; ia++)
            for (int ib = 0; ib < nb; ib++)
            {
                // Un mince montant entre deux pièces d'une même baie.
                float marge = na > 1 ? 0.12f : 0f, allege = nb > 1 ? 0.3f : 0f;
                Rect piece = Rect.MinMaxRect(
                    Mathf.Lerp(aMin, aMax, ia / (float)na) + marge, Mathf.Lerp(bMin, bMax, ib / (float)nb) + allege,
                    Mathf.Lerp(aMin, aMax, (ia + 1) / (float)na) - marge, Mathf.Lerp(bMin, bMax, (ib + 1) / (float)nb) - allege);
                int numero = r.fenetres + 1;
                Color32 marque = new Color32((byte)(numero & 255), 0, 0, (byte)((numero >> 8) & 255));
                float aire = 0f;
                foreach (int t in ile)
                {
                    List<Vector2> poly = new List<Vector2>();
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 q = p[tri[t + k]] - origine;
                        poly.Add(new Vector2(Vector3.Dot(q, travers), Vector3.Dot(q, haut)));
                    }
                    poly = Rogner(poly, piece);
                    if (poly.Count < 3) continue;
                    int premier = r.sommets.Count;
                    foreach (Vector2 q in poly)
                    {
                        r.sommets.Add(origine + travers * q.x + haut * q.y + n * Ecart);
                        r.uv.Add(new Vector2(0.5f, 0.5f));
                        r.couleurs.Add(marque);
                    }
                    for (int k = 1; k + 1 < poly.Count; k++)
                    {
                        Vector3 s0 = r.sommets[premier], s1 = r.sommets[premier + k], s2 = r.sommets[premier + k + 1];
                        Vector3 normale = Vector3.Cross(s1 - s0, s2 - s0);
                        aire += normale.magnitude / 2f;
                        if (Vector3.Dot(normale, n) >= 0f) { sortie.Add(premier); sortie.Add(premier + k); sortie.Add(premier + k + 1); }
                        else { sortie.Add(premier); sortie.Add(premier + k + 1); sortie.Add(premier + k); }
                    }
                }
                if (aire > 0.12f) r.fenetres++;
            }
    }
}
