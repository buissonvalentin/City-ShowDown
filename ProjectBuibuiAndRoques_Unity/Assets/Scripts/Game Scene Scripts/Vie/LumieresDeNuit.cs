using System.Collections.Generic;
using UnityEngine;
using ProjectRoquesAndBuiBui;

/// <summary>
/// La nuit, les fenêtres des bâtiments s'allument : les vraies, celles que le modèle dessine. Elles ont été
/// relevées une fois pour toutes (<see cref="FenetresDeNuit"/>, outil « Relever les fenêtres ») : un maillage
/// recouvre chaque vitre, et la matière « FenetreDeNuit » en éclaire une partie, qui change de temps en temps.
/// Un bâtiment sans fenêtre relevée (un parc, un rocher, une éolienne) reste dans le noir.
/// </summary>
public class LumieresDeNuit : MonoBehaviour
{
    public static LumieresDeNuit Instance { get; private set; }

    const float DebutDeLaNuit = 0.72f, FinDeLaNuit = 0.97f;
    /// <summary>Part des fenêtres allumées à un instant donné (la même que dans la matière).</summary>
    const float PartAllumee = 0.55f;

    class Facade
    {
        public GameObject racine;
        public Renderer rendu;
        public int fenetres;
    }

    readonly Dictionary<AmenagementPrefab, Facade> facades = new Dictionary<AmenagementPrefab, Facade>();
    readonly Dictionary<string, FenetresDeNuit> releves = new Dictionary<string, FenetresDeNuit>();
    readonly Dictionary<Texture, Material> matieres = new Dictionary<Texture, Material>();
    Shader lumiere;
    MaterialPropertyBlock reglage;
    bool nuit;
    float prochainExamen;
    System.Random hasard = new System.Random(11);

    public int FenetresAllumees { get; private set; }
    public static bool IlFaitNuit { get { return Ambiance.Heure >= DebutDeLaNuit && Ambiance.Heure <= FinDeLaNuit; } }

    void Awake()
    {
        Instance = this;
        lumiere = Resources.Load<Shader>("FenetreDeNuit");
        if (lumiere == null) Debug.LogWarning("Lumières de nuit : matière FenetreDeNuit introuvable, les fenêtres resteront éteintes.");
        reglage = new MaterialPropertyBlock();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        foreach (Material m in matieres.Values) if (m != null) Destroy(m);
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
            foreach (Facade f in facades.Values) if (f.rendu != null) f.rendu.enabled = nuit;
            Compter();
        }
        if (!nuit || Time.unscaledTime < prochainExamen) return;

        // Les bâtiments posés depuis le dernier passage reçoivent leurs fenêtres, quelques-uns à la fois.
        prochainExamen = Time.unscaledTime + 0.4f;
        int faits = 0;
        foreach (AmenagementPrefab lien in FindObjectsOfType<AmenagementPrefab>())
        {
            if (lien == null || lien.Amenagement == null || lien.Amenagement is Route || facades.ContainsKey(lien)) continue;
            facades[lien] = Equiper(lien);
            if (++faits >= 12) break;
        }
        // Ceux qui ont été démolis emportent leurs lumières.
        List<AmenagementPrefab> partis = null;
        foreach (KeyValuePair<AmenagementPrefab, Facade> paire in facades)
            if (paire.Key == null) { if (partis == null) partis = new List<AmenagementPrefab>(); partis.Add(paire.Key); if (paire.Value.racine != null) Destroy(paire.Value.racine); }
        if (partis != null) foreach (AmenagementPrefab p in partis) facades.Remove(p);
        if (faits > 0 || partis != null) Compter();
    }

    void Compter()
    {
        int n = 0;
        if (nuit) foreach (Facade f in facades.Values) n += f.fenetres;
        FenetresAllumees = Mathf.RoundToInt(n * PartAllumee);
    }

    FenetresDeNuit Releve(string nom)
    {
        FenetresDeNuit f;
        if (releves.TryGetValue(nom, out f)) return f;
        f = Resources.Load<FenetresDeNuit>("Fenetres/" + FenetresDeNuit.Cle(nom));
        releves[nom] = f;
        return f;
    }

    Material Matiere(Texture texture)
    {
        Texture cle = texture != null ? texture : Texture2D.whiteTexture;
        Material m;
        if (matieres.TryGetValue(cle, out m)) return m;
        m = new Material(lumiere) { name = "FenetreDeNuit", mainTexture = cle };
        matieres[cle] = m;
        return m;
    }

    Facade Equiper(AmenagementPrefab lien)
    {
        Facade f = new Facade();
        FenetresDeNuit releve = lumiere != null ? Releve(lien.Amenagement.Nom) : null;
        if (releve == null || releve.maillage == null) return f;
        f.racine = new GameObject("Fenetres");
        f.racine.layer = 2;
        // Le relevé est fait dans le repère du modèle : posé tel quel sous lui, il suit sa place, son orientation, son échelle.
        f.racine.transform.SetParent(lien.transform, false);
        f.racine.AddComponent<HorsVolume>();
        f.racine.AddComponent<MeshFilter>().sharedMesh = releve.maillage;
        MeshRenderer rendu = f.racine.AddComponent<MeshRenderer>();
        Material[] liste = new Material[releve.maillage.subMeshCount];
        for (int i = 0; i < liste.Length; i++) liste[i] = Matiere(releve.textures != null && i < releve.textures.Length ? releve.textures[i] : null);
        rendu.sharedMaterials = liste;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rendu.receiveShadows = false;
        rendu.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        // Deux immeubles du même modèle n'allument pas les mêmes fenêtres.
        reglage.SetFloat("_Decalage", hasard.Next(1, 5000));
        rendu.SetPropertyBlock(reglage);
        rendu.enabled = nuit;
        f.rendu = rendu;
        f.fenetres = releve.fenetres;
        return f;
    }
}
