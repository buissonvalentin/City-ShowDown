using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Settings
{
    public KeyCode shortcutKeyDelete;
    public KeyCode shortcutKeyRotate;
    public KeyCode shortcutKeyForward;
    public KeyCode shortcutKeyBackward;
    public KeyCode shortcutKeyRight;
    public KeyCode shortcutKeyLeft;
    
    public float moveSensibility;
    public float orientationSensibility;
    public int musiqueVolume;
    public int noiseVolume;
    public int vsync;
    public int quality;
    /// <summary>Plein écran (vrai) ou fenêtre (faux). Se change dans les paramètres ou avec F11.</summary>
    public bool pleinEcran = true;
    /// <summary>Lissage des contours (anticrénelage) : 0, 2, 4 ou 8 échantillons.</summary>
    public int lissage = 4;
    /// <summary>Version des réglages : avant la 2, les touches de déplacement étaient notées pour un clavier AZERTY lu par lettres.</summary>
    public int version;

    public Settings()
    {
        // Réglages d'un premier lancement. Les touches sont des emplacements : W, A, S, D sur un clavier américain,
        // donc Z, Q, S, D sur un clavier français.
        shortcutKeyDelete = KeyCode.X;
        shortcutKeyRotate = KeyCode.R;
        shortcutKeyForward = KeyCode.W;
        shortcutKeyBackward = KeyCode.S;
        shortcutKeyRight = KeyCode.D;
        shortcutKeyLeft = KeyCode.A;
        moveSensibility = 2.5f;
        orientationSensibility = 2.2f;
        musiqueVolume = 100;
        noiseVolume = 50;
        vsync = 1;
        quality = 3;
    }

    /// <summary>Met à niveau des réglages enregistrés par une version précédente du jeu.</summary>
    public void MettreANiveau()
    {
        if (version >= 2) return;
        version = 2;
        // Les anciens réglages par défaut (Z et Q) visaient les lettres ; lus par emplacement, ils tombaient à côté.
        if (shortcutKeyForward == KeyCode.Z) shortcutKeyForward = KeyCode.W;
        if (shortcutKeyLeft == KeyCode.Q) shortcutKeyLeft = KeyCode.A;
        if (lissage != 0 && lissage != 2 && lissage != 4 && lissage != 8) lissage = 4;
    }
}
