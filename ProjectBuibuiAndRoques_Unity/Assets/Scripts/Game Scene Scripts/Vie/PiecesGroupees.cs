using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Regroupe les pièces fixes d'un bâtiment posé. Un modèle compte une dizaine de pièces (murs, toit, cheminée,
/// clôture… jusqu'à près de deux cents pour une ferme) et la carte graphique les recevait une par une : dans une
/// grande ville, ce sont elles qui faisaient chuter la fluidité. Quelques secondes après la pose, les pièces qui
/// partagent une matière sont fondues en un seul maillage et les pièces d'origine cessent d'être affichées.
/// Elles restent en place : leurs volumes de collision servent toujours au clic et à la pose des fenêtres.
/// Deux bâtiments du même modèle partagent les mêmes maillages fondus.
/// Ne sont pas touchées : les pièces animées (pales d'éolienne), celles ajoutées après la pose (parcelle, drapeau,
/// fenêtres, fumée), les pièces en miroir et celles dont le maillage n'est pas lisible ; ni celles qu'un autre
/// système déplace et qu'il a réservées (les cars garés d'un dépôt, les bras de ses barrières).
/// </summary>
public class PiecesGroupees : MonoBehaviour
{
    public const string NomDuGroupe = "PiecesGroupees";
    const float Delai = 3f;

    /// <summary>Faux pour comparer la fluidité avec et sans regroupement (essais lancés avec « -sansgroupes »).</summary>
    public static bool Actif = true;

    class Partage
    {
        public Mesh[] maillages;
        public int usagers;
    }

    static readonly Dictionary<ulong, Partage> partages = new Dictionary<ulong, Partage>();
    static readonly HashSet<Transform> reservees = new HashSet<Transform>();

    List<MeshRenderer> candidates;      // les pièces d'origine du modèle, gardées pour pouvoir regrouper de nouveau
    List<MeshRenderer> masquees;        // celles que le regroupement a cessé d'afficher
    Transform groupe;
    bool fait;
    Partage partage;
    ulong signature;

    /// <summary>Nombre de pièces d'origine que ce bâtiment n'affiche plus, et nombre de maillages qui les remplacent.</summary>
    public int Masquees { get; private set; }
    public int Lots { get; private set; }

    /// <summary>À appeler à la pose, avant d'ajouter quoi que ce soit au modèle : seules ses pièces d'origine sont retenues.</summary>
    public static void Preparer(GameObject modele)
    {
        if (!Actif || modele == null || modele.GetComponent<PiecesGroupees>() != null) return;
        PiecesGroupees p = modele.AddComponent<PiecesGroupees>();
        p.candidates = new List<MeshRenderer>(modele.GetComponentsInChildren<MeshRenderer>());
    }

    /// <summary>
    /// Réserve une pièce qu'un autre système déplace (un car garé qui part en tournée, le bras d'une barrière) :
    /// elle ne sera pas fondue. Si son bâtiment était déjà regroupé, il est défait puis regroupé sans elle.
    /// </summary>
    public static void Reserver(Transform piece)
    {
        if (piece == null) return;
        reservees.RemoveWhere(t => t == null);
        if (!reservees.Add(piece)) return;
        PiecesGroupees p = piece.GetComponentInParent<PiecesGroupees>();
        if (p != null && p.partage != null) p.Defaire();
    }

    /// <summary>Vrai pour un maillage fondu (et non une pièce d'origine du modèle).</summary>
    public static bool EstUnGroupe(Component c)
    {
        return c != null && c.transform.parent != null && c.transform.parent.name == NomDuGroupe;
    }

    /// <summary>Pour les rapports d'essai : combien de bâtiments regroupés, de pièces masquées et de maillages créés.</summary>
    public static string Bilan()
    {
        int batiments = 0, masquees = 0, lots = 0, attente = 0;
        foreach (PiecesGroupees p in FindObjectsOfType<PiecesGroupees>())
        {
            if (p.partage == null) { if (!p.fait) attente++; continue; }
            batiments++;
            masquees += p.Masquees;
            lots += p.Lots;
        }
        return batiments + " bâtiments regroupés (" + masquees + " pièces fondues en " + lots + " maillages, " + partages.Count
            + " jeux de maillages partagés)" + (attente > 0 ? ", " + attente + " en attente" : "") + (Actif ? "" : " — regroupement coupé");
    }

    void Start()
    {
        Invoke("Grouper", Delai);
    }

    static void Hacher(ref ulong h, int v)
    {
        unchecked
        {
            h ^= (uint)v;
            h *= 1099511628211UL;
        }
    }

    /// <summary>
    /// Une pièce est fixe si rien, entre elle et la racine du modèle, ne peut la faire bouger ou changer ; si
    /// personne ne l'a réservée ; et si elle est toujours dans le modèle (un car parti en tournée n'y est plus).
    /// </summary>
    bool Fixe(Transform piece)
    {
        for (Transform n = piece; n != transform; n = n.parent)
        {
            if (n == null) return false;
            if (reservees.Contains(n) || n.GetComponent<Behaviour>() != null || n.GetComponent<ParticleSystem>() != null || n.GetComponent<Rigidbody>() != null) return false;
        }
        return true;
    }

