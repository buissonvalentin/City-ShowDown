using System;
using System.Collections.Generic;
using System.Text;

namespace ProjectRoquesAndBuiBui
{
    public enum PhaseDeDuel { Salon, EnJeu, Terminee, Rompue }

    /// <summary>Un maire du salon, tel que tous les joueurs le voient.</summary>
    public class JoueurDeDuel
    {
        public int Numero;
        public string Nom = "";
        public bool Present = true;
        /// <summary>A coché « Accélérer ×2 ».</summary>
        public bool VeutAccelerer;
        /// <summary>A déjà joué sa pause tactique.</summary>
        public bool JokerUtilise;
        /// <summary>Le dernier résumé connu de sa ville (null avant le premier mois).</summary>
        public ResumeMensuel Resume;
    }

    /// <summary>
    /// Une partie en duel, vue d'un joueur : le salon, le départ, les résumés mensuels qui montent vers l'hôte et les
    /// verdicts de la région qui en redescendent, le vote d'accélération et les pauses tactiques.
    /// L'hôte ne fait autorité que sur trois choses : l'attribution des jalons, les prix de la bourse (avec les parts
    /// migratoires) et le rythme commun. Chaque ville tourne chez son joueur.
    /// Tout passe par <see cref="Pomper"/>, à appeler régulièrement depuis le fil principal.
    /// </summary>
    public class SessionDuel
    {
        readonly ITransportDuel transport;
        readonly List<JoueurDeDuel> joueurs = new List<JoueurDeDuel>();
        Region region;
        int tourJuge;

        public bool EstHote { get { return transport.EstHote; } }
        public PhaseDeDuel Phase { get; private set; }
        /// <summary>Mon numéro dans le salon : 0 pour l'hôte, -1 tant que l'hôte ne m'a pas accueilli.</summary>
        public int MonNumero { get; private set; }
        public string MonNom { get; private set; }
        public int Graine { get; private set; }
        public ModeDeJeu Mode { get; private set; }
        /// <summary>Vitesse commune : 1, ou 2 quand tous les maires présents l'ont demandé.</summary>
        public int Vitesse { get; private set; }
        public VerdictRegional DernierVerdict { get; private set; }
        public List<JoueurDeDuel> Joueurs { get { return joueurs; } }
        /// <summary>Pourquoi l'hôte nous a refusés, ou pourquoi la liaison est tombée.</summary>
        public string Motif { get; private set; }

        /// <summary>La partie est lancée : même graine et même mode pour tous.</summary>
        public event Action Depart;
        public event Action<VerdictRegional> Verdict;
        /// <summary>Une pause tactique commence : qui l'a demandée, et pour combien de secondes.</summary>
        public event Action<JoueurDeDuel, int> PauseTactique;
        /// <summary>Quelque chose a changé dans le salon (arrivée, départ, vote, vitesse).</summary>
        public event Action Change;

        SessionDuel(ITransportDuel transport, string nom)
        {
            this.transport = transport;
            MonNom = Trame.Proteger(nom);
            if (MonNom.Length == 0) MonNom = "Maire";
            Vitesse = 1;
            Mode = ModeDeJeu.ContreLaMontre;
            MonNumero = -1;
        }

        /// <summary>Ouvre un salon sur ce transport.</summary>
        public static SessionDuel Heberger(ITransportDuel transport, string nom, ModeDeJeu mode, int graine)
        {
            SessionDuel s = new SessionDuel(transport, nom) { MonNumero = 0, Mode = mode, Graine = graine };
            s.joueurs.Add(new JoueurDeDuel { Numero = 0, Nom = s.MonNom });
            return s;
        }

        /// <summary>Rejoint le salon au bout de ce transport : le bonjour part tout de suite.</summary>
        public static SessionDuel Rejoindre(ITransportDuel transport, string nom)
        {
            SessionDuel s = new SessionDuel(transport, nom);
            transport.Envoyer(0, "BONJOUR|" + s.MonNom);
            return s;
        }

        public JoueurDeDuel Joueur(int numero)
        {
            foreach (JoueurDeDuel j in joueurs) if (j.Numero == numero) return j;
            return null;
        }

        public JoueurDeDuel Moi { get { return Joueur(MonNumero); } }

        public int NombreDePresents
        {
            get
            {
                int n = 0;
                foreach (JoueurDeDuel j in joueurs) if (j.Present) n++;
                return n;
            }
        }

