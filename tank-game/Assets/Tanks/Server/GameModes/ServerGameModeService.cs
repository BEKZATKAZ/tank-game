using System;

namespace Tanks.Server.GameModes
{
    public sealed class ServerGameModeService : IServerGameModeService
    {
        private ServerGameModeBase _activeMode;

        public void Register(ServerGameModeBase mode)
        {
            if (mode == null) throw new ArgumentNullException(nameof(mode));

            if (_activeMode != null)
            {
                throw new InvalidOperationException("A mode is already active.");
            }

            _activeMode = mode;
        }

        public void Unregister(ServerGameModeBase mode)
        {
            if (ReferenceEquals(_activeMode, mode)) _activeMode = null;
        }

        public ServerGameModeBase GetActiveMode()
        {
            return _activeMode ?? throw new InvalidOperationException(
                "No server game mode is active.");
        }
    }
}
