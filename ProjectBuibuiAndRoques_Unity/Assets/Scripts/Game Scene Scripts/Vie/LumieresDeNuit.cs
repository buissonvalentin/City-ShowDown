using System.Collections.Generic;
using UnityEngine;
using ProjectRoquesAndBuiBui;

/// <summary>
/// La nuit, des fenêtres s'allument au hasard sur les façades, et changent de temps en temps. Chaque bâtiment
/// reçoit quelques petits rectangles lumineux, posés sur ses murs : on les cherche en lançant des rayons vers
/// le bâtiment depuis ses quatre côtés, pour qu'ils collent à la façade quelle que soit sa forme.
/// </summary>
public class LumieresDeNuit : MonoBehaviour
{
    public static LumieresDeNuit Instance { get; private set; }

    const float DebutDeLaNuit = 0.72f, FinDeLaNuit = 0.97f;

    class Facade
    {
        public GameObject racine;
        public List<Renderer> fenetres = new List<Renderer>();
    }

    readonly Dictionary<AmenagementPrefab, Facade> facades = new Dictionary<AmenagementPrefab, Facade>();
    Material lumiere;
    Mesh carre;
    bool nuit;
    float prochainExamen, prochainClignement;
    System.Random hasard = new System.Random(11);

    public int FenetresAllumees { get; private set; }
    public static bool IlFaitNuit { get { return Ambiance.Heure >= DebutDeLaNuit && Ambiance.Heure <= FinDeLaNuit; } }

    void Awake()
    {
        Instance = this;
        lumiere = new Material(Shader.Find("Sprites/Default"));
        lumiere.color = new Color(1f, 0.86f, 0.48f, 1f);
        GameObject modele = GameObject.CreatePrimitive(PrimitiveType.Quad);
        carre = modele.GetComponent<MeshFilter>().sharedMesh;
        Destroy(modele);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("lumières de nuit", chrono);
    }

    void Actualiser()
    {
        bool maintenant = IlFaitNuit;
        if (maintenant != nuit)
        {
            nuit = maintenant;
            foreach (Facade f in facades.Values) Allumer(f, nuit);
            Compter();
        }
        if (!nuit) return;

        // Les bâtiments posés depuis le dernier passage reçoivent leurs fenêtres, quelques-uns à la fois.
        if (Time.unscaledTime >= prochainExamen)
        {
            prochainExamen = Time.unscaledTime + 0.4f;
            int faits = 0;
            foreach (AmenagementPrefab lien in FindObjectsOfType<AmenagementPrefab>())
            {
                if (lien == null || lien.Amenagement == null || lien.Amenagement is Route || facades.ContainsKey(lien)) continue;
                Facade f = Equiper(lien);
                facades[lien] = f;
                Allumer(f, true);
                if (++faits >= 6) break;
            }
            // Ceux qui ont été démolis emportent leurs lumières.
            List<AmenagementPrefab> partis = null;
            foreach (KeyValuePair<AmenagementPrefab, Facade> paire in facades)
                if (paire.Key == null) { if (partis == null) partis = new List<AmenagementPrefab>(); partis.Add(paire.Key); if (paire.Value.racine != null) Destroy(paire.Value.racine); }
            if (partis != null) foreach (AmenagementPrefab p in partis) facades.Remove(p);
            if (faits > 0) Compter();
        }

        // De temps en temps, une fenêtre s'éteint, une autre s'allume.
        if (Time.unscaledTime >= prochainClignement)
        {
            prochainClignement = Time.unscaledTime + 0.35f;
            foreach (Facade f in facades.Values)
            {
                if (f.fenetres.Count == 0 || hasard.Next(6) != 0) continue;
                Renderer r = f.fenetres[hasard.Next(f.fenetres.Count)];
                if (r != null) r.enabled = !r.enabled;
            }
            Compter();
        }
    }

    void Allumer(Facade f, bool oui)
    {
        foreach (Renderer r in f.fenetres)
            if (r != null) r.enabled = oui && hasard.Next(100) < 62;
    }

