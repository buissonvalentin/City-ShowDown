using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Habille un bâtiment posé sur la carte : une parcelle au sol, de la couleur de sa famille
/// (logements, industrie, culture...), et de la fumée pour les usines et les centrales en activité.
/// </summary>
public static class Habillage
{
    public const float HauteurParcelle = 0.06f;

    static readonly Dictionary<string, Material> materiaux = new Dictionary<string, Material>();
    static Material materiauFumee;

    /// <summary>Couleur de la parcelle selon la famille du bâtiment.</summary>
    public static Color CouleurParcelle(Amenagement a)
    {
        if (a is Logement) return new Color(0.66f, 0.65f, 0.61f);                                   // trottoir
        if (a is FermeSolaire) return new Color(0.50f, 0.64f, 0.38f);                               // prairie fauchée
        if (a is Hotel) return new Color(0.72f, 0.68f, 0.60f);                                      // terrasse
        if (a is MarcheCouvert || a is Mediatheque) return new Color(0.70f, 0.66f, 0.60f);          // place pavée
        if (a is Hopital || a is Banque) return new Color(0.74f, 0.73f, 0.70f);                     // parvis clair
        if (a is GareRoutiere) return new Color(0.42f, 0.43f, 0.47f);                               // gare : bitume
        if (a is StationEpuration) return new Color(0.56f, 0.57f, 0.58f);
        if (a is Primaire) return new Color(0.55f, 0.66f, 0.36f);                                   // herbe de prairie
        if (a is Usine || a is CompagnieElectricite || a is CompagnieEau) return new Color(0.50f, 0.52f, 0.56f);  // bitume
        if (a is CompagnieTransport) return new Color(0.44f, 0.46f, 0.50f);
        if (a is Commercant || a is Bureau) return new Color(0.60f, 0.62f, 0.67f);                  // dalle grise
        if (a is Culture) return new Color(0.74f, 0.66f, 0.54f);                                    // pierre chaude
        if (a is Tourisme) return new Color(0.50f, 0.68f, 0.40f);                                   // pelouse
        if (a is BatimentAdministratif) return new Color(0.76f, 0.74f, 0.70f);                      // pierre blanche
        if (a is Caserne) return new Color(0.56f, 0.57f, 0.60f);                                    // cour bitumée
        return new Color(0.7f, 0.7f, 0.7f);
    }

    static Material MateriauParcelle(Color couleur)
    {
        string cle = ColorUtility.ToHtmlStringRGB(couleur);
        Material m;
        if (materiaux.TryGetValue(cle, out m) && m != null) return m;
        m = new Material(Shader.Find("Standard"));
        m.name = "Parcelle " + cle;
        m.color = couleur;
        m.SetFloat("_Glossiness", 0f);
        m.SetFloat("_Metallic", 0f);
        materiaux[cle] = m;
        return m;
    }

    /// <summary>Ajoute la parcelle et, s'il y a lieu, la fumée. Sans effet sur une route ou un bâtiment déjà habillé.</summary>
    public static void Installer(GameObject modele, Amenagement a)
    {
        if (modele == null || a == null || a is Route) return;
        if (modele.transform.Find("Parcelle") != null) return;

        // Les pièces d'eau (douves du château, bassins) reçoivent un matériau bleu créé ici. Dans le jeu compilé,
        // le matériau « Eau » du projet s'affiche vert vif quelle que soit sa couleur ; la cause n'est pas identifiée.
        foreach (Renderer r in modele.GetComponentsInChildren<Renderer>(true))
            if (r.sharedMaterial != null && r.sharedMaterial.name == "Eau") r.sharedMaterial = MateriauParcelle(new Color(0.27f, 0.52f, 0.72f));

        PiecesGroupees.Preparer(modele);

        GameObject parcelle = new GameObject("Parcelle");
        parcelle.layer = 2;
        parcelle.AddComponent<HorsVolume>();
        parcelle.AddComponent<MeshFilter>().sharedMesh = Placement.MaillageDalle;
        MeshRenderer rendu = parcelle.AddComponent<MeshRenderer>();
        rendu.sharedMaterial = MateriauParcelle(CouleurParcelle(a));
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        parcelle.transform.SetParent(modele.transform, true);
        Vector3 centre = Placement.CentreEmprise(a, HauteurParcelle);
        parcelle.transform.position = centre;
        parcelle.transform.rotation = Quaternion.identity;
        float cote = a.Taille * Placement.TailleCase - 0.5f;
        Vector3 echelleParent = modele.transform.lossyScale;
        parcelle.transform.localScale = new Vector3(cote / Mathf.Max(0.001f, echelleParent.x), 1f, cote / Mathf.Max(0.001f, echelleParent.z));

        // La mairie porte le drapeau tricolore.
        if (a is BatimentAdministratif) modele.AddComponent<Drapeau>().Hisser(a);

        if (a is Usine || (a is CompagnieElectricite && a.Nom.StartsWith("Centrale")))
            modele.AddComponent<Fumee>().Preparer(a);
    }

