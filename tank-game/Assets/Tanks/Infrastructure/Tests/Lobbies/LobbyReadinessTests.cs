using NSubstitute;
using NUnit.Framework;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Tanks.Core;
using Tanks.Core.Common;
using Tanks.Core.Lobbies;
using Tanks.Core.Lobbies.Payloads;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Core.Lobbies.Sessions.DTOs;
using Tanks.Infrastructure.Lobbies;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;

namespace Tanks.Infrastructure.Tests.Lobbies
{
    public sealed class LobbyReadinessTests
    {
        private UGSLobbyService _service;
        private Lobby _lobby;

        [SetUp]
        public void Setup()
        {
            var auth = Substitute.For<IAuthService>();
            auth.CurrentProfile.Returns(new PlayerProfileState());
            auth.CurrentProfile.UserId.Value = "host";
            _service = new UGSLobbyService(auth, Substitute.For<ISessionSettingsService>());
            _lobby = new Lobby(id: "lobby", hostId: "host", players: new List<Player>
            {
                Player("host", "False"), Player("guest", "False")
            }, data: new Dictionary<string, DataObject>());
            typeof(UGSLobbyService).GetField("_lobby", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_service, _lobby);
            UGSLobbyMapper.MapLobby(_lobby, _service.CurrentLobbyState);
        }

        private static Player Player(string id, string ready)
        {
            var data = new Dictionary<string, PlayerDataObject>();
            if (ready != null) data["ready"] = new(PlayerDataObject.VisibilityOptions.Member, ready);
            return new Player(id: id, data: data);
        }

        [TearDown]
        public void TearDown()
        {
            _service.Dispose();
        }

        private void Apply(ILobbyChanges changes)
        {
            typeof(UGSLobbyService).GetMethod("OnLobbyChanged", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_service, new object[] { changes });
        }

        [TestCase(null, false)]
        [TestCase("invalid", false)]
        [TestCase("False", false)]
        [TestCase("True", true)]
        public void PlayerReadiness_MapsSafely(string data, bool expected)
        {
            Assert.That(UGSLobbyMapper.MapPlayer(Player("player", data)).IsReady, Is.EqualTo(expected));
            Assert.That(default(LobbyPlayerState).IsReady, Is.False);
        }

        [Test]
        public void PlayerDataChange_RefreshesReadinessOnBothClients()
        {
            using var other = new UGSLobbyService(Substitute.For<IAuthService>(), Substitute.For<ISessionSettingsService>());
            UGSLobbyMapper.MapLobby(_lobby, other.CurrentLobbyState);
            var changes = Substitute.For<ILobbyChanges>();
            changes.When(x => x.ApplyToLobby(_lobby)).Do(_ =>
                _lobby.Players[1].Data["ready"] = new(PlayerDataObject.VisibilityOptions.Member, "True"));
            int refreshes = 0;
            _service.CurrentLobbyState.Players.Bind(_ => refreshes++);
            Apply(changes);
            UGSLobbyMapper.MapLobby(_lobby, other.CurrentLobbyState);
            Assert.That(_service.CurrentLobbyState.Players.Value["guest"].IsReady, Is.True);
            Assert.That(other.CurrentLobbyState.Players.Value["guest"].IsReady, Is.True);
            Assert.That(refreshes, Is.EqualTo(2));
        }

        [Test]
        public void AlreadyAppliedSdkSnapshot_StillRefreshesPlayers()
        {
            _lobby.Players[1].Data["ready"] = new(PlayerDataObject.VisibilityOptions.Member, "True");
            var changes = Substitute.For<ILobbyChanges>();
            changes.Version.Returns(new ChangedLobbyValue<int>(_lobby.Version));
            Apply(changes);
            Assert.That(_service.CurrentLobbyState.Players.Value["guest"].IsReady, Is.True);
        }

        [Test]
        public void RemovedReadyData_ResetsReadiness()
        {
            _lobby.Players[1].Data["ready"] = new(PlayerDataObject.VisibilityOptions.Member, "True");
            UGSLobbyMapper.MapLobby(_lobby, _service.CurrentLobbyState);
            var changes = Substitute.For<ILobbyChanges>();
            changes.When(x => x.ApplyToLobby(_lobby)).Do(_ => _lobby.Players[1].Data.Remove("ready"));
            Apply(changes);
            Assert.That(_service.CurrentLobbyState.Players.Value["guest"].IsReady, Is.False);
        }

        [Test]
        public void MembershipChanges_PreservePlayerIdentityAndNotify()
        {
            string joined = null;
            string left = null;
            _service.PlayerJoined += player => joined = player.UserId;
            _service.PlayerLeft += player => left = player.UserId;
            var changes = Substitute.For<ILobbyChanges>();
            changes.When(x => x.ApplyToLobby(_lobby)).Do(_ =>
            {
                _lobby.Players.RemoveAt(0);
                _lobby.Players.Add(Player("new", null));
            });
            Apply(changes);
            Assert.That(left, Is.EqualTo("host"));
            Assert.That(joined, Is.EqualTo("new"));
            Assert.That(_service.CurrentLobbyState.Players.Value["new"].IsReady, Is.False);
        }

