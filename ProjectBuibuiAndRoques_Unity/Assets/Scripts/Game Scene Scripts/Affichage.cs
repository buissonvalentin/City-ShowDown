using Assets.Scripts.Others;
using UnityEngine;

/// <summary>
/// Plein écran ou fenêtre. Le choix est gardé dans les réglages du joueur ; il se change dans les
/// paramètres ou avec la touche F11, à tout moment.
/// </summary>
public static class Affichage
{
    static Settings Reglages
    {
        get
        {
            Manager manager = Object.FindObjectOfType<Manager>();
            return manager != null ? manager.Settings : null;
        }
    }

    public static bool PleinEcran
    {
        get
        {
            Settings reglages = Reglages;
            return reglages != null ? reglages.pleinEcran : Screen.fullScreen;
        }
    }

    public static void Appliquer(bool pleinEcran)
    {
        // En fenêtre comme en plein écran, currentResolution est la définition du bureau.
        Resolution bureau = Screen.currentResolution;
        if (pleinEcran)
            Screen.SetResolution(bureau.width, bureau.height, FullScreenMode.FullScreenWindow);
        else
        {
            // Une fenêtre 16/9 qui laisse voir le bureau autour.
            int largeur = Mathf.Min(1600, Mathf.RoundToInt(bureau.width * 0.85f));
            Screen.SetResolution(largeur, Mathf.RoundToInt(largeur * 9f / 16f), FullScreenMode.Windowed);
        }
    }

    /// <summary>Qualité graphique, synchronisation verticale et lissage des contours : appliqués au lancement et à chaque changement.</summary>
    public static void AppliquerLesReglages(Settings reglages)
    {
        if (reglages == null) return;
        int niveau = Mathf.Clamp(reglages.quality, 0, QualitySettings.names.Length - 1);
        if (QualitySettings.GetQualityLevel() != niveau) QualitySettings.SetQualityLevel(niveau, true);
        // Le niveau de qualité apporte ses propres valeurs : celles du joueur passent après.
        QualitySettings.vSyncCount = reglages.vsync != 0 ? 1 : 0;
        Application.targetFrameRate = reglages.vsync != 0 ? -1 : 144;
        QualitySettings.antiAliasing = reglages.lissage;
    }

    /// <summary>Passe de l'un à l'autre et enregistre le choix.</summary>
    public static void Basculer()
    {
        Settings reglages = Reglages;
        bool pleinEcran = reglages != null ? !reglages.pleinEcran : !Screen.fullScreen;
        if (reglages != null) reglages.pleinEcran = pleinEcran;
        Appliquer(pleinEcran);
        if (reglages != null) SavesManager.SaveSettings();
    }
}
