using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Anime la construction : le bâtiment sort de terre en tremblant, dans un nuage de poussière
/// et un grondement. Plusieurs chantiers peuvent se dérouler en même temps.
/// </summary>
public class AmenagementSpawner : MonoBehaviour
{
    public float RumbleIntensity = 1;
    public float growingSpeed = 1;   // conservé pour la scène ; la durée du chantier est fixée ci-dessous
    public GameObject particleSystemUnit;

    const float DureeChantier = 1.3f;
    const float ProfondeurMax = 20f;
    const int NuagesMaxParCote = 4;

    class Chantier
    {
        public Transform batiment;
        public Vector3 arrivee;
        public float profondeur;
        public float temps;
        public List<GameObject> nuages = new List<GameObject>();
    }

    readonly List<Chantier> chantiers = new List<Chantier>();
    AudioSource audioSource;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void Spawn(Transform batiment)
    {
        Chantier c = new Chantier();
        c.batiment = batiment;
        c.arrivee = batiment.position;
        Bounds volume;
        c.profondeur = Placement.Volume(batiment.gameObject, out volume) ? Mathf.Min(ProfondeurMax, volume.size.y + 1f) : ProfondeurMax;
        batiment.position = c.arrivee + Vector3.down * c.profondeur;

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
        transform.position = c.arrivee;
        if (audioSource != null && !audioSource.isPlaying)
        {
            Manager manager = FindObjectOfType<Manager>();
            audioSource.volume = manager != null ? manager.Settings.noiseVolume / 100f : 0.5f;
            audioSource.time = 0f;
            audioSource.Play();
        }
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
                continue;
            }
            c.temps += Time.deltaTime;
            float avancement = Mathf.Clamp01(c.temps / DureeChantier);
            // Montée rapide au début, ralentie à l'arrivée.
            float monte = 1f - (1f - avancement) * (1f - avancement);
            Vector3 tremblement = avancement < 1f
                ? new Vector3(Random.Range(-RumbleIntensity, RumbleIntensity), 0f, Random.Range(-RumbleIntensity, RumbleIntensity)) * 0.3f
                : Vector3.zero;
            c.batiment.position = c.arrivee + Vector3.down * (c.profondeur * (1f - monte)) + tremblement;
            if (avancement >= 1f)
            {
                c.batiment.position = c.arrivee;
                Terminer(c);
                chantiers.RemoveAt(i);
            }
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
