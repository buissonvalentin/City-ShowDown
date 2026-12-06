using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Le drapeau tricolore de la mairie : un mât planté sur le point le plus haut du bâtiment, et une étoffe
/// qui ondule au vent. L'étoffe est un petit maillage dont les sommets sont déplacés à chaque image ; le vent
/// souffle au même rythme quelle que soit la vitesse du jeu, et tourne lentement.
/// </summary>
public class Drapeau : MonoBehaviour
{
    const int Colonnes = 14, Rangees = 6;
    const float Longueur = 5.4f, Hauteur = 3.6f, HauteurDuMat = 6.5f;

    /// <summary>Les drapeaux hissés en ce moment (pour les contrôles automatiques).</summary>
    public static readonly List<Drapeau> Hisses = new List<Drapeau>();

    static Material materiauEtoffe, materiauMat, materiauPomme;

    Transform mat, etoffe;
    Mesh maillage;
    Vector3[] sommets;
    Vector3 dernierBout;
    float phase;

    /// <summary>Déplacement du bout libre de l'étoffe entre les deux dernières images : nul, le drapeau est figé.</summary>
    public float Battement { get; private set; }
    /// <summary>Le pied du mât, dans le monde.</summary>
    public Vector3 Pied { get { return mat != null ? mat.position : transform.position; } }
    /// <summary>Vrai si le mât a trouvé un toit où se poser (sinon il est planté au sol, devant le bâtiment).</summary>
    public bool SurLeToit { get; private set; }

    void OnEnable() { if (!Hisses.Contains(this)) Hisses.Add(this); }
    void OnDisable() { Hisses.Remove(this); }
    void OnDestroy() { if (maillage != null) Destroy(maillage); }

