using System.Collections.Generic;
using UnityEngine;
using ProjectRoquesAndBuiBui;

/// <summary>
/// La rétrospective de fin de partie : tout au long du mandat, une petite caméra prend la ville en photo, toujours
/// sous le même angle, en reculant à mesure qu'elle s'étend. À la fin, les photos défilent : on revoit la ville
/// pousser. Une quarantaine d'images au plus, gardées en mémoire le temps de la partie.
/// </summary>
public class Retrospective : MonoBehaviour
{
    public static Retrospective Instance { get; private set; }

    const int Largeur = 640, Hauteur = 360, ImagesMax = 44;

    public class Image
    {
        public Texture2D photo;
        public int mois, population;
    }

    public readonly List<Image> Images = new List<Image>();

    Camera appareil;
    RenderTexture cible;
    int dernierMois = -1;
    int pas = 1;
    Vector3 centre;
    float demiLargeur = 160f;

    void Start()
    {
        Instance = this;
        GameObject go = new GameObject("AppareilPhoto");
        go.transform.SetParent(transform.parent, false);
        appareil = go.AddComponent<Camera>();
        appareil.enabled = false;
        cible = new RenderTexture(Largeur, Hauteur, 24);
        centre = Placement.CentreCase(Ville.SortieX + 14, Ville.SortieY, 0f);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        foreach (Image i in Images) if (i.photo != null) Destroy(i.photo);
        if (cible != null) cible.Release();
    }

    void Update()
    {
        Ville v = GameManager.VilleActive;
        if (v == null || appareil == null || Camera.main == null) return;
        if (v.NumeroTour == dernierMois) return;
        dernierMois = v.NumeroTour;
        if (dernierMois == 0)
        {
            // Une partie qui recommence (chargement) : on repart d'un album vide.
            foreach (Image i in Images) if (i.photo != null) Destroy(i.photo);
            Images.Clear();
            pas = v.Options != null && v.Options.NombreDeTours > 0 ? Mathf.Max(1, v.Options.NombreDeTours / 36) : 2;
        }
        if (dernierMois % pas != 0) return;
        Photographier(v);
    }

    /// <summary>Prend la photo du mois. Publique pour la dernière image, à la clôture du mandat.</summary>
    public void Photographier(Ville v)
    {
        if (appareil == null || Camera.main == null) return;
        Cadrer(v);
        appareil.CopyFrom(Camera.main);
        appareil.enabled = false;
        appareil.targetTexture = cible;
        Vector3 regard = new Vector3(0.55f, -0.62f, 0.56f).normalized;
        float recul = demiLargeur / Mathf.Tan(appareil.fieldOfView * 0.5f * Mathf.Deg2Rad) / appareil.aspect * 1.25f;
        appareil.transform.position = centre - regard * recul;
        appareil.transform.rotation = Quaternion.LookRotation(regard);
        appareil.farClipPlane = Mathf.Max(appareil.farClipPlane, recul * 4f);
        appareil.Render();

        RenderTexture avant = RenderTexture.active;
        RenderTexture.active = cible;
        Texture2D photo = new Texture2D(Largeur, Hauteur, TextureFormat.RGB24, false);
        photo.ReadPixels(new Rect(0, 0, Largeur, Hauteur), 0, 0);
        photo.Apply();
        RenderTexture.active = avant;
        appareil.targetTexture = null;

        Images.Add(new Image { photo = photo, mois = v.NumeroTour, population = v.Population });
        // Partie libre très longue : on garde une image sur deux et on espace les suivantes.
        if (Images.Count > ImagesMax)
        {
            for (int i = Images.Count - 2; i > 0; i -= 2)
            {
                Destroy(Images[i].photo);
                Images.RemoveAt(i);
            }
            pas *= 2;
        }
    }

    /// <summary>Le cadre suit la ville : centré sur ce qui est bâti, il s'élargit mais ne se resserre jamais.</summary>
    void Cadrer(Ville v)
    {
        // Le gros de la ville : on écarte les 4 % les plus excentrés de chaque côté (une gare au bout d'une longue route).
        List<float> xs = new List<float>(), zs = new List<float>();
        foreach (Amenagement a in v.Amenagements)
        {
            xs.Add((a.PosX + a.Taille / 2f) * Placement.TailleCase);
            zs.Add((a.PosY + a.Taille / 2f) * Placement.TailleCase);
        }
        if (xs.Count == 0) return;
        xs.Sort(); zs.Sort();
        int bas = Mathf.FloorToInt(xs.Count * 0.04f), haut = xs.Count - 1 - bas;
        float xMin = xs[bas] - 20f, xMax = xs[haut] + 20f, zMin = zs[bas] - 20f, zMax = zs[haut] + 20f;
        Vector3 voulu = new Vector3((xMin + xMax) / 2f, 0f, (zMin + zMax) / 2f);
        centre = Vector3.Lerp(centre, voulu, 0.5f);
        float besoin = Mathf.Max(xMax - xMin, zMax - zMin) * 0.75f + 60f;
        demiLargeur = Mathf.Max(demiLargeur, besoin);
    }
}
