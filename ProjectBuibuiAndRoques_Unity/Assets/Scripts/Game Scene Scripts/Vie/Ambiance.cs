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
    AudioSource source;
    Manager manager;

    // Synthèse du fond sonore (exécutée sur le fil audio)
    System.Random hasard = new System.Random(7);
    float ventBas, ventLent, rumeurBas, phaseVent;
    volatile float niveauVille;
    volatile float volume;
    int frequence = 44100;

    static readonly Gradient CouleurSoleil = Degrade(
        new Color(1f, 0.86f, 0.70f), 0f,
        new Color(1f, 0.97f, 0.90f), 0.15f,
        new Color(1f, 0.97f, 0.90f), 0.55f,
        new Color(1f, 0.74f, 0.50f), 0.72f,
        new Color(0.62f, 0.68f, 0.95f), 0.86f,
        new Color(1f, 0.86f, 0.70f), 1f);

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

        // Les ombres s'arrêtaient à quelques dizaines de mètres de la caméra : la ville paraissait plate.
        QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, 500f);
        if (QualitySettings.shadowCascades < 4) QualitySettings.shadowCascades = 4;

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
        Ville ville = GameManager.VilleActive;
        if (ville != null && !ville.JeuEnPause) heure = Mathf.Repeat(heure + Time.deltaTime / DureeJournee, 1f);
        AppliquerLumiere();

        niveauVille = ville != null ? Mathf.Clamp01(ville.Population / 4000f) : 0f;
        volume = manager != null ? manager.Settings.noiseVolume / 100f : 0.5f;
    }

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

        RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.62f, 0.68f, 0.78f), new Color(0.36f, 0.40f, 0.62f), crepuscule);
        RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.50f, 0.52f, 0.55f), new Color(0.34f, 0.34f, 0.46f), crepuscule);
        RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.30f, 0.32f, 0.28f), new Color(0.20f, 0.20f, 0.26f), crepuscule);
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
