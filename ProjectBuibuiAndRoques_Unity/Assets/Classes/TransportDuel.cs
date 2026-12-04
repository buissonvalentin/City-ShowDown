using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace ProjectRoquesAndBuiBui
{
    public enum TypeEvenementReseau { Connexion, Message, Deconnexion }

    public struct EvenementReseau
    {
        public TypeEvenementReseau Type;
        /// <summary>Numéro du pair : côté hôte, 1 à 3 dans l'ordre d'arrivée ; côté invité, toujours 0 (l'hôte).</summary>
        public int Pair;
        public string Message;
    }

    /// <summary>
    /// Ce dont le duel a besoin d'un réseau, et rien de plus : envoyer une ligne de texte à un pair, lire ce qui est
    /// arrivé. La connexion directe (<see cref="TransportTcp"/>) sert au développement et aux parties par code de
    /// salon ; un transport Steamworks se branchera derrière la même interface.
    /// </summary>
    public interface ITransportDuel
    {
        bool EstHote { get; }
        /// <summary>Envoie une ligne (sans retour à la ligne) à un pair ; -1 : à tous. Un invité n'écrit qu'à l'hôte.</summary>
        void Envoyer(int pair, string message);
        /// <summary>Rend le prochain événement arrivé, s'il y en a un. À appeler depuis le fil principal.</summary>
        bool Lire(out EvenementReseau evenement);
        /// <summary>Coupe un pair (salon plein, partie déjà lancée).</summary>
        void Couper(int pair);
        void Fermer();
    }

    /// <summary>
    /// Un réseau en mémoire, pour les tests : un hôte et ses invités dans le même processus, sans fil ni socket.
    /// </summary>
    public class TransportMemoire : ITransportDuel
    {
        readonly Queue<EvenementReseau> arrivees = new Queue<EvenementReseau>();
        readonly Dictionary<int, TransportMemoire> pairs = new Dictionary<int, TransportMemoire>();
        int monNumeroChezLHote;
        int prochain = 1;
        bool ferme;

        public bool EstHote { get; private set; }

        public static TransportMemoire Hote()
        {
            return new TransportMemoire { EstHote = true };
        }

        /// <summary>Un invité relié à cet hôte.</summary>
        public TransportMemoire Inviter()
        {
            TransportMemoire invite = new TransportMemoire { monNumeroChezLHote = prochain++ };
            invite.pairs[0] = this;
            pairs[invite.monNumeroChezLHote] = invite;
            arrivees.Enqueue(new EvenementReseau { Type = TypeEvenementReseau.Connexion, Pair = invite.monNumeroChezLHote });
            invite.arrivees.Enqueue(new EvenementReseau { Type = TypeEvenementReseau.Connexion, Pair = 0 });
            return invite;
        }

        public void Envoyer(int pair, string message)
        {
            if (ferme) return;
            if (!EstHote)
            {
                TransportMemoire hote;
                if (pairs.TryGetValue(0, out hote) && !hote.ferme)
                    hote.arrivees.Enqueue(new EvenementReseau { Type = TypeEvenementReseau.Message, Pair = monNumeroChezLHote, Message = message });
                return;
            }
            foreach (KeyValuePair<int, TransportMemoire> p in pairs)
                if ((pair < 0 || pair == p.Key) && !p.Value.ferme)
                    p.Value.arrivees.Enqueue(new EvenementReseau { Type = TypeEvenementReseau.Message, Pair = 0, Message = message });
        }

        public bool Lire(out EvenementReseau evenement)
        {
            if (arrivees.Count > 0) { evenement = arrivees.Dequeue(); return true; }
            evenement = default(EvenementReseau);
            return false;
        }

        public void Couper(int pair)
        {
            TransportMemoire p;
            if (!pairs.TryGetValue(pair, out p)) return;
            pairs.Remove(pair);
            p.pairs.Remove(0);
            p.arrivees.Enqueue(new EvenementReseau { Type = TypeEvenementReseau.Deconnexion, Pair = 0 });
        }

        public void Fermer()
        {
            if (ferme) return;
            ferme = true;
            foreach (KeyValuePair<int, TransportMemoire> p in pairs)
            {
                p.Value.pairs.Remove(EstHote ? 0 : monNumeroChezLHote);
                p.Value.arrivees.Enqueue(new EvenementReseau { Type = TypeEvenementReseau.Deconnexion, Pair = EstHote ? 0 : monNumeroChezLHote });
            }
            pairs.Clear();
        }
    }

    /// <summary>
    /// Connexion directe en TCP : l'hôte écoute sur un port, les invités s'y connectent avec son adresse (le « code
    /// de salon »). Les messages sont des lignes de texte. Les sockets vivent dans leurs fils ; tout ce qui en sort
    /// passe par une file que le fil principal vide avec <see cref="Lire"/>.
    /// </summary>
    public class TransportTcp : ITransportDuel
    {
        public const int PortParDefaut = 47120;

        class Lien
        {
            public TcpClient Client;
            public StreamWriter Sortie;
            public readonly object Verrou = new object();
        }

        readonly Queue<EvenementReseau> arrivees = new Queue<EvenementReseau>();
        readonly Dictionary<int, Lien> liens = new Dictionary<int, Lien>();
        TcpListener ecoute;
        int prochain = 1;
        volatile bool ferme;

        public bool EstHote { get; private set; }
        /// <summary>Port réellement écouté par l'hôte.</summary>
        public int Port { get; private set; }

        TransportTcp() { }

        /// <summary>Ouvre un salon sur ce port. Lève une SocketException si le port est pris.</summary>
        public static TransportTcp Heberger(int port)
        {
            TransportTcp t = new TransportTcp { EstHote = true };
            t.ecoute = new TcpListener(IPAddress.Any, port);
            t.ecoute.Start();
            t.Port = ((IPEndPoint)t.ecoute.LocalEndpoint).Port;
            Thread fil = new Thread(t.Accueillir) { IsBackground = true, Name = "Duel-accueil" };
            fil.Start();
            return t;
        }

        /// <summary>Rejoint un salon. Lève une SocketException si personne ne répond.</summary>
        public static TransportTcp Rejoindre(string adresse, int port, int delaiMs = 4000)
        {
            TransportTcp t = new TransportTcp { Port = port };
            TcpClient client = new TcpClient();
            IAsyncResult tentative = client.BeginConnect(adresse, port, null, null);
            if (!tentative.AsyncWaitHandle.WaitOne(delaiMs))
            {
                client.Close();
                throw new SocketException((int)SocketError.TimedOut);
            }
            client.EndConnect(tentative);
            t.Brancher(0, client);
            return t;
        }

        void Accueillir()
        {
            while (!ferme)
            {
                TcpClient client;
                try { client = ecoute.AcceptTcpClient(); }
                catch (SocketException) { return; }
                catch (ObjectDisposedException) { return; }
                catch (InvalidOperationException) { return; }
                int numero;
                lock (liens) numero = prochain++;
                Brancher(numero, client);
            }
        }

        void Brancher(int numero, TcpClient client)
        {
            client.NoDelay = true;
            Lien lien = new Lien { Client = client, Sortie = new StreamWriter(client.GetStream(), new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" } };
            lock (liens) liens[numero] = lien;
            Deposer(new EvenementReseau { Type = TypeEvenementReseau.Connexion, Pair = numero });
            Thread fil = new Thread(() => Ecouter(numero, lien)) { IsBackground = true, Name = "Duel-pair-" + numero };
            fil.Start();
        }

        void Ecouter(int numero, Lien lien)
        {
            try
            {
                StreamReader entree = new StreamReader(lien.Client.GetStream(), new UTF8Encoding(false));
                string ligne;
                while (!ferme && (ligne = entree.ReadLine()) != null)
                    if (ligne.Length > 0 && ligne.Length < 20000) Deposer(new EvenementReseau { Type = TypeEvenementReseau.Message, Pair = numero, Message = ligne });
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
            bool connu;
            lock (liens) connu = liens.Remove(numero);
            try { lien.Client.Close(); } catch (Exception) { }
            if (connu && !ferme) Deposer(new EvenementReseau { Type = TypeEvenementReseau.Deconnexion, Pair = numero });
        }

        void Deposer(EvenementReseau e)
        {
            lock (arrivees) arrivees.Enqueue(e);
        }

        public void Envoyer(int pair, string message)
        {
            if (ferme || message == null) return;
            List<Lien> cibles = new List<Lien>();
            lock (liens)
                foreach (KeyValuePair<int, Lien> l in liens)
                    if (!EstHote || pair < 0 || pair == l.Key) cibles.Add(l.Value);
            foreach (Lien lien in cibles)
            {
                try { lock (lien.Verrou) lien.Sortie.WriteLine(message); }
                catch (IOException) { }
                catch (ObjectDisposedException) { }
            }
        }

        public bool Lire(out EvenementReseau evenement)
        {
            lock (arrivees)
            {
                if (arrivees.Count > 0) { evenement = arrivees.Dequeue(); return true; }
            }
            evenement = default(EvenementReseau);
            return false;
        }

        public void Couper(int pair)
        {
            Lien lien;
            lock (liens) if (!liens.TryGetValue(pair, out lien)) return;
            try { lien.Client.Close(); } catch (Exception) { }
        }

        public void Fermer()
        {
            if (ferme) return;
            ferme = true;
            try { if (ecoute != null) ecoute.Stop(); } catch (Exception) { }
            List<Lien> tous;
            lock (liens) { tous = new List<Lien>(liens.Values); liens.Clear(); }
            foreach (Lien lien in tous)
                try { lien.Client.Close(); } catch (Exception) { }
        }
    }

    /// <summary>
    /// Le code de salon : l'adresse IPv4 de l'hôte et son port, écrits en dix lettres et chiffres faciles à dicter.
    /// Ce n'est pas un secret, seulement une adresse plus courte ; une adresse « 192.168.1.20:47120 » est acceptée aussi.
    /// </summary>
    public static class CodeDeSalon
    {
        const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static string Ecrire(string adresse, int port)
        {
            IPAddress ip;
            if (!IPAddress.TryParse(adresse, out ip) || ip.AddressFamily != AddressFamily.InterNetwork) return adresse + ":" + port;
            byte[] o = ip.GetAddressBytes();
            ulong v = ((ulong)o[0] << 40) | ((ulong)o[1] << 32) | ((ulong)o[2] << 24) | ((ulong)o[3] << 16) | (ulong)(port & 0xFFFF);
            char[] c = new char[10];
            for (int i = 9; i >= 0; i--) { c[i] = Alphabet[(int)(v & 31)]; v >>= 5; }
            return new string(c, 0, 5) + "-" + new string(c, 5, 5);
        }

        /// <summary>Rend l'adresse et le port d'un code de salon, ou d'une adresse écrite en clair.</summary>
        public static bool Lire(string code, out string adresse, out int port)
        {
            adresse = null;
            port = TransportTcp.PortParDefaut;
            if (string.IsNullOrEmpty(code)) return false;
            code = code.Trim();
            string compact = code.Replace("-", "").Replace(" ", "").ToUpperInvariant();
            bool estUnCode = compact.Length == 10 && code.IndexOf('.') < 0;
            if (estUnCode)
                foreach (char c in compact) if (Alphabet.IndexOf(c) < 0) estUnCode = false;
            if (estUnCode)
            {
                ulong v = 0;
                foreach (char c in compact) v = (v << 5) | (ulong)Alphabet.IndexOf(c);
                port = (int)(v & 0xFFFF);
                adresse = ((v >> 40) & 255) + "." + ((v >> 32) & 255) + "." + ((v >> 24) & 255) + "." + ((v >> 16) & 255);
                return port > 0;
            }
            int deuxPoints = code.LastIndexOf(':');
            if (deuxPoints > 0)
            {
                if (!int.TryParse(code.Substring(deuxPoints + 1), out port) || port <= 0 || port > 65535) return false;
                code = code.Substring(0, deuxPoints);
            }
            adresse = code;
            return adresse.Length > 0 && adresse.IndexOf(' ') < 0;
        }

        /// <summary>L'adresse de cette machine sur le réseau local (127.0.0.1 si elle n'en a pas).</summary>
        public static string AdresseLocale()
        {
            try
            {
                // Aucune donnée ne part : on demande seulement au système quelle interface il prendrait.
                using (Socket s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                {
                    s.Connect("10.255.255.255", 9);
                    IPEndPoint local = s.LocalEndPoint as IPEndPoint;
                    if (local != null && !IPAddress.IsLoopback(local.Address)) return local.Address.ToString();
                }
            }
            catch (SocketException) { }
            return "127.0.0.1";
        }
    }
}
