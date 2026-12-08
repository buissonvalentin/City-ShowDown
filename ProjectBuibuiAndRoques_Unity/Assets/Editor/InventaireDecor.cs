using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Dresse la liste de ce que le décor « Alentour » contient d'eau et de véhicules, avec leur place dans le monde :
/// Logs/decor.txt. Sert à raccorder la rivière à l'eau du décor et à savoir quels véhicules restent figés.
/// </summary>
public static class InventaireDecor
{
    [MenuItem("City ShowDown/Inventorier l'eau et les véhicules du décor")]
    public static void Dresser()
    {
        UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity", OpenSceneMode.Single);
        Transform decor = null;
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == "Game") decor = go.transform.Find("Alentour");
        StringBuilder sb = new StringBuilder();
        if (decor == null) { File.WriteAllText("Logs/decor.txt", "Décor introuvable."); return; }
        sb.AppendLine("Décor : position " + decor.position + ", rotation " + decor.eulerAngles + ", échelle " + decor.lossyScale + ", " + decor.childCount + " enfants");
        Dictionary<string, int> familles = new Dictionary<string, int>();
        List<string> lignes = new List<string>(), couloir = new List<string>();
        foreach (Transform enfant in decor)
        {
            string n = enfant.name;
            int coupe = n.IndexOf(" (");
            string famille = coupe > 0 ? n.Substring(0, coupe) : n;
            int c; familles.TryGetValue(famille, out c); familles[famille] = c + 1;
            string bas = n.ToLowerInvariant();
            bool eau = bas.Contains("water") || bas.Contains("river") || bas.Contains("sea") || bas.Contains("lake") || bas.Contains("terrain");
            bool vehicule = bas.Contains("vehicle") || bas.Contains("car") || bas.Contains("truck") || bas.Contains("bus") || bas.Contains("plane") || bas.Contains("boat") || bas.Contains("train") || bas.Contains("ship");
            bool aeroport = bas.Contains("airport") || bas.Contains("runway");
            Bounds b = new Bounds(enfant.position, Vector3.zero);
            bool premier = true;
            foreach (Renderer r in enfant.GetComponentsInChildren<Renderer>(true))
            {
                if (premier) { b = r.bounds; premier = false; } else b.Encapsulate(r.bounds);
            }
            // Ce qui se trouve entre le bord sud de la carte et la mer, là où la rivière doit passer.
            if (b.max.z > -240f && b.min.z < 0f && b.max.x > 200f && b.min.x < 1000f && b.size.x < 2000f)
                couloir.Add("SUD " + n + " | x " + b.min.x.ToString("0") + ".." + b.max.x.ToString("0") + " y " + b.min.y.ToString("0.0") + ".." + b.max.y.ToString("0.0") + " z " + b.min.z.ToString("0") + ".." + b.max.z.ToString("0"));
            if (!eau && !vehicule && !aeroport) continue;
            lignes.Add((eau ? "EAU " : aeroport ? "AERO " : "VEH ") + n + " | actif " + enfant.gameObject.activeSelf + " | pos " + enfant.position.ToString("0.0") + " cap " + enfant.eulerAngles.y.ToString("0")
                + " | x " + b.min.x.ToString("0") + ".." + b.max.x.ToString("0") + " y " + b.min.y.ToString("0.0") + ".." + b.max.y.ToString("0.0") + " z " + b.min.z.ToString("0") + ".." + b.max.z.ToString("0")
                + " | enfants " + enfant.childCount + (enfant.gameObject.isStatic ? " statique" : ""));
        }
        lignes.Sort();
        foreach (string l in lignes) sb.AppendLine(l);
        foreach (string l in couloir) sb.AppendLine(l);
        // Hauteur du relief entre le bord sud et la mer : une ligne par z, une colonne tous les 20 m de x = 240 à 960.
        List<Vector3[]> triangles = new List<Vector3[]>();
        foreach (Transform enfant in decor)
        {
            if (!enfant.name.Contains("Mount")) continue;
            foreach (MeshFilter mf in enfant.GetComponentsInChildren<MeshFilter>(true))
            {
                Renderer r = mf.GetComponent<Renderer>();
                if (mf.sharedMesh == null || r == null || r.bounds.max.z < -320f || r.bounds.min.z > 0f || r.bounds.max.x < 200f || r.bounds.min.x > 1000f) continue;
                Vector3[] v = mf.sharedMesh.vertices; int[] t = mf.sharedMesh.triangles;
                for (int i = 0; i + 2 < t.Length; i += 3)
                    triangles.Add(new[] { mf.transform.TransformPoint(v[t[i]]), mf.transform.TransformPoint(v[t[i + 1]]), mf.transform.TransformPoint(v[t[i + 2]]) });
            }
        }
        sb.AppendLine("--- relief au sud (" + triangles.Count + " triangles)");
        for (float z = -100f; z >= -300f; z -= 10f)
        {
            StringBuilder ligne = new StringBuilder("z " + z.ToString("0").PadLeft(5) + " :");
            for (float x = 490f; x <= 560f; x += 5f)
            {
                float h = 0f;
                foreach (Vector3[] tr in triangles)
                {
                    Vector3 a = tr[0], b = tr[1], c = tr[2];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-6f) continue;
                    float wa = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, wb = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, wc = 1f - wa - wb;
                    if (wa < 0f || wb < 0f || wc < 0f) continue;
                    h = Mathf.Max(h, wa * a.y + wb * b.y + wc * c.y);
                }
                ligne.Append(" " + Mathf.RoundToInt(h).ToString().PadLeft(3));
            }
            sb.AppendLine(ligne.ToString());
        }
        sb.AppendLine("--- familles");
        List<string> noms = new List<string>(familles.Keys);
        noms.Sort();
        foreach (string f in noms) sb.AppendLine(f + " : " + familles[f]);
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/decor.txt", sb.ToString());
    }
}