    public static Material MateriauFumee
    {
        get
        {
            if (materiauFumee != null) return materiauFumee;
            // Petite texture ronde aux bords fondus.
            const int taille = 64;
            Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[taille * taille];
            for (int y = 0; y < taille; y++)
                for (int x = 0; x < taille; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(taille / 2f, taille / 2f)) / (taille / 2f);
                    float alpha = Mathf.Clamp01(1f - d);
                    pixels[y * taille + x] = new Color(1f, 1f, 1f, alpha * alpha);
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            materiauFumee = new Material(Shader.Find("Sprites/Default"));
            materiauFumee.name = "Fumee";
            materiauFumee.mainTexture = tex;
            return materiauFumee;
        }
    }
}

/// <summary>Fumée d'une usine ou d'une centrale : elle sort du point le plus haut du bâtiment, tant qu'il est relié et que le jeu tourne.</summary>
public class Fumee : MonoBehaviour
{
    Amenagement amenagement;
    ParticleSystem particules;

    public void Preparer(Amenagement a)
    {
        amenagement = a;
    }

    void Start()
    {
        // Le bâtiment sort de terre pendant une seconde : on attend qu'il ait sa taille pour trouver son sommet.
        Invoke("Installer", 1.2f);
    }

    void Installer()
    {
        // La cheminée est supposée être la pièce qui monte le plus haut.
        Renderer plusHaut = null;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer || r.GetComponent<HorsVolume>() != null || PiecesGroupees.EstUnGroupe(r)) continue;
            if (plusHaut == null || r.bounds.max.y > plusHaut.bounds.max.y) plusHaut = r;
        }
        if (plusHaut == null) return;

        GameObject go = new GameObject("Fumee");
        go.transform.SetParent(transform, true);
        go.transform.position = new Vector3(plusHaut.bounds.center.x, plusHaut.bounds.max.y, plusHaut.bounds.center.z);
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        particules = go.AddComponent<ParticleSystem>();
        particules.Stop();

        ParticleSystem.MainModule main = particules.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4f);
        main.startColor = new Color(0.92f, 0.92f, 0.95f, 0.55f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;

        ParticleSystem.EmissionModule emission = particules.emission;
        emission.rateOverTime = 5f;

        ParticleSystem.ShapeModule forme = particules.shape;
        forme.shapeType = ParticleSystemShapeType.Cone;
        forme.angle = 8f;
        forme.radius = 0.6f;

        ParticleSystem.SizeOverLifetimeModule grossit = particules.sizeOverLifetime;
        grossit.enabled = true;
        grossit.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));

        ParticleSystem.ColorOverLifetimeModule fondu = particules.colorOverLifetime;
        fondu.enabled = true;
        Gradient degrade = new Gradient();
        degrade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
        fondu.color = degrade;

        // Un léger vent pousse la fumée.
        ParticleSystem.ForceOverLifetimeModule vent = particules.forceOverLifetime;
        vent.enabled = true;
        vent.space = ParticleSystemSimulationSpace.World;
        vent.x = 0.8f;
        vent.z = 0.5f;

        ParticleSystemRenderer rendu = go.GetComponent<ParticleSystemRenderer>();
        rendu.sharedMaterial = Habillage.MateriauFumee;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        if (particules == null || amenagement == null) return;
        Ville ville = GameManager.VilleActive;
        bool active = ville != null && !ville.JeuEnPause && amenagement.EstConnecte && ville.Population > 0;
        if (active && !particules.isEmitting) particules.Play();
        else if (!active && particules.isEmitting) particules.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}
