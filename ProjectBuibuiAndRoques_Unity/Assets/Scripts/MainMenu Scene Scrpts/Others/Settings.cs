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

    public Settings()
    {
        // Réglages d'un premier lancement (clavier AZERTY : ZQSD pour déplacer la caméra).
        shortcutKeyDelete = KeyCode.X;
        shortcutKeyRotate = KeyCode.R;
        shortcutKeyForward = KeyCode.Z;
        shortcutKeyBackward = KeyCode.S;
        shortcutKeyRight = KeyCode.D;
        shortcutKeyLeft = KeyCode.Q;
        moveSensibility = 2.5f;
        orientationSensibility = 2.2f;
        musiqueVolume = 100;
        noiseVolume = 50;
        vsync = 1;
        quality = 3;
    }
}
