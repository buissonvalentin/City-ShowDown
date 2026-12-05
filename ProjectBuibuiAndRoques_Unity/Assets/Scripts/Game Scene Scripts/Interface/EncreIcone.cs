using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Posé sur chaque icône de l'interface. Quand l'image montre une icône en couleur du carnet
/// (dossier Resources/IconesCarnet), elle passe par le matériau « IconeCarnet » qui garde les couleurs
/// du dessin au lieu de les multiplier par la teinte d'encre ; pour une icône d'un seul ton, le
/// matériau par défaut revient et la teinte s'applique comme avant.
/// </summary>
[RequireComponent(typeof(Image))]
public class EncreIcone : MonoBehaviour
{
    static Material materiau;
    static bool cherche;

    Image image;
    Sprite vu;
    bool pose;

    static Material Materiau
    {
        get
        {
            if (materiau == null && !cherche)
            {
                cherche = true;
                Shader s = Resources.Load<Shader>("IconeCarnet");
                if (s != null) materiau = new Material(s) { name = "IconeCarnet", hideFlags = HideFlags.HideAndDontSave };
                else Debug.LogWarning("Icônes du carnet : shader IconeCarnet introuvable, les icônes en couleur seront assombries par leur teinte.");
            }
            return materiau;
        }
    }

    void OnEnable()
    {
        image = GetComponent<Image>();
        vu = null;
        pose = false;
        Accorder();
    }

    void LateUpdate()
    {
        if (image.sprite != vu) Accorder();
    }

    void Accorder()
    {
        vu = image.sprite;
        bool couleur = BanqueInterface.EstEnCouleur(vu) && Materiau != null;
        if (couleur) { image.material = Materiau; pose = true; }
        else if (pose) { image.material = null; pose = false; }
    }
}
