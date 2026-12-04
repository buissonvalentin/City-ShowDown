using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Les arbres du décor qui entoure la carte ont été semés à la main en 2019, souvent un peu au-dessus du sol ou
/// du flanc de colline qu'ils devaient toucher. Au lancement, chacun est reposé sur ce qu'il a sous lui.
/// </summary>
public class DecorAuSol : MonoBehaviour
{
    /// <summary>Nombre d'arbres reposés au dernier lancement (pour les rapports automatiques).</summary>
    public static int Reposes { get; private set; }

    void Start()
    {
        Transform decor = transform.parent != null ? transform.parent.Find("Alentour") : null;
        if (decor == null) return;

        List<Transform> arbres = new List<Transform>();
        List<Collider> sols = new List<Collider>();
        List<Collider> provisoires = new List<Collider>();
        foreach (MeshFilter filtre in decor.GetComponentsInChildren<MeshFilter>())
        {
            if (filtre.sharedMesh == null || EstUnArbre(filtre.transform)) continue;
            Renderer rendu = filtre.GetComponent<Renderer>();
            // Le sol, les collines, les falaises : ce qui est assez grand pour porter des arbres.
            if (rendu == null || Mathf.Max(rendu.bounds.size.x, rendu.bounds.size.z) < 60f) continue;
            Collider existant = filtre.GetComponent<Collider>();
            if (existant == null)
            {
                // Un maillage non lisible (l'eau, les routes du décor) ne peut pas servir de collision : Unity le signale par une erreur.
                if (!filtre.sharedMesh.isReadable) continue;
                MeshCollider ajoute = filtre.gameObject.AddComponent<MeshCollider>();
                ajoute.sharedMesh = filtre.sharedMesh;
                existant = ajoute;
                provisoires.Add(ajoute);
            }
            sols.Add(existant);
        }
        foreach (Transform t in decor.GetComponentsInChildren<Transform>())
            if (t.name.StartsWith("SPW_Natures_Tree") || t.name.StartsWith("SPW_Farm_Crop_Apple Tree") || t.name.StartsWith("SPW_Farm_Crop_Orange Tree")) arbres.Add(t);

        Physics.SyncTransforms();
        int reposes = 0;
        foreach (Transform arbre in arbres)
        {
            Vector3 p = arbre.position;
            Ray rayon = new Ray(new Vector3(p.x, 600f, p.z), Vector3.down);
            float haut = float.NegativeInfinity;
            foreach (Collider sol in sols)
            {
                RaycastHit touche;
                if (sol.Raycast(rayon, out touche, 1200f)) haut = Mathf.Max(haut, touche.point.y);
            }
            if (float.IsNegativeInfinity(haut) || Mathf.Abs(p.y - haut) < 0.15f) continue;
            arbre.position = new Vector3(p.x, haut, p.z);
            reposes++;
        }
        foreach (Collider c in provisoires) Destroy(c);
        Reposes = reposes;
        Debug.Log("Décor : " + reposes + " arbres reposés au sol sur " + arbres.Count + ".");
    }

    static bool EstUnArbre(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
            if (p.name.Contains("Tree")) return true;
        return false;
    }
}
