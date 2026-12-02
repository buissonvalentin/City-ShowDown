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
    readonly List<DalleAuSol> dallesTampon = new List<DalleAuSol>();
    MouseRayCast souris;
    static readonly Color RougeTampon = new Color(0.78f, 0.12f, 0.10f), BlancTampon = new Color(0.96f, 0.95f, 0.92f), VertTampon = new Color(0.25f, 0.62f, 0.30f);
    readonly List<DalleAuSol> dallesLogements = new List<DalleAuSol>();
    static readonly Color CouleurGene = new Color(0.86f, 0.20f, 0.15f, 0.42f);
    float prochainControle;

    void Update()
    {
        Ville ville = GameManager.VilleActive;
        if (ville == null) return;
        if (ville != villeMontree) Construire(ville);
        MontrerLesTampons(ville);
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
        dallesTampon.Clear();
        dallesLogements.Clear();
        racine = new GameObject("Relief").transform;
        racine.SetParent(transform.parent, false);
        if (!ville.Map.AUnRelief) return;

        ConstruireLaRiviere(ville);
        PlanterLesBois(ville);
    }

    /// <summary>
    /// La rivière de la simulation suit les cases, en escalier. On la dessine comme un ruban lissé qui passe
    /// par le milieu de ces cases, bordé d'une berge de sable : le tracé est le même, les angles en moins.
    /// Les cases réellement inondées restent celles de la simulation (l'aperçu de pose fait foi).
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
            }
            if (debut < 0) return;
            milieux.Add((debut + fin + 1) * c / 2f);
        }
        // Lissage : moyenne pondérée avec les deux rangées voisines de chaque côté.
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
            lisses.Add(somme / total);
        }

        Ruban("Berge", lisses, c * 1.55f, 0.025f, new Color(0.70f, 0.64f, 0.46f), 0f);
        Ruban("Riviere", lisses, c * 1.05f, 0.035f, CouleurEau, 0.35f);
    }

    /// <summary>Ruban plat qui suit une ligne de milieux, une section par rangée de la carte.</summary>
    void Ruban(string nom, List<float> milieux, float demiLargeur, float hauteur, Color couleur, float brillance)
    {
        float c = Placement.TailleCase;
        List<Vector3> sommets = new List<Vector3>();
        List<int> triangles = new List<int>();
        // Une section au bord de chaque rangée ; la première et la dernière débordent un peu de la carte.
        for (int y = 0; y <= milieux.Count; y++)
        {
            float milieu = y == 0 ? milieux[0] : y == milieux.Count ? milieux[milieux.Count - 1] : (milieux[y - 1] + milieux[y]) / 2f;
            float z = y * c + (y == 0 ? -c : y == milieux.Count ? c : 0f);
            sommets.Add(new Vector3(milieu - demiLargeur, 0f, z));
            sommets.Add(new Vector3(milieu + demiLargeur, 0f, z));
            if (y == 0) continue;
            int i = sommets.Count - 4;
            triangles.AddRange(new[] { i, i + 2, i + 3, i, i + 3, i + 1 });
        }
        Mesh maillage = new Mesh();
        maillage.name = nom;
        maillage.SetVertices(sommets);
        maillage.SetTriangles(triangles, 0);
        maillage.RecalculateNormals();

        GameObject go = new GameObject(nom);
        go.layer = 2;
        go.transform.SetParent(racine, false);
        go.transform.position = new Vector3(0f, hauteur, 0f);
        go.AddComponent<MeshFilter>().sharedMesh = maillage;
        MeshRenderer rendu = go.AddComponent<MeshRenderer>();
        Material materiau = new Material(Shader.Find("Standard"));
        materiau.color = couleur;
        materiau.SetFloat("_Glossiness", brillance);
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
