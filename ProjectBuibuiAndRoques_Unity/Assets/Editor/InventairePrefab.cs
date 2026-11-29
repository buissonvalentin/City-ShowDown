using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Liste les grandes pièces d'un prefab (celles qui couvrent au moins un quart de sa largeur) avec leurs
/// matériaux et leurs couleurs, dans Logs/inventaire-prefab.txt. Sert à retrouver d'où vient une couleur.
/// Le prefab examiné est celui du château ; changer le chemin pour un autre.
/// </summary>
public static class InventairePrefab
{
    const string Chemin = "Assets/Prefabs/Tertiaire/Tourisme/Chateau.prefab";

    [MenuItem("City ShowDown/Inventaire des grandes pièces du château")]
    public static void Ecrire()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Chemin);
        StringBuilder sb = new StringBuilder();
        Bounds tout = new Bounds();
        bool premier = true;
        foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
        {
            if (premier) { tout = r.bounds; premier = false; } else tout.Encapsulate(r.bounds);
        }
        sb.AppendLine(Chemin + " : volume " + tout.size);
        foreach (Renderer r in prefab.GetComponentsInChildren<Renderer>(true))
        {
            Vector3 t = r.bounds.size;
            // Les grandes pièces, et toutes les pièces plates posées au sol (dalles répétées).
            bool plateAuSol = t.y < 0.6f && r.bounds.center.y < 1f && Mathf.Max(t.x, t.z) >= 5f;
            if (Mathf.Max(t.x, t.z) < tout.size.x / 4f && !plateAuSol) continue;
            sb.Append(r.name + " (actif " + r.gameObject.activeInHierarchy + ") taille " + t + " centre " + r.bounds.center + " :");
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null) { sb.Append(" [matériau manquant]"); continue; }
                sb.Append(" " + m.name + " [" + AssetDatabase.GetAssetPath(m) + "] shader " + m.shader.name
                    + (m.HasProperty("_Color") ? " couleur " + m.color : "")
                    + (m.HasProperty("_MainTex") && m.mainTexture != null ? " texture " + m.mainTexture.name : "")
                    + (m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION") ? " émission " + m.GetColor("_EmissionColor") : ""));
            }
            sb.AppendLine();
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/inventaire-prefab.txt", sb.ToString());
        Debug.Log("Inventaire écrit.");
    }
}