        [Test]
        public void PreparingSnapshot_PublishesStatusBeforeReadyPlayers()
        {
            _lobby.Players[0].Data["ready"] = new(PlayerDataObject.VisibilityOptions.Member, "True");
            _lobby.Data["status"] = new(DataObject.VisibilityOptions.Member, "1");
            LobbyStatus observed = default;
            _service.CurrentLobbyState.Players.Bind(_ => observed = _service.CurrentLobbyState.Status.Value);
            UGSLobbyMapper.MapLobby(_lobby, _service.CurrentLobbyState);
            Assert.That(observed, Is.EqualTo(LobbyStatus.PreparingServer));
        }

        [TestCase("guest", LobbyStatus.WaitingForPlayers)]
        [TestCase("host", LobbyStatus.PreparingServer)]
        [TestCase("host", LobbyStatus.Connecting)]
        public async Task SettingsUpdate_RejectsMembersAndStartedLobbies(string host, LobbyStatus status)
        {
            _service.CurrentLobbyState.HostId.Value = host;
            _service.CurrentLobbyState.Status.Value = status;

            var result = await _service.UpdateLobbyAsync(new LobbyUpdateRequest
            {
                Settings = new SessionSettingsFromLobby { MaxScore = 30 }
            });

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ErrorCode, Is.EqualTo("failed-to-update"));
        }

        [Test]
        public void SettingsUpdate_MapsMemberVisibleDataToEveryClient()
        {
            var selected = new SessionSettingsFromLobby
            {
                MaxScore = 30,
                SelfDamagePercent = 200,
                MapGeneration = new() { Size = MapSize.Large }
            };
            var data = UGSLobbyMapper.MapDataToUpdate(new LobbyUpdateRequest { Settings = selected });
            Assert.That(data["settings"].Visibility, Is.EqualTo(DataObject.VisibilityOptions.Member));
            _lobby.Data["settings"] = data["settings"];
            var member = new LobbyState();

            UGSLobbyMapper.MapLobby(_lobby, _service.CurrentLobbyState);
            UGSLobbyMapper.MapLobby(_lobby, member);

            Assert.That(_service.CurrentLobbyState.Settings.Value, Is.EqualTo(selected));
            Assert.That(member.Settings.Value, Is.EqualTo(selected));
        }

        [Test]
        public async Task ModeAndTeamChanges_InvalidateReadinessAndPreserveOtherPlayerData()
        {
            Unity.Services.Lobbies.ILobbyService ugs =
                Substitute.For<Unity.Services.Lobbies.ILobbyService>();

            typeof(UGSLobbyService).GetField("_service",
                BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_service, ugs);

            ugs.UpdateLobbyAsync("lobby", Arg.Any<UpdateLobbyOptions>()).Returns(call =>
            {
                foreach (KeyValuePair<string, DataObject> entry in call.Arg<UpdateLobbyOptions>().Data)
                {
                    _lobby.Data[entry.Key] = entry.Value;
                }

                return Task.FromResult(_lobby);
            });

            ugs.UpdatePlayerAsync("lobby", "host", Arg.Any<UpdatePlayerOptions>()).Returns(call =>
            {
                foreach (KeyValuePair<string, PlayerDataObject> entry in call.Arg<UpdatePlayerOptions>().Data)
                {
                    _lobby.Players[0].Data[entry.Key] = entry.Value;
                }

                return Task.FromResult(_lobby);
            });

            foreach (Player player in _lobby.Players)
            {
                player.Data["ready"] = new(PlayerDataObject.VisibilityOptions.Member, "True");
            }

            _lobby.Data["settings"] = UGSLobbyMapper.MapDataToUpdate(new LobbyUpdateRequest
            {
                Settings = new SessionSettingsFromLobby { GameMode = GameModeType.Deathmatch }
            })["settings"];

            _lobby.Players[0].Data["team"] = new(PlayerDataObject.VisibilityOptions.Member, "1");
            UGSLobbyMapper.MapLobby(_lobby, _service.CurrentLobbyState);

            LobbyState state = _service.CurrentLobbyState;
            Assert.That(state.AllPlayersReady, Is.True);
            await _service.UpdateLobbyAsync(new LobbyUpdateRequest
            {
                Settings = new SessionSettingsFromLobby { GameMode = GameModeType.Teams }
            });

            Assert.That(state.IsPlayerReady(state.Players.Value["host"]), Is.False);
            Assert.That(state.IsPlayerReady(state.Players.Value["guest"]), Is.False);
            Assert.That(state.Players.Value["host"].TeamNumber, Is.EqualTo(1));

            await _service.SetReadyAsync(true);
            Assert.That(state.IsPlayerReady(state.Players.Value["host"]), Is.True);
            await _service.SetTeamAsync(4);
            Assert.That(state.Players.Value["host"].TeamNumber, Is.EqualTo(4));
            Assert.That(state.IsPlayerReady(state.Players.Value["host"]), Is.False);

            await _service.SetTeamAsync(-1);
            ResultType ready = await _service.SetReadyAsync(true);
            Assert.That(ready.IsSuccess, Is.False);
            Assert.That(state.Players.Value["host"].TeamNumber, Is.Zero);

            await _service.UpdateLobbyAsync(new LobbyUpdateRequest
            {
                Settings = new SessionSettingsFromLobby { GameMode = GameModeType.Deathmatch }
            });

            Assert.That(state.IsPlayerReady(state.Players.Value["guest"]), Is.False);
        }
    }
}
