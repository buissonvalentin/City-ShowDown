using UnityEngine;

/// <summary>
/// Étalonnage des couleurs de la vue de jeu, posé sur la caméra : il donne au décor 3D les tons éteints
/// et chauds d'un carnet de croquis (verts olive, ombres brunes, bords assombris), sans toucher aux
/// matériaux des modèles ni à l'interface. Les réglages sont ci-dessous ; mettre <see cref="Actif"/> à faux
/// rend les couleurs d'origine.
/// </summary>
[RequireComponent(typeof(Camera))]
public class Etalonnage : MonoBehaviour
{
    public static bool Actif = true;

    /// <summary>1 = couleurs d'origine, 0 = noir et blanc.</summary>
    public float saturation = 0.68f;
    public float contraste = 1.06f;
    /// <summary>Force du glissement des verts vifs vers l'olive.</summary>
    public float vertVersOlive = 0.30f;
    /// <summary>Assombrissement des bords de l'écran.</summary>
    public float vignette = 0.44f;
    /// <summary>Teinte générale, celle d'un papier jauni.</summary>
    public Color teinte = new Color(1.04f, 1.00f, 0.90f, 1f);
    /// <summary>Couleur des ombres ; l'alpha règle leur force.</summary>
    public Color ombres = new Color(0.20f, 0.16f, 0.12f, 0.28f);

    /// <summary>Force du contour au crayon autour des volumes (0 : aucun).</summary>
    public float trait = 0.8f;
    /// <summary>Force du trait sur les arêtes intérieures (angles de murs, bords de toits).</summary>
    public float aretes = 0.7f;
    /// <summary>Estompage des arêtes avec la distance : au loin elles se resserrent en bouillie. 0 pour ne rien estomper.</summary>
    public float estompe = 9f;
    /// <summary>Lavis : part de la couleur effacée vers le blanc du papier (croquis du menu).</summary>
    public float lavis = 0f;
    /// <summary>Force des hachures dans les zones sombres.</summary>
    public float hachures = 0.22f;
    /// <summary>Grain de papier sur toute l'image.</summary>
    public float grain = 0.07f;
    public Color crayon = new Color(0.16f, 0.15f, 0.17f, 1f);

    Material materiau;

    void Awake()
    {
        Shader shader = Resources.Load<Shader>("Etalonnage");
        if (shader == null || !shader.isSupported)
        {
            // Sans le shader, le jeu garde simplement ses couleurs d'origine.
            enabled = false;
            return;
        }
        materiau = new Material(shader);
        materiau.hideFlags = HideFlags.HideAndDontSave;
        // Le contour se lit dans la profondeur de la scène.
        GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth | DepthTextureMode.DepthNormals;
    }

    void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!Actif || materiau == null)
        {
            Graphics.Blit(source, destination);
            return;
        }
        materiau.SetFloat("_Saturation", saturation);
        materiau.SetFloat("_Contraste", contraste);
        materiau.SetFloat("_VertVersOlive", vertVersOlive);
        materiau.SetFloat("_Vignette", vignette);
        materiau.SetColor("_Teinte", teinte);
        materiau.SetColor("_Ombres", ombres);
        materiau.SetFloat("_Trait", trait);
        materiau.SetFloat("_Aretes", aretes);
        materiau.SetFloat("_Estompe", estompe);
        materiau.SetFloat("_Lavis", lavis);
        materiau.SetFloat("_Hachures", hachures);
        materiau.SetFloat("_Grain", grain);
        materiau.SetColor("_Crayon", crayon);
        Graphics.Blit(source, destination, materiau);
    }

    void OnDestroy()
    {
        if (materiau != null) Destroy(materiau);
    }
}
