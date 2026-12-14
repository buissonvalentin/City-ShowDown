using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Photographie les modèles des packs sur des planches (Logs/planches/planche-N.png, 6 × 4 vignettes) avec, dans
/// index.txt, le nom et les dimensions de chacun dans l'ordre des vignettes. Sert à choisir les pièces avant
/// d'assembler un bâtiment à l'atelier. Variables d'environnement : PLANCHE_DOSSIERS (dossiers de prefabs séparés par « ; »), PLANCHE_FILTRE (morceau de nom).
/// </summary>
public static class PlancheDesModeles
{
    // PLANCHE_GRAND=1 : une grande image par modèle, pour juger les détails.
    static readonly bool Grand = System.Environment.GetEnvironmentVariable("PLANCHE_GRAND") == "1";
    static readonly int Cote = Grand ? 1400 : 320, Colonnes = Grand ? 1 : 6, Rangees = Grand ? 1 : 4;

    [MenuItem("City ShowDown/Photographier les modèles des packs")]
    public static void Photographier()
    {
        string liste = System.Environment.GetEnvironmentVariable("PLANCHE_DOSSIERS");
        string filtre = System.Environment.GetEnvironmentVariable("PLANCHE_FILTRE") ?? "";
        if (string.IsNullOrEmpty(liste)) liste = "Assets/SimplePoly World/Prefab/Urban/Airport;Assets/SimplePoly World/Prefab/Urban/Train Station";
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject soleil = new GameObject("Soleil");
        Light lumiere = soleil.AddComponent<Light>();
        lumiere.type = LightType.Directional;
        lumiere.intensity = 1.1f;
        soleil.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.6f);
        GameObject oeil = new GameObject("Oeil");
        Camera camera = oeil.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.86f, 0.88f, 0.9f);
        camera.orthographic = true;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 5000f;
        RenderTexture cible = new RenderTexture(Cote, Cote, 24);
        camera.targetTexture = cible;

        Directory.CreateDirectory("Logs/planches");
        foreach (string ancien in Directory.GetFiles("Logs/planches")) File.Delete(ancien);
        StringBuilder index = new StringBuilder();
        Texture2D planche = null;
        int n = 0, numero = 0;
        List<string> chemins = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", liste.Split(';')))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            // PLANCHE_FILTRE : un ou plusieurs morceaux de nom, séparés par « ; ».
            bool garde = filtre == "";
            foreach (string morceau in filtre.Split(';')) if (morceau != "" && Path.GetFileName(chemin).Contains(morceau)) garde = true;
            if (!garde) continue;
            if (!chemins.Contains(chemin)) chemins.Add(chemin);
        }
        chemins.Sort();
        foreach (string chemin in chemins)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (prefab == null) continue;
            GameObject objet = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            objet.transform.position = Vector3.zero;
            Renderer[] rendus = objet.GetComponentsInChildren<Renderer>();
            if (rendus.Length == 0) { Object.DestroyImmediate(objet); continue; }
            Bounds b = rendus[0].bounds;
            foreach (Renderer r in rendus) b.Encapsulate(r.bounds);
            if (planche == null)
            {
                planche = new Texture2D(Cote * Colonnes, Cote * Rangees, TextureFormat.RGB24, false);
                numero++;
            }
            float rayon = b.extents.magnitude;
            camera.orthographicSize = Mathf.Max(0.5f, rayon * 0.82f);
            // PLANCHE_VUE=dessus : vue de dessus, +z en haut de la vignette et +x à droite (pour lire un plan et une orientation).
            bool dessus = System.Environment.GetEnvironmentVariable("PLANCHE_VUE") == "dessus";
            Vector3 direction = dessus ? Vector3.down : Quaternion.Euler(32f, Cap(), 0f) * Vector3.forward;
            if (dessus) camera.orthographicSize = Mathf.Max(0.5f, Mathf.Max(b.extents.x, b.extents.z) * 1.05f);
            camera.transform.position = b.center - direction * (rayon * 3f + 10f);
            camera.transform.rotation = dessus ? Quaternion.LookRotation(Vector3.down, Vector3.forward) : Quaternion.LookRotation(direction);
            camera.Render();
            RenderTexture.active = cible;
            int colonne = n % Colonnes, rangee = n / Colonnes;
            planche.ReadPixels(new Rect(0, 0, Cote, Cote), colonne * Cote, (Rangees - 1 - rangee) * Cote);
            RenderTexture.active = null;
            index.AppendLine("planche-" + numero + " case " + (rangee + 1) + "." + (colonne + 1) + " : " + Path.GetFileNameWithoutExtension(chemin)
                + " | large (x) " + b.size.x.ToString("0.0") + ", haut " + b.size.y.ToString("0.0") + ", profond (z) " + b.size.z.ToString("0.0")
                + " | centre " + b.center.ToString("0.0") + " | échelle " + prefab.transform.localScale.x.ToString("0.##") + " | " + chemin);
            Object.DestroyImmediate(objet);
            n++;
            if (n == Colonnes * Rangees) { Sauver(planche, numero); planche = null; n = 0; }
        }
        if (planche != null) Sauver(planche, numero);
        File.WriteAllText("Logs/planches/index.txt", index.ToString());
        camera.targetTexture = null;
        Object.DestroyImmediate(cible);
        Debug.Log("Planches : " + chemins.Count + " modèles photographiés.");
    }

    /// <summary>PLANCHE_CAP : d'où l'on regarde (215 par défaut ; 35 pour voir la façade d'un bâtiment de l'atelier).</summary>
    static float Cap()
    {
        float cap;
        return float.TryParse(System.Environment.GetEnvironmentVariable("PLANCHE_CAP"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out cap) ? cap : 215f;
    }

    static void Sauver(Texture2D planche, int numero)
    {
        planche.Apply();
        File.WriteAllBytes("Logs/planches/planche-" + numero + ".png", planche.EncodeToPNG());
        Object.DestroyImmediate(planche);
    }
}
