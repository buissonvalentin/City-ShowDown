using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Donne corps au relief de la simulation : la rivière (une nappe d'eau au ras du sol) et les bois
/// (un arbre par case de forêt). Un arbre disparaît dès que sa case est construite. Tout est refait
/// quand la ville change (nouvelle partie, sauvegarde chargée).
/// Les routes saturées sont aussi signalées ici, par une dalle rouge.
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
    readonly List<DalleAuSol> dallesLogements = new List<DalleAuSol>();
    static readonly Color CouleurGene = new Color(0.86f, 0.20f, 0.15f, 0.42f);
    float prochainControle;

    void Update()
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null) return;
        if (ville != villeMontree) Construire(ville);
        if (Time.unscaledTime < prochainControle) return;
        prochainControle = Time.unscaledTime + 0.5f;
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
        dallesLogements.Clear();
        racine = new GameObject("Relief").transform;
        racine.SetParent(transform.parent, false);
        if (!ville.Map.AUnRelief) return;

        ConstruireLaRiviere(ville);
        PlanterLesBois(ville);
    }

    void ConstruireLaRiviere(Ville ville)
    {
        List<Vector3> sommets = new List<Vector3>();
        List<int> triangles = new List<int>();
        int taille = ville.Map.Taille;
        float c = Placement.TailleCase;
        for (int y = 0; y < taille; y++)
            for (int x = 0; x < taille; x++)
            {
                if (ville.Map.NatureEn(x, y) != Nature.Eau) continue;
                int i = sommets.Count;
                sommets.Add(new Vector3(x * c, 0f, y * c));
                sommets.Add(new Vector3(x * c, 0f, (y + 1) * c));
                sommets.Add(new Vector3((x + 1) * c, 0f, (y + 1) * c));
                sommets.Add(new Vector3((x + 1) * c, 0f, y * c));
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
        if (sommets.Count == 0) return;

        Mesh maillage = new Mesh();
        maillage.name = "Riviere";
        maillage.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        maillage.SetVertices(sommets);
        maillage.SetTriangles(triangles, 0);
        maillage.RecalculateNormals();

        GameObject eau = new GameObject("Riviere");
        eau.layer = 2;
        eau.transform.SetParent(racine, false);
        eau.transform.position = new Vector3(0f, 0.03f, 0f);
        eau.AddComponent<MeshFilter>().sharedMesh = maillage;
        MeshRenderer rendu = eau.AddComponent<MeshRenderer>();
        Material materiau = new Material(Shader.Find("Standard"));
        materiau.color = CouleurEau;
        materiau.SetFloat("_Glossiness", 0.35f);
        rendu.sharedMaterial = materiau;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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

    /// <summary>Dalle orange sur les cases de route chargées à plus de 80 %, rouge sur les cases saturées.</summary>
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
            dalle.Couvrir(r.PosX, r.PosY, 1, 0.26f, 1.5f);
            dalle.Couleur(saturation > 1f ? CouleurBouchon : CouleurCharge);
        }
        for (int i = utilisees; i < dallesTrafic.Count; i++) dallesTrafic[i].gameObject.SetActive(false);
    }
}