        /// <summary>Les maires encore en lice, du meilleur score au moins bon (d'après leurs derniers résumés).</summary>
        public List<JoueurDeDuel> Classement()
        {
            List<JoueurDeDuel> liste = new List<JoueurDeDuel>(joueurs);
            liste.Sort((a, b) =>
            {
                int sa = a.Resume != null ? a.Resume.Score : 0, sb = b.Resume != null ? b.Resume.Score : 0;
                return sa != sb ? sb.CompareTo(sa) : a.Numero.CompareTo(b.Numero);
            });
            return liste;
        }

        /// <summary>Vrai quand tous les maires présents ont rendu leur score final.</summary>
        public bool TousOntFini
        {
            get
            {
                foreach (JoueurDeDuel j in joueurs)
                    if (j.Present && (j.Resume == null || !j.Resume.Termine)) return false;
                return joueurs.Count > 0;
            }
        }

        void Signaler()
        {
            Action a = Change;
            if (a != null) a();
        }

        #region Actions du joueur

        /// <summary>L'hôte change le mode tant que la partie n'est pas lancée.</summary>
        public void ChoisirLeMode(ModeDeJeu mode)
        {
            if (!EstHote || Phase != PhaseDeDuel.Salon) return;
            Mode = mode;
            DiffuserLeSalon();
        }

        /// <summary>L'hôte lance la partie pour tout le salon.</summary>
        public bool Lancer()
        {
            if (!EstHote || Phase != PhaseDeDuel.Salon) return false;
            region = new Region(Graine, ConfigPartie.Pour(Mode).NombreDeTours);
            Phase = PhaseDeDuel.EnJeu;
            transport.Envoyer(-1, "DEPART|" + Graine + ";" + (int)Mode);
            Action a = Depart;
            if (a != null) a();
            Signaler();
            return true;
        }

        /// <summary>Envoie le résumé du mois de ma ville à la région.</summary>
        public void EnvoyerLeResume(ResumeMensuel resume)
        {
            if (Phase != PhaseDeDuel.EnJeu && Phase != PhaseDeDuel.Terminee) return;
            resume.Joueur = MonNumero;
            resume.Nom = MonNom;
            if (EstHote) RecevoirUnResume(resume);
            else transport.Envoyer(0, "RESUME|" + resume.Ecrire());
        }

        /// <summary>Coche ou décoche « Accélérer ×2 » : la vitesse ne change que si tous les présents sont d'accord.</summary>
        public void Voter(bool accelerer)
        {
            if (Phase != PhaseDeDuel.EnJeu) return;
            if (EstHote) { Moi.VeutAccelerer = accelerer; DiffuserLEtat(); }
            else transport.Envoyer(0, "VOTE|" + (accelerer ? "1" : "0"));
        }

        /// <summary>Joue ma pause tactique : une seule par mandat. La demande part à l'hôte, qui l'accorde à tous.</summary>
        public void DemanderLaPause()
        {
            if (Phase != PhaseDeDuel.EnJeu) return;
            if (EstHote) AccorderLaPause(Moi);
            else transport.Envoyer(0, "PAUSE|");
        }

        public void Quitter()
        {
            transport.Fermer();
            if (Phase != PhaseDeDuel.Terminee) Phase = PhaseDeDuel.Rompue;
        }

        #endregion

        #region Réseau

        /// <summary>Traite tout ce qui est arrivé depuis le dernier appel.</summary>
        public void Pomper()
        {
            EvenementReseau e;
            int garde = 0;
            while (garde++ < 500 && transport.Lire(out e))
            {
                if (e.Type == TypeEvenementReseau.Deconnexion) Deconnexion(e.Pair);
                else if (e.Type == TypeEvenementReseau.Message) Message(e.Pair, e.Message);
            }
        }

        void Deconnexion(int pair)
        {
            if (EstHote)
            {
                JoueurDeDuel j = Joueur(pair);
                if (j == null) return;
                if (Phase == PhaseDeDuel.Salon) joueurs.Remove(j);
                else j.Present = false;
                if (Phase == PhaseDeDuel.Salon) DiffuserLeSalon(); else { DiffuserLEtat(); JugerSiPossible(); }
                Signaler();
            }
            else if (Phase != PhaseDeDuel.Terminee)
            {
                // Sans hôte, plus de région : chacun finit son mandat de son côté.
                if (Motif == null) Motif = Phase == PhaseDeDuel.Salon ? "L'hôte a fermé le salon." : "La liaison avec l'hôte est rompue : la partie continue sans la région.";
                Phase = PhaseDeDuel.Rompue;
                Vitesse = 1;
                Signaler();
            }
        }

