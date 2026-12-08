using UnityEngine;

/// <summary>
/// Les fenêtres d'un modèle de bâtiment, relevées une fois pour toutes par l'outil « Relever les fenêtres » :
/// un maillage qui recouvre chaque vitre du modèle, là où elle est dessinée, et les textures qui les portent
/// (une par sous-maillage ; aucune pour les vitres d'une seule teinte). La nuit, <see cref="LumieresDeNuit"/>
/// le pose sur le bâtiment : ce sont ses vraies fenêtres qui s'allument, pas des rectangles au hasard.
/// </summary>
public class FenetresDeNuit : ScriptableObject
{
    public Mesh maillage;
    public Texture2D[] textures;
    public int fenetres;

    /// <summary>Nom de fichier (dossier Resources/Fenetres) du relevé d'un aménagement du catalogue.</summary>
    public static string Cle(string nom)
    {
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (char c in nom ?? "") sb.Append(char.IsLetterOrDigit(c) && c < 128 ? c : '_');
        return sb.ToString();
    }
}
