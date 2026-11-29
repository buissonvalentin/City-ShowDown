using System;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Ancien client de matchmaking : il parlait directement à une base SQL avec des identifiants
    /// en clair dans le code. Il est neutralisé en attendant la réécriture du multijoueur
    /// (serveur dédié ou service de relais). Les méthodes gardent leur signature pour que
    /// l'interface existante continue de compiler.
    /// </summary>
    class ServerBdd
    {
        public delegate void dgEventRaiser();
#pragma warning disable 0067
        public event dgEventRaiser OnMatchFound;
#pragma warning restore 0067

        Game game;
        readonly Player player;

        public ServerBdd(Player p)
        {
            player = p;
        }

        /// <summary>Le multijoueur n'est pas disponible dans cette version.</summary>
        public bool Connect()
        {
            return false;
        }

        public void Close() { }

        public void JoinMatchMaking() { }

        public Game Game
        {
            get { return game; }
        }
    }
}
