using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Relève le relief du décor le long de la voie ferrée, pour savoir où elle doit entrer en tunnel.
/// Le résultat est écrit dans Logs/relief-voie.txt ; il sert à régler les tunnels de <see cref="Desserte"/>
/// et à vérifier qu'ils collent toujours au décor (menu « City ShowDown », ou -executeMethod ReliefDeLaVoie.Relever).
/// </summary>
public static class ReliefDeLaVoie
{
    const string CheminScene = "Assets/Scenes/MainScene.unity";
    /// <summary>Au-dessus de cette hauteur, le sol recouvre les rails.</summary>
    const float SeuilEnterre = 0.7f;
    /// <summary>Au-dessus de cette hauteur sur toute la largeur de la voie, un train est entièrement caché.</summary>
    const float SeuilCouvert = 5.2f;

    struct Triangle { public Vector3 a, b, c; public string nom; }

    [MenuItem("City ShowDown/Relever le relief le long de la voie ferrée")]
    public static void Relever()
    {
        UnityEngine.SceneManagement.Scene scene = EditorSceneManager.OpenScene(CheminScene, OpenSceneMode.Single);
        // Le jeu est éteint tant qu'on est au menu : on passe par la racine « Game », pas par une recherche d'objets actifs.
        Transform decor = null;
        foreach (GameObject go in scene.GetRootGameObjects())
            if (go.name == "Game") decor = go.transform.Find("Alentour");
        StringBuilder sb = new StringBuilder();
        if (decor == null)
        {
            sb.AppendLine("Décor « Alentour » introuvable dans la scène.");
            Ecrire(sb);
            return;
        }
        float x = Desserte.XDeLaVoie;
        float[] ecarts = { -3.8f, -2f, 0f, 2f, 3.8f };
        List<Triangle> triangles = new List<Triangle>();
        Dictionary<string, int> parObjet = new Dictionary<string, int>();
        foreach (MeshFilter mf in decor.GetComponentsInChildren<MeshFilter>(true))
        {
            Renderer r = mf.GetComponent<Renderer>();
            if (r == null || !r.enabled || mf.sharedMesh == null || !mf.gameObject.activeSelf) continue;
            Bounds b = Emprise(mf);
            if (b.max.x < x - 5f || b.min.x > x + 5f) continue;
            // Les petits objets posés sur le tracé sont écartés par la Desserte au lancement du jeu.
            if (Mathf.Max(b.size.x, b.size.z) <= 40f) continue;
            Vector3[] s = mf.sharedMesh.vertices;
            int[] t = mf.sharedMesh.triangles;
            Matrix4x4 m = mf.transform.localToWorldMatrix;
            int gardes = 0;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Triangle tr = new Triangle { a = m.MultiplyPoint3x4(s[t[i]]), b = m.MultiplyPoint3x4(s[t[i + 1]]), c = m.MultiplyPoint3x4(s[t[i + 2]]), nom = mf.name };
                if (Mathf.Max(tr.a.x, tr.b.x, tr.c.x) < x - 4f || Mathf.Min(tr.a.x, tr.b.x, tr.c.x) > x + 4f) continue;
                triangles.Add(tr);
                gardes++;
            }
            parObjet[mf.name + " en (" + mf.transform.position.x.ToString("0") + ", " + mf.transform.position.z.ToString("0") + "), emprise " + b.size.x.ToString("0") + " x " + b.size.y.ToString("0") + " x " + b.size.z.ToString("0") + ", lisible " + mf.sharedMesh.isReadable] = gardes;
        }
        sb.AppendLine("Voie à x = " + x.ToString("0.0") + " ; " + triangles.Count + " triangles du décor au-dessus du tracé.");
        foreach (KeyValuePair<string, int> o in parObjet) sb.AppendLine("  " + o.Key + " : " + o.Value + " triangles");

        const int zDebut = -700, zFin = 1900;
        int n = zFin - zDebut + 1;
        float[] bas = new float[n], haut = new float[n];
        string[] qui = new string[n];
        for (int k = 0; k < n; k++)
        {
            float z = zDebut + k;
            bas[k] = float.PositiveInfinity;
            haut[k] = 0f;
            foreach (float e in ecarts)
            {
                string nom;
                float h = Hauteur(triangles, x + e, z, out nom);
                bas[k] = Mathf.Min(bas[k], h);
                if (h > haut[k]) { haut[k] = h; qui[k] = nom; }
            }
        }

