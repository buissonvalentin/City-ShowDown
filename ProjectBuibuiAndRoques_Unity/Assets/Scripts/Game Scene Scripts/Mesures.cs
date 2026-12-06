using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Unity.Profiling;

/// <summary>
/// Chronomètres des essais automatiques : le temps que chaque système du jeu prend par image, et ce que
/// l'affichage dessine. Éteints en jeu normal (un test de booléen par appel).
/// </summary>
public static class Mesures
{
    public static bool Actives;

    static readonly Dictionary<string, long> tics = new Dictionary<string, long>();
    static readonly List<ProfilerRecorder> releves = new List<ProfilerRecorder>();
    static readonly List<string> nomsDesReleves = new List<string>();
    static readonly List<double> sommes = new List<double>();
    static int images;

    // Compteurs de l'affichage, puis grands postes du moteur (en nanosecondes).
    static readonly string[] Compteurs = { "Draw Calls Count", "Batches Count", "SetPass Calls Count", "Triangles Count", "Vertices Count", "Shadow Casters Count", "Visible Skinned Meshes Count",
        "Dynamic Batched Draw Calls Count", "Dynamic Batches Count", "Static Batched Draw Calls Count", "Static Batches Count", "Instanced Batched Draw Calls Count", "Instanced Batches Count" };
    static readonly string[] Postes =
    {
        "PlayerLoop", "Camera.Render", "Culling", "Shadows.RenderShadowMap", "Drawing", "Render.OpaqueGeometry", "Render.TransparentGeometry",
        "Camera.ImageEffects", "Gfx.WaitForPresentOnGfxThread", "Gfx.PresentFrame", "BehaviourUpdate", "LateBehaviourUpdate", "FixedBehaviourUpdate",
        "Physics.Processing", "Physics.Simulate", "Physics.SyncColliderTransform", "Animators.Update", "Director.Update", "ParticleSystem.Update",
        "UGUI.Rendering.UpdateBatches", "Canvas.SendWillRenderCanvases", "Canvas.BuildBatch", "UI.Rendering.RenderOverlays", "GC.Collect", "AudioManager.Update",
    };

    public static long Debut()
    {
        return Actives ? Stopwatch.GetTimestamp() : 0L;
    }

    public static void Fin(string quoi, long debut)
    {
        if (!Actives) return;
        long duree = Stopwatch.GetTimestamp() - debut, total;
        tics.TryGetValue(quoi, out total);
        tics[quoi] = total + duree;
    }

    /// <summary>Remet les chronomètres à zéro et ouvre les relevés du moteur.</summary>
    public static void Ouvrir()
    {
        Fermer();
        tics.Clear();
        images = 0;
        foreach (string nom in Compteurs) Ajouter(ProfilerCategory.Render, nom);
        foreach (string nom in Postes) Ajouter(ProfilerCategory.Internal, nom);
        Actives = true;
    }

    static void Ajouter(ProfilerCategory categorie, string nom)
    {
        ProfilerRecorder r = ProfilerRecorder.StartNew(categorie, nom);
        if (!r.Valid) { r.Dispose(); return; }
        releves.Add(r);
        nomsDesReleves.Add(nom);
        sommes.Add(0.0);
    }

    /// <summary>À appeler une fois par image mesurée.</summary>
    public static void Relever()
    {
        if (!Actives) return;
        images++;
        for (int i = 0; i < releves.Count; i++) sommes[i] += releves[i].LastValue;
    }

    public static void Fermer()
    {
        Actives = false;
        foreach (ProfilerRecorder r in releves) r.Dispose();
        releves.Clear();
        nomsDesReleves.Clear();
        sommes.Clear();
    }

    /// <summary>Moyennes par image : les systèmes du jeu, puis les relevés du moteur.</summary>
    public static string Bilan()
    {
        StringBuilder sb = new StringBuilder();
        int n = System.Math.Max(1, images);
        List<KeyValuePair<string, long>> tries = new List<KeyValuePair<string, long>>(tics);
        tries.Sort((a, b) => b.Value.CompareTo(a.Value));
        double scripts = 0;
        foreach (KeyValuePair<string, long> t in tries)
        {
            double ms = t.Value * 1000.0 / Stopwatch.Frequency / n;
            // Un libellé « système : partie » détaille un système déjà compté : il n'entre pas dans le total.
            bool detail = t.Key.Contains(" : ");
            if (!detail) scripts += ms;
            sb.AppendLine((detail ? "    " : "  ") + t.Key + " : " + ms.ToString("0.00") + " ms par image");
        }
        sb.AppendLine("  total des systèmes du jeu mesurés : " + scripts.ToString("0.00") + " ms par image, sur " + images + " images");
        for (int i = 0; i < nomsDesReleves.Count; i++)
        {
            double moyenne = sommes[i] / n;
            bool compteur = System.Array.IndexOf(Compteurs, nomsDesReleves[i]) >= 0;
            if (moyenne <= 0.0) continue;
            sb.AppendLine("  moteur — " + nomsDesReleves[i] + " : " + (compteur ? moyenne.ToString("0") : (moyenne / 1000000.0).ToString("0.00") + " ms"));
        }
        return sb.ToString();
    }
}