    void Compter()
    {
        int n = 0;
        foreach (Facade f in facades.Values)
            foreach (Renderer r in f.fenetres) if (r != null && r.enabled) n++;
        FenetresAllumees = n;
    }

    // Ce qui n'a pas d'intérieur n'a pas de fenêtres : le rocher d'escalade, les parcs, la forêt, les éoliennes, les panneaux solaires.
    static readonly HashSet<string> SansFenetres = new HashSet<string> { "Le Roques", "Le Buisson", "Petit parc", "Foret", "Parc Eolienne", "Ferme solaire" };

    Facade Equiper(AmenagementPrefab lien)
    {
        Facade f = new Facade();
        Bounds volume;
        if (SansFenetres.Contains(lien.Amenagement.Nom)) return f;
        if (!Placement.Volume(lien.gameObject, out volume) || volume.size.y < 4f) return f;
        f.racine = new GameObject("Fenetres");
        f.racine.transform.SetParent(lien.transform, true);
        f.racine.AddComponent<HorsVolume>();

        // Des collisions le temps de la mesure, pour les modèles qui n'en ont pas.
        List<Collider> murs = new List<Collider>();
        List<Collider> provisoires = new List<Collider>();
        foreach (MeshFilter filtre in lien.GetComponentsInChildren<MeshFilter>())
        {
            if (filtre.sharedMesh == null || filtre.GetComponent<HorsVolume>() != null || PiecesGroupees.EstUnGroupe(filtre)) continue;
            Collider c = filtre.GetComponent<Collider>();
            if (c == null)
            {
                if (!filtre.sharedMesh.isReadable) continue;
                MeshCollider ajoute = filtre.gameObject.AddComponent<MeshCollider>();
                ajoute.sharedMesh = filtre.sharedMesh;
                provisoires.Add(ajoute);
                c = ajoute;
            }
            murs.Add(c);
        }
        Physics.SyncTransforms();

        int voulues = Mathf.Clamp(Mathf.RoundToInt(volume.size.y * (volume.size.x + volume.size.z) / 28f), 4, 70);
        Vector3[] normales = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
        for (int essai = 0; essai < voulues * 6 && f.fenetres.Count < voulues; essai++)
        {
            Vector3 n = normales[hasard.Next(4)];
            Vector3 travers = Vector3.Cross(Vector3.up, n);
            float demiTravers = Mathf.Abs(Vector3.Dot(travers, volume.extents)) * 0.9f;
            float demiProfondeur = Mathf.Abs(Vector3.Dot(n, volume.extents));
            float y = volume.min.y + 2.2f + (float)hasard.NextDouble() * Mathf.Max(0.5f, volume.size.y - 4.5f);
            Vector3 depart = volume.center + n * (demiProfondeur + 3f) + travers * (((float)hasard.NextDouble() * 2f - 1f) * demiTravers);
            depart.y = y;
            Ray rayon = new Ray(depart, -n);
            RaycastHit plusProche = new RaycastHit();
            float distance = float.PositiveInfinity;
            foreach (Collider mur in murs)
            {
                RaycastHit touche;
                if (mur.Raycast(rayon, out touche, demiProfondeur * 2f + 3f) && touche.distance < distance) { distance = touche.distance; plusProche = touche; }
            }
            // Il faut un mur bien droit, face au rayon.
            if (float.IsPositiveInfinity(distance) || Vector3.Dot(plusProche.normal, n) < 0.9f) continue;

            GameObject go = new GameObject("Fenetre");
            go.layer = 2;
            go.AddComponent<HorsVolume>();
            go.transform.SetParent(f.racine.transform, true);
            go.transform.position = plusProche.point + n * 0.07f;
            go.transform.rotation = Quaternion.LookRotation(-n);
            go.transform.localScale = new Vector3(1.1f, 1.3f, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = carre;
            MeshRenderer rendu = go.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = lumiere;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            f.fenetres.Add(rendu);
        }
        foreach (Collider c in provisoires) Destroy(c);
        return f;
    }
}
