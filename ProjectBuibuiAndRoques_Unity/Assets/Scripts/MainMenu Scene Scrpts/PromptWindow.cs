using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PromptWindow : MonoBehaviour
{
    public Button confirmButton;
    public Button cancelButton;
    public Text titleText;
    public Text contentText;

    public delegate void PromptWindowAction();

    PromptWindowAction confirm;
    PromptWindowAction cancel;

    // Start is called before the first frame update
    void Start()
    {
        confirmButton.onClick.AddListener(() =>
        {
            gameObject.SetActive(false);
            confirm();
            ClearAction();
        });

        cancelButton.onClick.AddListener(() =>
        {
            gameObject.SetActive(false);
            cancel();
            ClearAction();
        });
    }

    public void OpenPrompt(PromptWindowAction confirmAction, PromptWindowAction cancelAction, string title, string content)
    {
        Habiller();
        gameObject.SetActive(true);
        titleText.text = title;
        contentText.text = content;
        confirm += confirmAction;
        cancel += cancelAction;
    }

    bool habille;

    /// <summary>La fenêtre de 2019 était sombre : elle prend le papier et l'encre du carnet.</summary>
    void Habiller()
    {
        if (habille) return;
        habille = true;
        foreach (Image image in GetComponentsInChildren<Image>(true))
        {
            bool bouton = image.GetComponent<Button>() != null;
            // Un voile plein écran derrière la fenêtre reste un voile, mais clair.
            RectTransform rt = image.rectTransform;
            bool voile = !bouton && image.transform == transform && rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one;
            image.sprite = voile ? null : UiRuntime.Arrondi(bouton ? 10 : 18);
            image.type = Image.Type.Sliced;
            image.color = voile ? new Color(0.17f, 0.16f, 0.19f, 0.35f) : bouton ? UiRuntime.Accent : UiRuntime.Fond;
            if (bouton) UiRuntime.Teinter(image.GetComponent<Button>(), UiRuntime.Accent);
        }
        foreach (Text texte in GetComponentsInChildren<Text>(true)) texte.color = UiRuntime.Clair;
        UiRuntime.AppliquerPolice(transform);
    }

    void ClearAction()
    {
        foreach (Delegate d in confirm.GetInvocationList())
        {
            confirm -= (PromptWindowAction)d;
        }
        foreach (Delegate d in cancel.GetInvocationList())
        {
            cancel -= (PromptWindowAction)d;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    bool ConfirmPrompt()
    {
        return true;
    }
}
