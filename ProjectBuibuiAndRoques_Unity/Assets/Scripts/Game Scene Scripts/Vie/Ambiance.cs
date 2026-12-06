using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Ambiance de la partie : course du soleil (journée, fin d'après-midi dorée, crépuscule bleuté, sans jamais
/// faire nuit noire), portée des ombres, et fond sonore discret (vent, rumeur de la ville qui grandit
/// avec la population). Le fond sonore est synthétisé : le projet ne contient pas d'enregistrement d'ambiance.
/// </summary>
public class Ambiance : MonoBehaviour
{
    /// <summary>Durée d'une journée complète, en secondes de jeu.</summary>
    public const float DureeJournee = 360f;

    Light soleil;
    float heure = 0.18f;   // 0 = lever, 0.5 = fin d'après-midi, 0.8 = crépuscule

    /// <summary>Heure de la journée, de 0 (lever du soleil) à 1 : les habitants règlent leur journée dessus.</summary>
    public static float Heure { get; private set; }
    static float heureImposee = -1f;

    /// <summary>Saute à une heure donnée (captures automatiques).</summary>
    public static void AllerA(float h)
    {
        heureImposee = Mathf.Repeat(h, 1f);
    }
    AudioSource source;
    Manager manager;

    // Synthèse du fond sonore (exécutée sur le fil audio)
    System.Random hasard = new System.Random(7);
    float ventBas, ventLent, rumeurBas, phaseVent;
    volatile float niveauVille;
    volatile float volume;
    int frequence = 44100;

    static readonly Gradient CouleurSoleil = Degrade(
        new Color(1f, 0.84f, 0.66f), 0f,
        new Color(1f, 0.96f, 0.87f), 0.15f,
        new Color(1f, 0.96f, 0.87f), 0.55f,
        new Color(1f, 0.74f, 0.50f), 0.72f,
        new Color(0.70f, 0.68f, 0.86f), 0.86f,
        new Color(1f, 0.84f, 0.66f), 1f);

    static Gradient Degrade(params object[] etapes)
    {
        GradientColorKey[] cles = new GradientColorKey[etapes.Length / 2];
        for (int i = 0; i < cles.Length; i++) cles[i] = new GradientColorKey((Color)etapes[i * 2], (float)etapes[i * 2 + 1]);
        Gradient g = new Gradient();
        g.SetKeys(cles, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

    void Start()
    {
        manager = FindObjectOfType<Manager>();
        foreach (Light l in transform.parent.GetComponentsInChildren<Light>())
            if (l.type == LightType.Directional) soleil = l;
        if (soleil != null) RenderSettings.sun = soleil;

        // Ombres : la meilleure définition disponible ; leur portée suit ensuite l'altitude de la caméra (voir Update).
        QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        QualitySettings.shadowProjection = ShadowProjection.StableFit;
        if (QualitySettings.shadowCascades < 4) QualitySettings.shadowCascades = 4;
        HabillerLeSol();
        // La caméra ne descend jamais sous une dizaine de mètres : reculer son plan proche améliore nettement
        // la précision de profondeur au loin, et donc le scintillement des surfaces proches du sol.
        if (Camera.main != null && Camera.main.nearClipPlane < 2f) Camera.main.nearClipPlane = 2f;
        if (Camera.main != null && Camera.main.GetComponent<Etalonnage>() == null) Camera.main.gameObject.AddComponent<Etalonnage>();

        frequence = AudioSettings.outputSampleRate;
        source = gameObject.AddComponent<AudioSource>();
        source.loop = true;
        source.spatialBlend = 0f;
        source.clip = AudioClip.Create("Silence", frequence, 1, frequence, false);
        source.Play();
        AppliquerLumiere();
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("ambiance", chrono);
    }

    void Actualiser()
    {
        Ville ville = GameManager.VilleActive;
        if (ville != null && !ville.JeuEnPause) heure = Mathf.Repeat(heure + Time.deltaTime / DureeJournee, 1f);
        if (heureImposee >= 0f) { heure = heureImposee; heureImposee = -1f; }
        Heure = heure;
        AppliquerLumiere();

        // Vue rapprochée : ombres courtes et nettes. Vue d'ensemble : ombres lointaines, plus floues.
        if (Camera.main != null)
            QualitySettings.shadowDistance = Mathf.Clamp(Camera.main.transform.position.y * 3.2f, 140f, 700f);

        niveauVille = ville != null ? Mathf.Clamp01(ville.Population / 4000f) : 0f;
        volume = manager != null ? manager.Settings.noiseVolume / 100f : 0.5f;
    }

    /// <summary>
    /// Donne au terrain, vert uni à l'origine, de légères nuances et un quadrillage discret aux dimensions
    /// des cases : la carte paraît moins plate et les emplacements se lisent mieux.
    /// </summary>
    void HabillerLeSol()
    {
        Transform terrain = transform.parent.Find("Terrain");
        MeshRenderer rendu = terrain != null ? terrain.GetComponent<MeshRenderer>() : null;
        if (rendu == null) return;

        const int taille = 256;        // une tuile couvre 4 cases de côté
        const int casesParTuile = 4;
        Texture2D tex = new Texture2D(taille, taille, TextureFormat.RGB24, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Trilinear;
        tex.anisoLevel = 8;
        Color32[] pixels = new Color32[taille * taille];
        int pas = taille / casesParTuile;
        for (int y = 0; y < taille; y++)
            for (int x = 0; x < taille; x++)
            {
                // Nuances douces qui se raccordent d'une tuile à l'autre (sinus de périodes entières).
                float u = x / (float)taille * 6.2832f, w = y / (float)taille * 6.2832f;
                float nuance = 0.5f + 0.25f * Mathf.Sin(u + 1.3f * Mathf.Sin(w)) + 0.25f * Mathf.Sin(2f * w + Mathf.Cos(u * 2f));
                float clarte = 0.90f + 0.08f * nuance;
                // Trait d'un pixel au bord de chaque case.
                if (x % pas == 0 || y % pas == 0) clarte -= 0.06f;
                byte c = (byte)(Mathf.Clamp01(clarte) * 255f);
                pixels[y * taille + x] = new Color32(c, c, c, 255);
            }
        tex.SetPixels32(pixels);
        tex.Apply(true);

        Material sol = rendu.material;   // copie propre à cette partie : le matériau du projet n'est pas modifié
        sol.color = CouleurDuSol;
        // Le grand sol du décor, autour de la carte, prend la même teinte (sans le quadrillage).
        Transform decor = transform.parent.Find("Alentour");
        Transform solDecor = decor != null ? decor.Find("Terrain (1)") : null;
        if (solDecor != null && solDecor.GetComponent<MeshRenderer>() != null) solDecor.GetComponent<MeshRenderer>().material.color = CouleurDuSol;
        RenderSettings.fogColor = new Color(0.80f, 0.80f, 0.72f);
        sol.mainTexture = tex;
        float tuiles = Equilibrage.TailleCarte / (float)casesParTuile;
        sol.mainTextureScale = new Vector2(tuiles, tuiles);
        if (sol.HasProperty("_Glossiness")) sol.SetFloat("_Glossiness", 0f);
    }

    /// <summary>Herbe olive, plus proche d'un terrain dessiné que le vert vif d'origine.</summary>
    static readonly Color CouleurDuSol = new Color(0.30f, 0.47f, 0.22f);

    void AppliquerLumiere()
    {
        if (soleil == null) return;
        // Le soleil reste assez haut pour garder des ombres lisibles ; il baisse au crépuscule.
        float hauteur = Mathf.Lerp(62f, 24f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.86f, heure)));
        if (heure > 0.86f) hauteur = Mathf.Lerp(24f, 62f, Mathf.InverseLerp(0.86f, 1f, heure));
        soleil.transform.rotation = Quaternion.Euler(hauteur, 215f + heure * 70f, 0f);
        soleil.color = CouleurSoleil.Evaluate(heure);
        float crepuscule = Mathf.Clamp01(1f - Mathf.Abs(heure - 0.86f) / 0.12f);
        soleil.intensity = Mathf.Lerp(1.05f, 0.62f, crepuscule);

        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.66f, 0.69f, 0.72f), new Color(0.36f, 0.40f, 0.62f), crepuscule);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.52f, 0.52f, 0.50f), new Color(0.34f, 0.34f, 0.46f), crepuscule);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.32f, 0.31f, 0.27f), new Color(0.20f, 0.20f, 0.26f), crepuscule);
    }

    float Bruit()
    {
        return (float)(hasard.NextDouble() * 2.0 - 1.0);
    }

    void OnAudioFilterRead(float[] donnees, int canaux)
    {
        float v = volume * 0.5f;
        float ville = niveauVille;
        for (int i = 0; i < donnees.Length; i += canaux)
        {
            // Vent : bruit filtré très bas, dont le souffle monte et descend lentement.
            ventBas += 0.012f * (Bruit() - ventBas);
            ventLent += 0.0025f * (ventBas - ventLent);
            phaseVent += 0.11f / frequence;
            if (phaseVent > 1f) phaseVent -= 1f;
            float souffle = 0.55f + 0.45f * Mathf.Sin(phaseVent * 6.2832f);
            float vent = (ventBas - ventLent) * 2.2f * souffle;

            // Rumeur de la ville : bruit plus grave, proportionnel à la population.
            rumeurBas += 0.004f * (Bruit() - rumeurBas);
            float rumeur = rumeurBas * 3.5f * ville;

            float echantillon = Mathf.Clamp((vent * 0.5f + rumeur) * v, -0.6f, 0.6f);
            for (int c = 0; c < canaux; c++) donnees[i + c] += echantillon;
        }
    }
}