        void Message(int pair, string message)
        {
            int barre = message.IndexOf('|');
            if (barre <= 0) return;
            string type = message.Substring(0, barre), corps = message.Substring(barre + 1);
            if (EstHote) MessageRecuParLHote(pair, type, corps);
            else MessageRecuParLInvite(type, corps);
        }

        void MessageRecuParLHote(int pair, string type, string corps)
        {
            JoueurDeDuel j = Joueur(pair);
            switch (type)
            {
                case "BONJOUR":
                    if (j != null) return;
                    if (Phase != PhaseDeDuel.Salon) { Refuser(pair, "La partie est déjà lancée."); return; }
                    if (joueurs.Count >= Equilibrage.JoueursMaxEnDuel) { Refuser(pair, "Le salon est complet."); return; }
                    string nom = Trame.Proteger(corps);
                    if (nom.Length == 0) nom = "Maire " + (pair + 1);
                    joueurs.Add(new JoueurDeDuel { Numero = pair, Nom = nom });
                    transport.Envoyer(pair, "BIENVENUE|" + pair);
                    DiffuserLeSalon();
                    Signaler();
                    break;
                case "RESUME":
                    if (j == null) return;
                    ResumeMensuel r = ResumeMensuel.Lire(corps);
                    if (r == null) return;
                    // L'invité ne décide ni de son numéro ni de son nom.
                    r.Joueur = j.Numero;
                    r.Nom = j.Nom;
                    RecevoirUnResume(r);
                    break;
                case "VOTE":
                    if (j == null) return;
                    j.VeutAccelerer = corps == "1";
                    DiffuserLEtat();
                    break;
                case "PAUSE":
                    if (j != null) AccorderLaPause(j);
                    break;
            }
        }

        void Refuser(int pair, string motif)
        {
            transport.Envoyer(pair, "REFUS|" + motif);
            transport.Couper(pair);
        }

        void MessageRecuParLInvite(string type, string corps)
        {
            string[] c = corps.Split(';');
            try
            {
                switch (type)
                {
                    case "BIENVENUE":
                        MonNumero = int.Parse(corps);
                        Signaler();
                        break;
                    case "REFUS":
                        Motif = corps;
                        Phase = PhaseDeDuel.Rompue;
                        Signaler();
                        break;
                    case "SALON":
                        Graine = int.Parse(c[0]);
                        Mode = (ModeDeJeu)int.Parse(c[1]);
                        LireLesJoueurs(c.Length > 2 ? c[2] : "");
                        Signaler();
                        break;
                    case "DEPART":
                        Graine = int.Parse(c[0]);
                        Mode = (ModeDeJeu)int.Parse(c[1]);
                        Phase = PhaseDeDuel.EnJeu;
                        Action depart = Depart;
                        if (depart != null) depart();
                        Signaler();
                        break;
                    case "ETAT":
                        Vitesse = int.Parse(c[0]) >= 2 ? 2 : 1;
                        LireLesJoueurs(c.Length > 1 ? c[1] : "");
                        Signaler();
                        break;
                    case "VERDICT":
                        VerdictRegional v = VerdictRegional.Lire(corps);
                        if (v != null) RetenirLeVerdict(v);
                        break;
                    case "PAUSE":
                        JoueurDeDuel qui = Joueur(int.Parse(c[0]));
                        if (qui != null) LancerLaPause(qui, int.Parse(c[1]));
                        break;
                }
            }
            catch (FormatException) { }
            catch (IndexOutOfRangeException) { }
            catch (OverflowException) { }
        }

        /// <summary>« numero:nom:present:vote:joker », séparés par des virgules.</summary>
        string EcrireLesJoueurs()
        {
            StringBuilder sb = new StringBuilder();
            foreach (JoueurDeDuel j in joueurs)
            {
                if (sb.Length > 0) sb.Append(',');
                sb.Append(j.Numero).Append(':').Append(Trame.Proteger(j.Nom)).Append(':').Append(j.Present ? 1 : 0).Append(':').Append(j.VeutAccelerer ? 1 : 0).Append(':').Append(j.JokerUtilise ? 1 : 0);
            }
            return sb.ToString();
        }

