using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Anime la construction : le bâtiment pousse sur place en moins d'une seconde, dépasse un instant
/// sa hauteur puis se tasse, dans un nuage de poussière et un grondement. Plusieurs chantiers peuvent
/// se dérouler en même temps.
/// </summary>
public class AmenagementSpawner : MonoBehaviour
{
    public float RumbleIntensity = 1;   // conservés pour la scène, plus utilisés
    public float growingSpeed = 1;
    public GameObject particleSystemUnit;

    const float DureeChantier = 0.75f;
    const int NuagesMaxParCote = 4;

    class Chantier
    {
        public Transform batiment;
        public Vector3 echelle;
        public float temps;
        public List<GameObject> nuages = new List<GameObject>();
    }

    readonly List<Chantier> chantiers = new List<Chantier>();
    static readonly HashSet<Transform> enChantier = new HashSet<Transform>();
    AudioSource audioSource;

    /// <summary>Vrai tant que ce bâtiment sort de terre : il n'a pas encore sa taille.</summary>
    public static bool EnChantier(Transform batiment)
    {
        return batiment != null && enChantier.Contains(batiment);
    }

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void Spawn(Transform batiment)
    {
        Chantier c = new Chantier();
        c.batiment = batiment;
        c.echelle = batiment.localScale;
        Appliquer(c, 0f);

        AmenagementPrefab lien = batiment.GetComponent<AmenagementPrefab>();
        if (lien != null && particleSystemUnit != null)
        {
            // Quelques nuages de poussière répartis sur l'emprise, sans en créer des centaines pour un stade.
            Amenagement a = lien.Amenagement;
            int pas = Mathf.Max(1, Mathf.CeilToInt(a.Taille / (float)NuagesMaxParCote));
            for (int i = 0; i < a.Taille; i += pas)
                for (int j = 0; j < a.Taille; j += pas)
                {
                    GameObject nuage = Instantiate(particleSystemUnit);
                    nuage.SetActive(true);
                    nuage.transform.position = Placement.CentreCase(a.PosX + i, a.PosY + j, 0.1f);
                    c.nuages.Add(nuage);
                }
        }

        chantiers.Add(c);
        enChantier.Add(batiment);
        transform.position = batiment.position;
        if (audioSource != null && !audioSource.isPlaying)
        {
            Manager manager = FindObjectOfType<Manager>();
            audioSource.volume = manager != null ? manager.Settings.noiseVolume / 100f : 0.5f;
            audioSource.time = 0f;
            audioSource.Play();
        }
    }

    /// <summary>Courbe « dépasse puis revient » : 0 au départ, un peu plus de 1 vers les deux tiers, 1 à la fin.</summary>
    static float Elan(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    static void Appliquer(Chantier c, float avancement)
    {
        float elan = Elan(Mathf.Clamp01(avancement));
        // La hauteur pousse de zéro ; l'emprise s'élargit légèrement, comme un soufflet.
        float largeur = Mathf.Lerp(0.82f, 1f, elan);
        c.batiment.localScale = new Vector3(c.echelle.x * largeur, c.echelle.y * Mathf.Max(0.02f, elan), c.echelle.z * largeur);
    }

    void Update()
    {
        for (int i = chantiers.Count - 1; i >= 0; i--)
        {
            Chantier c = chantiers[i];
            if (c.batiment == null)
            {
                Terminer(c);
                chantiers.RemoveAt(i);
                enChantier.RemoveWhere(t => t == null);
                continue;
            }
            c.temps += Time.deltaTime;
            float avancement = c.temps / DureeChantier;
            if (avancement >= 1f)
            {
                c.batiment.localScale = c.echelle;
                enChantier.Remove(c.batiment);
                Terminer(c);
                chantiers.RemoveAt(i);
            }
            else Appliquer(c, avancement);
        }
        if (chantiers.Count == 0 && audioSource != null && audioSource.isPlaying) audioSource.Pause();
    }

    void Terminer(Chantier c)
    {
        foreach (GameObject nuage in c.nuages)
        {
            if (nuage == null) continue;
            // On coupe l'émission et on laisse la poussière retomber avant de supprimer l'objet.
            foreach (ParticleSystem ps in nuage.GetComponentsInChildren<ParticleSystem>()) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            Destroy(nuage, 2.5f);
        }
        c.nuages.Clear();
    }
}
