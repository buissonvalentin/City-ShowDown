using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Le jeu lit les touches par leur emplacement sur le clavier (réglage « Use Physical Keys ») : les raccourcis
/// tombent sous les mêmes doigts en AZERTY comme en QWERTY. Cette classe dit quelle lettre est gravée sur une
/// touche avec la disposition du joueur, pour l'afficher, et retrouve la touche qui porte une lettre donnée.
/// </summary>
public static class Touches
{
    // Codes matériels des touches, par emplacement (ceux d'un clavier américain).
    static readonly Dictionary<KeyCode, uint> Codes = new Dictionary<KeyCode, uint>
    {
        { KeyCode.Q, 16 }, { KeyCode.W, 17 }, { KeyCode.E, 18 }, { KeyCode.R, 19 }, { KeyCode.T, 20 }, { KeyCode.Y, 21 }, { KeyCode.U, 22 },
        { KeyCode.I, 23 }, { KeyCode.O, 24 }, { KeyCode.P, 25 }, { KeyCode.A, 30 }, { KeyCode.S, 31 }, { KeyCode.D, 32 }, { KeyCode.F, 33 },
        { KeyCode.G, 34 }, { KeyCode.H, 35 }, { KeyCode.J, 36 }, { KeyCode.K, 37 }, { KeyCode.L, 38 }, { KeyCode.Z, 44 }, { KeyCode.X, 45 },
        { KeyCode.C, 46 }, { KeyCode.V, 47 }, { KeyCode.B, 48 }, { KeyCode.N, 49 }, { KeyCode.M, 50 }, { KeyCode.Semicolon, 39 },
        { KeyCode.Comma, 51 }, { KeyCode.Period, 52 }, { KeyCode.Slash, 53 }, { KeyCode.Quote, 40 }, { KeyCode.LeftBracket, 26 },
        { KeyCode.RightBracket, 27 }, { KeyCode.BackQuote, 41 }, { KeyCode.Minus, 12 }, { KeyCode.Equals, 13 }, { KeyCode.Backslash, 43 },
    };

    static readonly Dictionary<KeyCode, string> Francais = new Dictionary<KeyCode, string>
    {
        { KeyCode.Space, "Espace" }, { KeyCode.Return, "Entrée" }, { KeyCode.Tab, "Tab" }, { KeyCode.Backspace, "Retour arrière" },
        { KeyCode.Delete, "Suppr" }, { KeyCode.LeftShift, "Maj gauche" }, { KeyCode.RightShift, "Maj droite" },
        { KeyCode.LeftControl, "Ctrl gauche" }, { KeyCode.RightControl, "Ctrl droite" }, { KeyCode.LeftAlt, "Alt" }, { KeyCode.RightAlt, "Alt Gr" },
        { KeyCode.UpArrow, "Flèche haut" }, { KeyCode.DownArrow, "Flèche bas" }, { KeyCode.LeftArrow, "Flèche gauche" }, { KeyCode.RightArrow, "Flèche droite" },
    };

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [DllImport("user32.dll")]
    static extern uint MapVirtualKey(uint code, uint type);
#endif

    static readonly Dictionary<KeyCode, string> cache = new Dictionary<KeyCode, string>();

    /// <summary>Ce qui est écrit sur la touche, avec la disposition du clavier du joueur.</summary>
    public static string Nom(KeyCode touche)
    {
        string nom;
        if (cache.TryGetValue(touche, out nom)) return nom;
        nom = null;
        uint code;
        if (Codes.TryGetValue(touche, out code))
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            try
            {
                uint virtuelle = MapVirtualKey(code, 1);
                uint lettre = virtuelle != 0 ? MapVirtualKey(virtuelle, 2) & 0x7FFF : 0;
                if (lettre > 32) nom = char.ToUpperInvariant((char)lettre).ToString();
            }
            catch (System.Exception) { }
#endif
        }
        if (nom == null && !Francais.TryGetValue(touche, out nom))
        {
            nom = touche.ToString();
            if (nom.StartsWith("Alpha")) nom = nom.Substring(5);
            else if (nom.StartsWith("Keypad")) nom = "Pavé " + nom.Substring(6);
        }
        cache[touche] = nom;
        return nom;
    }

    /// <summary>La touche qui porte cette lettre sur le clavier du joueur (Ctrl + Z doit rester sur le Z gravé).</summary>
    public static KeyCode PourLettre(char lettre)
    {
        string voulue = char.ToUpperInvariant(lettre).ToString();
        for (KeyCode k = KeyCode.A; k <= KeyCode.Z; k++)
            if (Nom(k) == voulue) return k;
        return KeyCode.A + (char.ToUpperInvariant(lettre) - 'A');
    }
}
