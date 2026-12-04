using System.Collections;
using System.Net.Sockets;
using UnityEngine;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Le duel côté jeu : garde la session d'une scène à l'autre, la fait vivre à chaque image, lance la partie quand
/// l'hôte donne le départ, remet à la ville les verdicts de la région et tient la pause tactique.
/// Le transport est choisi ici et nulle part ailleurs : aujourd'hui la connexion directe, demain Steamworks.
/// </summary>
public class PartieDuel : MonoBehaviour
{
    static PartieDuel instance;

    public static SessionDuel Session { get; private set; }
    /// <summary>Vrai dès que l'hôte a donné le départ, et jusqu'au retour au menu.</summary>
    public static bool Lancee { get; private set; }
    /// <summary>Code du salon ouvert sur cette machine (hôte seulement).</summary>
    public static string Code { get; private set; }
    /// <summary>Vitesse imposée par une partie d'essai automatique, à la place de la vitesse commune.</summary>
    public static float? VitesseDEssai;

    static float finDeLaPause;
    public static string AuteurDeLaPause { get; private set; }
    public static bool EnPauseTactique { get { return Lancee && Time.unscaledTime < finDeLaPause; } }
    public static int SecondesDePause { get { return Mathf.Max(0, Mathf.CeilToInt(finDeLaPause - Time.unscaledTime)); } }

    // Ce que les parties d'essai rapportent.
    public static int VerdictsRecus { get; private set; }
    public static float MigrationLaPlusBasse { get; private set; }
    public static float MigrationLaPlusHaute { get; private set; }
    public static int MoisAvecEchange { get; private set; }

    static void Assurer()
    {
        if (instance != null) return;
        GameObject go = new GameObject("PartieDuel");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PartieDuel>();
    }

    /// <summary>Ouvre un salon. Rend null si tout va bien, sinon ce qui a empêché de l'ouvrir.</summary>
    public static string Heberger(string nom, ModeDeJeu mode)
    {
        Quitter();
        TransportTcp transport = null;
        // Le port habituel peut être pris par un autre salon ouvert sur la même machine : on essaie les suivants.
        for (int essai = 0; essai < 6 && transport == null; essai++)
        {
            try { transport = TransportTcp.Heberger(TransportTcp.PortParDefaut + essai); }
            catch (SocketException) { }
        }
        if (transport == null) return "Impossible d'ouvrir un salon : aucun port libre entre " + TransportTcp.PortParDefaut + " et " + (TransportTcp.PortParDefaut + 5) + ".";
        Code = CodeDeSalon.Ecrire(CodeDeSalon.AdresseLocale(), transport.Port);
        Installer(SessionDuel.Heberger(transport, nom, mode, new System.Random().Next(1, 1000000)));
        return null;
    }

    /// <summary>Rejoint un salon par son code (ou une adresse). Rend null si tout va bien, sinon ce qui a échoué.</summary>
    public static string Rejoindre(string code, string nom)
    {
        Quitter();
        string adresse;
        int port;
        if (!CodeDeSalon.Lire(code, out adresse, out port)) return "Ce code de salon n'est pas valable.";
        try
        {
            Installer(SessionDuel.Rejoindre(TransportTcp.Rejoindre(adresse, port), nom));
            return null;
        }
        catch (SocketException)
        {
            return "Personne ne répond à ce code. L'hôte a-t-il ouvert son salon ? Êtes-vous sur le même réseau ?";
        }
    }

    static void Installer(SessionDuel session)
    {
        Assurer();
        Session = session;
        Lancee = false;
        finDeLaPause = 0f;
        VerdictsRecus = 0;
        MoisAvecEchange = 0;
        MigrationLaPlusBasse = MigrationLaPlusHaute = 1f;
        session.Depart += AuDepart;
        session.Verdict += AuVerdict;
        session.PauseTactique += ALaPause;
    }