        void LireLesJoueurs(string texte)
        {
            List<JoueurDeDuel> lus = new List<JoueurDeDuel>();
            if (texte.Length > 0)
                foreach (string morceau in texte.Split(','))
                {
                    string[] p = morceau.Split(':');
                    if (p.Length < 5) continue;
                    int numero = int.Parse(p[0]);
                    JoueurDeDuel j = Joueur(numero) ?? new JoueurDeDuel { Numero = numero };
                    j.Nom = p[1]; j.Present = p[2] == "1"; j.VeutAccelerer = p[3] == "1"; j.JokerUtilise = p[4] == "1";
                    lus.Add(j);
                }
            joueurs.Clear();
            joueurs.AddRange(lus);
        }

        void DiffuserLeSalon()
        {
            transport.Envoyer(-1, "SALON|" + Graine + ";" + (int)Mode + ";" + EcrireLesJoueurs());
            Signaler();
        }

        /// <summary>L'hôte recalcule la vitesse commune et dit à tous où en est le salon.</summary>
        void DiffuserLEtat()
        {
            bool tous = true;
            int presents = 0;
            foreach (JoueurDeDuel j in joueurs)
                if (j.Present) { presents++; if (!j.VeutAccelerer) tous = false; }
            Vitesse = tous && presents > 0 ? 2 : 1;
            transport.Envoyer(-1, "ETAT|" + Vitesse + ";" + EcrireLesJoueurs());
            Signaler();
        }

        void AccorderLaPause(JoueurDeDuel j)
        {
            if (j == null || j.JokerUtilise || Phase != PhaseDeDuel.EnJeu) return;
            j.JokerUtilise = true;
            transport.Envoyer(-1, "ETAT|" + Vitesse + ";" + EcrireLesJoueurs());
            transport.Envoyer(-1, "PAUSE|" + j.Numero + ";" + Equilibrage.SecondesDePauseTactique);
            LancerLaPause(j, Equilibrage.SecondesDePauseTactique);
        }

        void LancerLaPause(JoueurDeDuel j, int secondes)
        {
            j.JokerUtilise = true;
            Action<JoueurDeDuel, int> a = PauseTactique;
            if (a != null) a(j, secondes);
            Signaler();
        }

        #endregion

        #region La région, chez l'hôte

        void RecevoirUnResume(ResumeMensuel r)
        {
            JoueurDeDuel j = Joueur(r.Joueur);
            if (j == null) return;
            // Un résumé plus ancien que le dernier connu est un retardataire : on ne recule pas.
            if (j.Resume != null && r.Tour < j.Resume.Tour && !r.Termine) return;
            j.Resume = r;
            JugerSiPossible();
        }

        /// <summary>
        /// La région juge un mois dès que tous les maires présents l'ont résumé. Un retardataire ne bloque pas les
        /// autres : au-delà de deux mois d'écart, on juge avec son dernier résumé connu.
        /// </summary>
        void JugerSiPossible()
        {
            if (!EstHote || region == null) return;
            for (int garde = 0; garde < 200; garde++)
            {
                int plusLent = int.MaxValue, plusRapide = 0;
                List<ResumeMensuel> villes = new List<ResumeMensuel>();
                foreach (JoueurDeDuel j in joueurs)
                {
                    if (j.Resume == null) { if (j.Present) plusLent = 0; continue; }
                    villes.Add(j.Resume);
                    if (!j.Present || j.Resume.Termine) continue;
                    plusLent = Math.Min(plusLent, j.Resume.Tour);
                    plusRapide = Math.Max(plusRapide, j.Resume.Tour);
                }
                if (plusLent == int.MaxValue) plusLent = plusRapide = tourJuge + 1;
                bool tousPrets = plusLent > tourJuge;
                bool tropDEcart = plusRapide - tourJuge > 2;
                if (!tousPrets && !tropDEcart) break;
                tourJuge = tousPrets ? plusLent : tourJuge + 1;
                VerdictRegional v = region.Juger(tourJuge, villes);
                transport.Envoyer(-1, "VERDICT|" + v.Ecrire());
                RetenirLeVerdict(v);
                if (TousOntFini) break;
            }
        }

        void RetenirLeVerdict(VerdictRegional v)
        {
            DernierVerdict = v;
            foreach (ResumeMensuel r in v.Villes)
            {
                JoueurDeDuel j = Joueur(r.Joueur);
                if (j == null) { j = new JoueurDeDuel { Numero = r.Joueur, Nom = r.Nom }; joueurs.Add(j); }
                j.Resume = r;
            }
            if (Phase == PhaseDeDuel.EnJeu && TousOntFini) Phase = PhaseDeDuel.Terminee;
            Action<VerdictRegional> a = Verdict;
            if (a != null) a(v);
            Signaler();
        }

        #endregion
    }
}
