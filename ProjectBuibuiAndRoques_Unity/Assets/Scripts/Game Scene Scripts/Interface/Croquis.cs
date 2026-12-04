using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Dessine le croquis au crayon d'un bâtiment à partir de son modèle 3D : le modèle est photographié
/// à l'écart de la carte par une petite caméra qui passe par le même filtre que la vue de jeu, réglé
/// pour ne garder que le trait, les hachures et un lavis très pâle. Les croquis remplacent les photos
/// du menu de construction ; chacun est fait une fois puis gardé.
/// </summary>
public static class Croquis
{
    const int Largeur = 320, Hauteur = 204;
    /// <summary>Calque réservé au studio : la caméra des croquis ne voit que lui.</summary>
    const int CalqueStudio = 31;
    static readonly Vector3 Studio = new Vector3(0f, -3000f, 0f);

    static readonly Dictionary<GameObject, Sprite> faits = new Dictionary<GameObject, Sprite>();
    static Camera camera;
    static RenderTexture cible;

    static void PreparerLeStudio()
    {
        if (camera != null) return;
        GameObject go = new GameObject("StudioCroquis");
        Object.DontDestroyOnLoad(go);
        go.SetActive(false);
        camera = go.AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = false;
        camera.fieldOfView = 18f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.white;
        camera.cullingMask = 1 << CalqueStudio;
        camera.nearClipPlane = 1f;
        camera.farClipPlane = 2000f;
        camera.allowMSAA = false;
        cible = new RenderTexture(Largeur, Hauteur, 24);
        camera.targetTexture = cible;

        // Le filtre de la vue de jeu, réglé « dessin » : plus de couleur, un lavis pâle, le trait appuyé.
        Etalonnage filtre = go.AddComponent<Etalonnage>();
        filtre.saturation = 0.95f;
        filtre.contraste = 1f;
        filtre.vertVersOlive = 0f;
        filtre.vignette = 0f;
        filtre.teinte = Color.white;
        filtre.ombres = new Color(0f, 0f, 0f, 0f);
        filtre.lavis = 0.06f;
        filtre.trait = 1f;
        filtre.aretes = 1f;
        filtre.estompe = 0f;
        filtre.hachures = 0.2f;
        filtre.grain = 0.04f;
        go.SetActive(true);
    }

    /// <summary>Croquis du modèle, ou null si le dessin est impossible (pas de maillage, pas de filtre).</summary>
    public static Sprite De(GameObject prefab)
    {
        if (prefab == null) return null;
        Sprite sprite;
        if (faits.TryGetValue(prefab, out sprite) && sprite != null) return sprite;

        PreparerLeStudio();
        GameObject modele = Object.Instantiate(prefab, Studio, Quaternion.identity);
        try
        {
            foreach (Transform t in modele.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CalqueStudio;
            Bounds volume;
            if (!Placement.Volume(modele, out volume)) return null;

            // Vue de trois quarts, d'un peu haut, cadrée sur le volume.
            Vector3 regard = new Vector3(-1f, -0.85f, 1f).normalized;
            camera.transform.rotation = Quaternion.LookRotation(regard);
            float demiHauteur = Mathf.Max(volume.extents.y, volume.extents.x * 0.5f + volume.extents.z * 0.5f) * 1.15f;
            float demiLargeur = (volume.extents.x + volume.extents.z) * 0.75f;
            float demi = Mathf.Max(demiHauteur, demiLargeur * Hauteur / Largeur, 3f);
            float distance = demi / Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            camera.transform.position = volume.center - regard * distance;
            camera.nearClipPlane = Mathf.Max(1f, distance - volume.extents.magnitude * 1.5f);
            camera.farClipPlane = distance + volume.extents.magnitude * 1.5f;
            camera.Render();

            RenderTexture avant = RenderTexture.active;
            RenderTexture.active = cible;
            Texture2D image = new Texture2D(Largeur, Hauteur, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, Largeur, Hauteur), 0, 0);
            image.Apply();
            RenderTexture.active = avant;

            sprite = Sprite.Create(image, new Rect(0, 0, Largeur, Hauteur), new Vector2(0.5f, 0.5f));
            faits[prefab] = sprite;
            return sprite;
        }
        finally
        {
            Object.DestroyImmediate(modele);
        }
    }
}