    void Grouper()
    {
        if (partage != null || fait || candidates == null) return;
        if (!Actif) { fait = true; return; }
        // Pas pendant que le bâtiment sort de terre, ni sous une couleur provisoire (survol de la démolition, déplacement).
        bool attendre = AmenagementSpawner.EnChantier(transform);
        for (int i = 0; i < candidates.Count && !attendre; i++)
            if (candidates[i] != null && MateriauxProvisoires.EnCours(candidates[i])) attendre = true;
        if (attendre) { Invoke("Grouper", 1f); return; }

        Matrix4x4 versRacine = transform.worldToLocalMatrix;
        var lots = new Dictionary<(Material, ShadowCastingMode, bool, int), List<CombineInstance>>();
        var ordre = new List<(Material, ShadowCastingMode, bool, int)>();
        List<MeshRenderer> retenues = new List<MeshRenderer>();
        ulong h = 14695981039346656037UL;
        foreach (MeshRenderer r in candidates)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.HasPropertyBlock() || !Fixe(r.transform)) continue;
            MeshFilter f = r.GetComponent<MeshFilter>();
            Mesh m = f != null ? f.sharedMesh : null;
            if (m == null || !m.isReadable || m.vertexCount == 0) continue;
            Material[] matieres = r.sharedMaterials;
            if (matieres.Length != m.subMeshCount) continue;
            bool complet = true;
            foreach (Material matiere in matieres) if (matiere == null) complet = false;
            if (!complet) continue;
            Matrix4x4 matrice = versRacine * r.transform.localToWorldMatrix;
            // Une pièce en miroir, une fois fondue, montrerait l'envers de ses faces : elle reste telle quelle.
            if (matrice.determinant <= 0f) continue;

            for (int s = 0; s < matieres.Length; s++)
            {
                var cle = (matieres[s], r.shadowCastingMode, r.receiveShadows, r.gameObject.layer);
                List<CombineInstance> lot;
                if (!lots.TryGetValue(cle, out lot))
                {
                    lot = new List<CombineInstance>();
                    lots[cle] = lot;
                    ordre.Add(cle);
                }
                lot.Add(new CombineInstance { mesh = m, subMeshIndex = s, transform = matrice });
                Hacher(ref h, m.GetHashCode());
                Hacher(ref h, s);
                Hacher(ref h, matieres[s].GetHashCode());
                Hacher(ref h, (int)r.shadowCastingMode * 64 + (r.receiveShadows ? 32 : 0) + r.gameObject.layer);
            }
            for (int ligne = 0; ligne < 3; ligne++)
                for (int colonne = 0; colonne < 4; colonne++)
                    Hacher(ref h, Mathf.RoundToInt(matrice[ligne, colonne] * 1000f));
            retenues.Add(r);
        }
        fait = true;
        // Rien à gagner si le regroupement ne retire pas au moins deux pièces de l'affichage.
        if (retenues.Count - ordre.Count < 2) return;

        Partage p;
        if (!partages.TryGetValue(h, out p))
        {
            p = new Partage { maillages = new Mesh[ordre.Count] };
            for (int i = 0; i < ordre.Count; i++)
            {
                List<CombineInstance> lot = lots[ordre[i]];
                long sommets = 0;
                foreach (CombineInstance c in lot) sommets += c.mesh.vertexCount;
                Mesh fondu = new Mesh();
                fondu.name = NomDuGroupe;
                if (sommets > 65000) fondu.indexFormat = IndexFormat.UInt32;
                fondu.CombineMeshes(lot.ToArray(), true, true);
                fondu.RecalculateBounds();
                p.maillages[i] = fondu;
            }
            partages[h] = p;
        }
        p.usagers++;
        partage = p;
        signature = h;

        groupe = new GameObject(NomDuGroupe).transform;
        groupe.gameObject.layer = gameObject.layer;
        groupe.SetParent(transform, false);
        for (int i = 0; i < ordre.Count; i++)
        {
            GameObject go = new GameObject("Lot" + i);
            go.layer = ordre[i].Item4;
            go.transform.SetParent(groupe, false);
            go.AddComponent<MeshFilter>().sharedMesh = p.maillages[i];
            MeshRenderer rendu = go.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = ordre[i].Item1;
            rendu.shadowCastingMode = ordre[i].Item2;
            rendu.receiveShadows = ordre[i].Item3;
        }
        foreach (MeshRenderer r in retenues) r.enabled = false;
        masquees = retenues;
        Masquees = retenues.Count;
        Lots = ordre.Count;
    }

    /// <summary>Rend ses pièces d'origine au bâtiment, puis le regroupe de nouveau un instant plus tard.</summary>
    void Defaire()
    {
        if (partage == null) return;
        if (masquees != null) foreach (MeshRenderer r in masquees) if (r != null) r.enabled = true;
        masquees = null;
        if (groupe != null) Destroy(groupe.gameObject);
        groupe = null;
        Liberer();
        Masquees = 0;
        Lots = 0;
        fait = false;
        CancelInvoke("Grouper");
        Invoke("Grouper", 1f);
    }

    void Liberer()
    {
        if (partage == null) return;
        partage.usagers--;
        if (partage.usagers <= 0)
        {
            foreach (Mesh m in partage.maillages) if (m != null) Destroy(m);
            partages.Remove(signature);
        }
        partage = null;
    }

    void OnDestroy()
    {
        Liberer();
    }
}