        sb.AppendLine();
        sb.AppendLine("Tronçons où le sol recouvre les rails (plus de " + SeuilEnterre + " de haut) :");
        Troncons(sb, zDebut, n, k => haut[k] > SeuilEnterre, k => "sommet " + haut[k].ToString("0.0") + " (" + qui[k] + ")");
        sb.AppendLine();
        sb.AppendLine("Tronçons où un train est entièrement caché (plus de " + SeuilCouvert + " sur toute la largeur) :");
        Troncons(sb, zDebut, n, k => bas[k] > SeuilCouvert, k => "");
        sb.AppendLine();
        // Le tracé déclaré dans la Desserte colle-t-il toujours à ce relief ?
        sb.AppendLine();
        sb.AppendLine("Conformité du tracé déclaré dans Desserte (voie de z " + Desserte.BoutSud + " à " + Desserte.BoutNord + ") :");
        int ecarts2 = 0;
        for (int k = 0; k < n; k++)
        {
            float z = zDebut + k;
            if (z < Desserte.BoutSud || z > Desserte.BoutNord || haut[k] <= SeuilEnterre) continue;
            bool prevu = z >= Desserte.TrancheeDebut && z <= Desserte.TrancheeFin;
            for (int i = 0; i + 1 < Desserte.Collines.Length && !prevu; i += 2)
                prevu = z >= Desserte.Collines[i] - 3f && z <= Desserte.Collines[i + 1] + 3f;
            if (prevu) continue;
            if (ecarts2++ < 12) sb.AppendLine("  ÉCART : rails recouverts à z " + z + " (hauteur " + haut[k].ToString("0.0") + ", " + qui[k] + "), ni tunnel ni tranchée à cet endroit");
        }
        foreach (float bout in new[] { Desserte.BoutSud, Desserte.BoutNord })
        {
            int k = Mathf.Clamp(Mathf.RoundToInt(bout) - zDebut, 0, n - 1);
            if (bas[k] > SeuilCouvert) continue;
            ecarts2++;
            sb.AppendLine("  ÉCART : le bout de la voie à z " + bout + " n'est pas caché sous une colline (hauteur " + bas[k].ToString("0.0") + ")");
        }
        sb.AppendLine(ecarts2 == 0 ? "  conforme : tout ce qui recouvre les rails est un tunnel ou la tranchée, et les deux bouts sont cachés" : "  " + ecarts2 + " écarts : revoir Desserte.Collines, Galeries et la tranchée");
        Debordements(decor, sb);
        sb.AppendLine();
        sb.AppendLine("Profil : z, hauteur la plus basse et la plus haute sur la largeur de la voie, objet");
        for (int k = 0; k < n; k++)
            if (haut[k] > 0.05f) sb.AppendLine("  z " + (zDebut + k) + " : " + bas[k].ToString("0.0") + " à " + haut[k].ToString("0.0") + "  " + qui[k]);
        Ecrire(sb);
    }

    /// <summary>Le relief du décor qui dépasse du sol à l'intérieur de la carte jouable, case par case.</summary>
    static void Debordements(Transform decor, StringBuilder sb)
    {
        float cote = Equilibrage.TailleCarte * Placement.TailleCase;
        List<Triangle> triangles = new List<Triangle>();
        foreach (MeshFilter mf in decor.GetComponentsInChildren<MeshFilter>(true))
        {
            Renderer r = mf.GetComponent<Renderer>();
            if (r == null || !r.enabled || mf.sharedMesh == null || !mf.gameObject.activeSelf) continue;
            Bounds b = Emprise(mf);
            if (b.max.x < 0f || b.min.x > cote + 30f || b.max.z < 0f || b.min.z > cote || b.size.y < 2f) continue;
            if (Mathf.Max(b.size.x, b.size.z) <= 40f) continue;
            Vector3[] s = mf.sharedMesh.vertices;
            int[] t = mf.sharedMesh.triangles;
            Matrix4x4 m = mf.transform.localToWorldMatrix;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Triangle tr = new Triangle { a = m.MultiplyPoint3x4(s[t[i]]), b = m.MultiplyPoint3x4(s[t[i + 1]]), c = m.MultiplyPoint3x4(s[t[i + 2]]), nom = mf.name };
                if (Mathf.Max(tr.a.x, tr.b.x, tr.c.x) < 0f || Mathf.Min(tr.a.x, tr.b.x, tr.c.x) > cote + 30f) continue;
                if (Mathf.Max(tr.a.z, tr.b.z, tr.c.z) < 0f || Mathf.Min(tr.a.z, tr.b.z, tr.c.z) > cote) continue;
                if (Mathf.Max(tr.a.y, tr.b.y, tr.c.y) < 0.3f) continue;
                triangles.Add(tr);
            }
        }
        sb.AppendLine();
        sb.AppendLine("Relief du décor qui dépasse du sol dans la carte jouable (" + triangles.Count + " triangles examinés) :");
        int cases = 0;
        Dictionary<string, string> parObjet = new Dictionary<string, string>();
        for (int cx = 0; cx < Equilibrage.TailleCarte; cx++)
            for (int cz = 0; cz < Equilibrage.TailleCarte; cz++)
            {
                float h = 0f;
                string nom = "";
                for (int i = 0; i < 9; i++)
                {
                    string qui;
                    float hi = Hauteur(triangles, cx * 10f + 1.5f + (i % 3) * 3.5f, cz * 10f + 1.5f + (i / 3) * 3.5f, out qui);
                    if (hi > h) { h = hi; nom = qui; }
                }
                if (h < 0.3f) continue;
                cases++;
                string liste;
                parObjet.TryGetValue(nom, out liste);
                parObjet[nom] = liste + " (" + cx + "," + cz + ":" + h.ToString("0.0") + ")";
            }
        sb.AppendLine("  " + cases + " cases touchées");
        foreach (KeyValuePair<string, string> o in parObjet) sb.AppendLine("  " + o.Key + " :" + o.Value);
        sb.AppendLine();
        sb.AppendLine("Coupe en travers du pied de colline, de x 1170 à 1230 (pas de 5), pour z de 100 à 204 (pas de 8) :");
        for (int z = 100; z <= 204; z += 8)
        {
            StringBuilder ligne = new StringBuilder("  z " + z + " :");
            for (int x = 1170; x <= 1230; x += 5)
            {
                string qui;
                ligne.Append(" " + Hauteur(triangles, x, z, out qui).ToString("0.0"));
            }
            sb.AppendLine(ligne.ToString());
        }
    }

    /// <summary>Emprise dans le monde, calculée depuis le maillage (celle du rendu n'est pas tenue à jour tant que l'objet est éteint).</summary>
    static Bounds Emprise(MeshFilter mf)
    {
        Bounds local = mf.sharedMesh.bounds;
        Matrix4x4 m = mf.transform.localToWorldMatrix;
        Bounds b = new Bounds(m.MultiplyPoint3x4(local.center), Vector3.zero);
        for (int i = 0; i < 8; i++)
            b.Encapsulate(m.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))));
        return b;
    }

    static void Troncons(StringBuilder sb, int zDebut, int n, System.Func<int, bool> dedans, System.Func<int, string> detail)
    {
        int debut = -1;
        for (int k = 0; k <= n; k++)
        {
            bool d = k < n && dedans(k);
            if (d && debut < 0) debut = k;
            if (!d && debut >= 0)
            {
                int milieu = (debut + k - 1) / 2;
                sb.AppendLine("  de z " + (zDebut + debut) + " à z " + (zDebut + k - 1) + " (" + (k - debut) + " de long) " + detail(milieu));
                debut = -1;
            }
        }
    }

    /// <summary>Hauteur du relief à la verticale d'un point : la plus haute des surfaces du décor, zéro s'il n'y en a pas.</summary>
    static float Hauteur(List<Triangle> triangles, float x, float z, out string nom)
    {
        float h = 0f;
        nom = "";
        foreach (Triangle t in triangles)
        {
            if (z < Mathf.Min(t.a.z, t.b.z, t.c.z) || z > Mathf.Max(t.a.z, t.b.z, t.c.z)) continue;
            float d = (t.b.z - t.c.z) * (t.a.x - t.c.x) + (t.c.x - t.b.x) * (t.a.z - t.c.z);
            if (Mathf.Abs(d) < 1e-6f) continue;
            float u = ((t.b.z - t.c.z) * (x - t.c.x) + (t.c.x - t.b.x) * (z - t.c.z)) / d;
            float v = ((t.c.z - t.a.z) * (x - t.c.x) + (t.a.x - t.c.x) * (z - t.c.z)) / d;
            float w = 1f - u - v;
            if (u < 0f || v < 0f || w < 0f) continue;
            float y = u * t.a.y + v * t.b.y + w * t.c.y;
            if (y > h) { h = y; nom = t.nom; }
        }
        return h;
    }

    static void Ecrire(StringBuilder sb)
    {
        string dossier = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs"));
        Directory.CreateDirectory(dossier);
        File.WriteAllText(Path.Combine(dossier, "relief-voie.txt"), sb.ToString());
        Debug.Log("Relief de la voie relevé : " + Path.Combine(dossier, "relief-voie.txt"));
    }
}