    /// <summary>Quitte le salon ou la partie : les autres maires continuent sans nous.</summary>
    public static void Quitter()
    {
        if (Session != null) Session.Quitter();
        Session = null;
        Lancee = false;
        Code = null;
        finDeLaPause = 0f;
    }

    static void AuDepart()
    {
        Lancee = true;
        // Même graine pour tous : même relief, mêmes événements, mêmes Prix du Jury.
        Manager.GraineChoisie = Session.Graine;
        if (Manager.GraineForcee != null) Manager.GraineForcee = Session.Graine;
        Manager manager = FindObjectOfType<Manager>();
        if (manager != null) manager.StartGame(ConfigPartie.Pour(Session.Mode));
    }

    static void AuVerdict(VerdictRegional verdict)
    {
        VerdictsRecus++;
        Ville ville = GameManager.VilleActive;
        if (ville == null || !Lancee) return;
        ville.RecevoirLeVerdict(verdict);
        PartRegionale part = verdict.PartDe(Session.MonNumero);
        if (part == null) return;
        MigrationLaPlusBasse = Mathf.Min(MigrationLaPlusBasse, part.Migration);
        MigrationLaPlusHaute = Mathf.Max(MigrationLaPlusHaute, part.Migration);
        if (part.Argent != 0f) MoisAvecEchange++;
    }

    static void ALaPause(JoueurDeDuel qui, int secondes)
    {
        finDeLaPause = Time.unscaledTime + secondes;
        AuteurDeLaPause = qui.Nom;
        GameManager gm = FindObjectOfType<GameManager>();
        if (gm != null) gm.Notifier("Pause tactique de " + qui.Nom + " : " + secondes + " secondes pour tout le monde. On peut construire pendant ce temps.");
    }

    /// <summary>À la fin de chaque mois, la ville envoie son résumé à la région.</summary>
    public static void ApresLeTour(Ville ville)
    {
        if (!Lancee || Session == null) return;
        Session.EnvoyerLeResume(ville.Resumer(Session.MonNumero, Session.MonNom));
    }

    void Update()
    {
        if (Session != null) Session.Pomper();
    }

    void OnApplicationQuit()
    {
        Quitter();
    }

    /// <summary>
    /// Pour les parties d'essai à deux instances : « -duel hote » ouvre un salon et lance dès que « -duel-joueurs N »
    /// maires sont là ; « -duel rejoint » se connecte à cette machine. Rend la main quand la partie est lancée.
    /// </summary>
    public static IEnumerator LancerPourEssai(string[] args, int numero, float vitesse)
    {
        int i = System.Array.IndexOf(args, "-duel");
        bool hote = args[i + 1] == "hote";
        int attendus = 2;
        int j = System.Array.IndexOf(args, "-duel-joueurs");
        if (j >= 0 && j + 1 < args.Length) int.TryParse(args[j + 1], out attendus);
        ModeDeJeu mode = System.Array.IndexOf(args, "-duel-sprint") >= 0 ? ModeDeJeu.Sprint : ModeDeJeu.ContreLaMontre;
        VitesseDEssai = vitesse;
        if (hote)
        {
            string erreur = Heberger("Essai " + numero, mode);
            if (erreur != null) { Debug.LogError(erreur); yield break; }
            float limite = Time.realtimeSinceStartup + 90f;
            while (Session.Joueurs.Count < attendus && Time.realtimeSinceStartup < limite) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            Session.Lancer();
        }
        else
        {
            string erreur = "pas encore essayé";
            for (int essai = 0; essai < 45 && erreur != null; essai++)
            {
                erreur = Rejoindre("127.0.0.1:" + TransportTcp.PortParDefaut, "Essai " + numero);
                if (erreur != null) yield return new WaitForSecondsRealtime(1f);
            }
            if (erreur != null) { Debug.LogError(erreur); yield break; }
            float limite = Time.realtimeSinceStartup + 120f;
            while (!Lancee && Time.realtimeSinceStartup < limite) yield return null;
        }
    }
}
