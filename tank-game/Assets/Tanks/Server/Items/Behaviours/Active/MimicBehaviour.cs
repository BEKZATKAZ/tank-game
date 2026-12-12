using Cysharp.Threading.Tasks;
using System;
using Tanks.Server.Entities;
using Tanks.Shared.Generation;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Teams;
using UnityEngine;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("mimic")]
    public sealed partial class MimicBehaviour : DeployableItemBehaviourBase
    {
        public MimicBehaviour(
            IEntitySpawner spawner,
            ITeamBehaviourService teamService,
            IItemDatabase itemDatabase,
            ICurrentTilemapService tilemap) : base(spawner)
        {
            _teamService = teamService;
            _itemDatabase = itemDatabase;
            _tilemap = tilemap;
        }

        private const string POSSIBLE_LETTERS = "qwertyuiopasdfghjklzxcvbnm";
        private readonly ITeamBehaviourService _teamService;
        private readonly IItemDatabase _itemDatabase;
        private readonly ICurrentTilemapService _tilemap;
        private ITeamParticipantBehaviour _teamBot;

        private char CorruptLetter(char input)
        {
            char result = input;

            while (result == input)
            {
                if (UnityEngine.Random.Range(0f, 1f) < 0.5f)
                {
                    result = char.IsUpper(input) ? char.ToLower(input) : char.ToUpper(input);
                }
                else
                {
                    int index = UnityEngine.Random.Range(0, POSSIBLE_LETTERS.Length);
                    result = POSSIBLE_LETTERS[index];
                }
            }

            return result;
        }

        private char CorruptDigit(char input)
        {
            char result = input;

            while (result == input)
            {
                int index = UnityEngine.Random.Range('0', '9' + 1); // 0 - 9
                result = (char)index;
            }

            return result;
        }

        private char CorruptSpecial(char input)
        {
            return UnityEngine.Random.Range(0f, 1f) < 0.5f
                ? CorruptLetter(input)
                : CorruptDigit(input);
        }

        private void CorruptChar(ref char c)
        {
            if (char.IsLetter(c)) c = CorruptLetter(c);
            else if (char.IsDigit(c)) c = CorruptDigit(c);
            else c = CorruptSpecial(c);
        }

        private string CorruptDisplayName(string input)
        {
            if (input.Length <= 1) return input;

            Span<char> result = stackalloc char[input.Length];
            input.AsSpan().CopyTo(result);

            int index = UnityEngine.Random.Range(0, input.Length);
            CorruptChar(ref result[index]);

            return new string(result);
        }

        private async UniTaskVoid GiveTeamAsync()
        {
            ITeamParticipantBehaviour owner = Owner.GetBehaviour<ITeamParticipantBehaviour>();

            if (owner is null || owner.BelongsTo is null) return;
            if (Instance.TryGetComponent(out _teamBot) == false) return;

            // Wait until ITeamParticipantBehaviour is initialized
            while (_teamBot.TeammateId == 0)
            {
                await UniTask.Yield();
            }

            string displayName = CorruptDisplayName(owner.State.DisplayName);
            owner.BelongsTo.AddPlayer(_teamBot.TeammateId, displayName, owner.State.Equipped);

            _teamService.AddPlayerClientRpc(new AddPlayerPayload
            {
                BelongsTo = owner.BelongsTo.Id,
                OwnerPlayerId = _teamBot.TeammateId,
                DisplayName = displayName,
                Body = owner.State.Equipped.Body,
                Turret = owner.State.Equipped.Turret
            });
        }

        private void GiveItems()
        {
            IItemOwnerBehaviour owner = Owner.GetBehaviour<IItemOwnerBehaviour>();
            if (owner is null) return;

            IItemOwnerBehaviour bot = Instance.GetBehaviour<IItemOwnerBehaviour>();
            if (bot is null) return;

            foreach (ItemIdentifier itemId in owner.Items)
            {
                IItemConfig item = _itemDatabase.Get(itemId);
                bot.PickupItem(item, pickupId: default);
            }
        }

        public override void OnActiveUse()
        {
            Spawn(GetSpawnPosition());
            GiveItems();
            GiveTeamAsync().Forget();
        }

        public override void OnDestroy()
        {
            if (_teamBot != null && _teamBot.TeammateId > 0 && _teamBot.BelongsTo != null)
            {
                Team team = _teamBot.BelongsTo;
                ulong teammateId = _teamBot.TeammateId;
                team.RemovePlayer(_teamBot.TeammateId);

                _teamService.RemovePlayerEveryoneRpc(team.Id, teammateId);
                _teamBot = null;
            }

            base.OnDestroy();
        }
    }
}
