using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Écrit dans Logs/inventaire-scene.txt la hiérarchie de la scène (composants, sprites, textes)
/// et la liste des prefabs de bâtiments. Sert à comprendre la scène sans ouvrir l'éditeur.
/// </summary>
public static class InventaireScene
{
    [MenuItem("City ShowDown/Inventaire de la scène")]
    public static void Ecrire()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity", OpenSceneMode.Single);
        StringBuilder sb = new StringBuilder();
        foreach (GameObject go in scene.GetRootGameObjects()) Decrire(go.transform, 0, sb);

        sb.AppendLine();
        sb.AppendLine("===== PREFABS =====");
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            if (chemin.Contains("Alentour")) continue;
            GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            bool premier = true;
            StringBuilder mats = new StringBuilder();
            foreach (Renderer r in p.GetComponentsInChildren<Renderer>(true))
            {
                if (premier) { b = r.bounds; premier = false; } else b.Encapsulate(r.bounds);
                foreach (Material m in r.sharedMaterials)
                    if (m != null && mats.ToString().IndexOf(m.name + "/") < 0) mats.Append(m.name + "/" + m.shader.name + " ");
            }
            sb.AppendLine(chemin + " | couche " + LayerMask.LayerToName(p.layer) + " | enfants " + p.transform.childCount + " | taille " + b.size + " centre " + b.center + " | " + Composants(p) + " | " + mats);
            AmenagementPrefab ap = p.GetComponent<AmenagementPrefab>();
            if (ap != null) sb.AppendLine("    nom « " + ap.nom + " » type " + ap.type + " taille " + ap.taille);
            foreach (Transform enfant in p.transform) sb.AppendLine("    - " + enfant.name + " " + Composants(enfant.gameObject) + " pos " + enfant.localPosition);
        }

        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/inventaire-scene.txt", sb.ToString());
        Debug.Log("Inventaire écrit.");
    }

    static string Composants(GameObject go)
    {
        StringBuilder sb = new StringBuilder();
        foreach (Component c in go.GetComponents<Component>())
        {
            if (c == null) { sb.Append("[script manquant] "); continue; }
            if (c is Transform) continue;
            sb.Append(c.GetType().Name + " ");
        }
        return sb.ToString();
    }

    static void Decrire(Transform t, int niveau, StringBuilder sb)
    {
        // Le décor compte des milliers d'objets : on ne le détaille pas.
        string ligne = new string(' ', niveau * 2) + (t.gameObject.activeSelf ? "" : "(off) ") + t.name + " [" + Composants(t.gameObject) + "]";
        RectTransform rt = t as RectTransform;
        if (rt != null) ligne += " ancre " + rt.anchorMin + "-" + rt.anchorMax + " pos " + rt.anchoredPosition + " taille " + rt.sizeDelta;
        else ligne += " pos " + t.position + " rot " + t.eulerAngles + " couche " + LayerMask.LayerToName(t.gameObject.layer);
        Image img = t.GetComponent<Image>();
        if (img != null) ligne += " sprite=" + (img.sprite != null ? AssetDatabase.GetAssetPath(img.sprite) + "#" + img.sprite.name : "-") + " couleur " + img.color;
        Text txt = t.GetComponent<Text>();
        if (txt != null) ligne += " texte=« " + txt.text.Replace("\n", " / ") + " » " + txt.fontSize + " " + (txt.font != null ? txt.font.name : "");
        CarGenerator cg = t.GetComponent<CarGenerator>();
        if (cg != null && cg.cars != null) foreach (GameObject c in cg.cars) ligne += " voiture=" + (c != null ? AssetDatabase.GetAssetPath(c) : "null");
        Light l = t.GetComponent<Light>();
        if (l != null) ligne += " lumière " + l.type + " " + l.color + " x" + l.intensity + " ombres " + l.shadows;
        Camera cam = t.GetComponent<Camera>();
        if (cam != null) ligne += " fov " + cam.fieldOfView + " far " + cam.farClipPlane + " fond " + cam.clearFlags;
        AudioSource au = t.GetComponent<AudioSource>();
        if (au != null) ligne += " audio=" + (au.clip != null ? au.clip.name : "-");
        sb.AppendLine(ligne);
        if (t.name == "Alentour") { sb.AppendLine(new string(' ', niveau * 2 + 2) + "... " + t.childCount + " objets"); return; }
        foreach (Transform enfant in t) Decrire(enfant, niveau + 1, sb);
    }
}