    public void Hisser(Amenagement a)
    {
        if (mat != null) return;
        phase = (a.PosX * 7 + a.PosY * 13) % 10;

        mat = new GameObject("Drapeau").transform;
        mat.gameObject.AddComponent<HorsVolume>();
        mat.SetParent(transform, true);
        mat.position = PointLePlusHaut(a);
        mat.rotation = Quaternion.identity;
        // Le modèle a pu être agrandi ou réduit : le drapeau garde sa taille.
        Vector3 parent = transform.lossyScale;
        mat.localScale = new Vector3(1f / Mathf.Max(0.001f, parent.x), 1f / Mathf.Max(0.001f, parent.y), 1f / Mathf.Max(0.001f, parent.z));

        Piece(PrimitiveType.Cylinder, "Mat", new Vector3(0f, HauteurDuMat / 2f, 0f), new Vector3(0.16f, HauteurDuMat / 2f, 0.16f), MateriauUni(ref materiauMat, new Color(0.86f, 0.86f, 0.84f), 0.3f));
        Piece(PrimitiveType.Sphere, "Pomme", new Vector3(0f, HauteurDuMat + 0.12f, 0f), Vector3.one * 0.36f, MateriauUni(ref materiauPomme, new Color(0.83f, 0.68f, 0.22f), 0.6f));

        etoffe = new GameObject("Etoffe").transform;
        etoffe.gameObject.layer = 2;
        etoffe.gameObject.AddComponent<HorsVolume>();
        etoffe.SetParent(mat, false);
        etoffe.localPosition = new Vector3(0f, HauteurDuMat - Hauteur - 0.05f, 0f);
        maillage = ConstruireLEtoffe();
        etoffe.gameObject.AddComponent<MeshFilter>().sharedMesh = maillage;
        MeshRenderer rendu = etoffe.gameObject.AddComponent<MeshRenderer>();
        rendu.sharedMaterial = MateriauEtoffe();
        Onduler(0f);
        foreach (Transform t in mat.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
    }

    void Piece(PrimitiveType forme, string nom, Vector3 centre, Vector3 taille, Material materiau)
    {
        GameObject go = GameObject.CreatePrimitive(forme);
        go.name = nom;
        go.AddComponent<HorsVolume>();
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(mat, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = materiau;
    }

    static Material MateriauUni(ref Material m, Color couleur, float brillance)
    {
        if (m != null) return m;
        m = new Material(Shader.Find("Standard"));
        m.color = couleur;
        m.SetFloat("_Glossiness", brillance);
        return m;
    }

    /// <summary>Bleu, blanc, rouge : trois bandes verticales, le bleu contre le mât.</summary>
    static Material MateriauEtoffe()
    {
        if (materiauEtoffe != null) return materiauEtoffe;
        Texture2D bandes = new Texture2D(3, 1, TextureFormat.RGB24, false);
        bandes.filterMode = FilterMode.Point;
        bandes.wrapMode = TextureWrapMode.Clamp;
        bandes.SetPixels(new[] { new Color(0.05f, 0.34f, 0.78f), new Color(1f, 1f, 0.98f), new Color(0.94f, 0.22f, 0.20f) });
        bandes.Apply();
        materiauEtoffe = new Material(Shader.Find("Standard"));
        materiauEtoffe.mainTexture = bandes;
        materiauEtoffe.SetFloat("_Glossiness", 0.05f);
        // Un peu de lumière propre : la face à l'ombre garde ses trois couleurs lisibles.
        materiauEtoffe.EnableKeyword("_EMISSION");
        materiauEtoffe.SetTexture("_EmissionMap", bandes);
        materiauEtoffe.SetColor("_EmissionColor", new Color(0.32f, 0.32f, 0.32f));
        return materiauEtoffe;
    }

    /// <summary>Une grille vue des deux côtés : chaque face a ses propres sommets, pour être éclairée du bon côté.</summary>
    Mesh ConstruireLEtoffe()
    {
        int parFace = (Colonnes + 1) * (Rangees + 1);
        sommets = new Vector3[parFace * 2];
        Vector2[] uv = new Vector2[parFace * 2];
        List<int> triangles = new List<int>();
        for (int j = 0; j <= Rangees; j++)
            for (int i = 0; i <= Colonnes; i++)
            {
                int k = j * (Colonnes + 1) + i;
                // Le centre de chaque bande tombe au milieu d'un pixel de la texture.
                uv[k] = uv[k + parFace] = new Vector2(i / (float)Colonnes, j / (float)Rangees);
            }
        for (int j = 0; j < Rangees; j++)
            for (int i = 0; i < Colonnes; i++)
            {
                int a = j * (Colonnes + 1) + i, b = a + 1, c = a + Colonnes + 1, d = c + 1;
                triangles.AddRange(new[] { a, c, b, b, c, d });
                triangles.AddRange(new[] { a + parFace, b + parFace, c + parFace, b + parFace, d + parFace, c + parFace });
            }
        Mesh m = new Mesh();
        m.name = "Drapeau";
        m.MarkDynamic();
        m.vertices = sommets;
        m.uv = uv;
        m.SetTriangles(triangles, 0);
        return m;
    }

    void Update()
    {
        if (maillage == null) return;
        Onduler(Time.unscaledTime);
    }

    /// <summary>
    /// L'étoffe part du mât dans le sens du vent ; plus on s'éloigne du mât, plus elle bat. Deux ondes de
    /// longueurs différentes se superposent pour que le mouvement ne se répète pas à l'identique.
    /// </summary>
    void Onduler(float t)
    {
        // Le vent tourne lentement autour d'une direction dominante.
        float cap = 35f + 22f * Mathf.Sin(t * 0.21f + phase) + 9f * Mathf.Sin(t * 0.63f + phase * 2f);
        etoffe.rotation = Quaternion.Euler(0f, cap, 0f);
        float force = 0.85f + 0.15f * Mathf.Sin(t * 0.9f + phase);
        int parFace = (Colonnes + 1) * (Rangees + 1);
        for (int j = 0; j <= Rangees; j++)
            for (int i = 0; i <= Colonnes; i++)
            {
                float u = i / (float)Colonnes, v = j / (float)Rangees;
                float onde = Mathf.Sin(u * 7.5f - t * 6.2f + phase + v * 0.8f) * 0.34f + Mathf.Sin(u * 13f - t * 9.4f + v * 2.1f) * 0.12f;
                // Le bas de l'étoffe pend un peu plus loin du mât que le haut, et le bout libre retombe.
                float x = u * Longueur * (0.97f - 0.05f * (1f - v) * u);
                float y = v * Hauteur - u * u * 0.45f * (1.1f - force);
                float z = onde * u * force;
                int k = j * (Colonnes + 1) + i;
                sommets[k] = sommets[k + parFace] = new Vector3(x, y, z);
            }
        maillage.vertices = sommets;
        maillage.RecalculateNormals();
        maillage.RecalculateBounds();
        Vector3 bout = etoffe.TransformPoint(sommets[Colonnes]);
        Battement = (bout - dernierBout).magnitude;
        dernierBout = bout;
    }

    /// <summary>
    /// Où planter le mât : sur le toit, au point le plus haut du bâtiment. On le cherche en laissant tomber des
    /// rayons sur les volumes du modèle (pas sur ses arbres ni ses petits objets). Sans volume où se poser, le mât
    /// est planté au sol, à un coin de la parcelle.
    /// </summary>
    Vector3 PointLePlusHaut(Amenagement a)
    {
        Vector3 centre = Placement.CentreEmprise(a, 0f);
        float demi = a.Taille * Placement.TailleCase / 2f;
        List<Collider> volumes = new List<Collider>();
        float plafond = 0f;
        // Le modèle vient d'être posé : la physique doit connaître sa place avant qu'on lise ses volumes.
        Physics.SyncTransforms();
        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            if (c.isTrigger || !c.enabled || EstDeLaVegetation(c.transform)) continue;
            Bounds b = c.bounds;
            // Une pièce large d'au moins quatre unités : un corps de bâtiment, pas un lampadaire.
            if (Mathf.Min(b.size.x, b.size.z) < 4f || b.size.y < 3f) continue;
            volumes.Add(c);
            plafond = Mathf.Max(plafond, b.max.y);
        }
        Vector3 meilleur = Vector3.zero;
        float haut = float.NegativeInfinity;
        // Une grille de rayons sur l'emprise, tous les deux mètres et demi.
        for (float dx = -demi + 2.5f; dx <= demi - 2.5f && volumes.Count > 0; dx += 2.5f)
            for (float dz = -demi + 2.5f; dz <= demi - 2.5f; dz += 2.5f)
            {
                Ray rayon = new Ray(new Vector3(centre.x + dx, plafond + 20f, centre.z + dz), Vector3.down);
                foreach (Collider c in volumes)
                {
                    RaycastHit touche;
                    if (!c.Raycast(rayon, out touche, plafond + 40f)) continue;
                    // À hauteur égale, on préfère le point le plus près du centre.
                    float note = touche.point.y - 0.02f * (Mathf.Abs(dx) + Mathf.Abs(dz));
                    if (note <= haut) continue;
                    haut = note;
                    meilleur = touche.point;
                }
            }
        if (!float.IsNegativeInfinity(haut) && meilleur.y > 2f)
        {
            SurLeToit = true;
            return meilleur + Vector3.down * 0.15f;
        }
        SurLeToit = false;
        return centre + new Vector3(demi - 1.5f, Placement.HauteurModeles, -demi + 1.5f);
    }

    static bool EstDeLaVegetation(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            if (p.GetComponent<Drapeau>() != null) return false;
            string n = p.name;
            if (n.Contains("Tree") || n.Contains("Natures") || n.Contains("Bush") || n.Contains("Flower")) return true;
        }
        return false;
    }
}
