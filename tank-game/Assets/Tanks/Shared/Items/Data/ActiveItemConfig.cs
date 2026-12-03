using System;
using Tanks.Shared.Items.Data.ActiveDetails;
using UnityEngine;

namespace Tanks.Shared.Items.Data
{
    public interface IActiveItemConfig
    {
        float CooldownSeconds { get; }
        IActiveItemDetails Details { get; }

        T GetDetails<T>() where T : IActiveItemDetails
        {
            if (Details is T details) return details;

            throw new InvalidOperationException(
                $"Active item details are not of type {typeof(T).Name}");
        }
    }

    [Serializable]
    public sealed class ActiveItemConfig : IActiveItemConfig
    {
        public ActiveItemConfig(float cooldown, ActiveItemDetailsBase details = null)
        {
            _cooldownSeconds = cooldown;
            _details = details;
        }

        public float CooldownSeconds => _cooldownSeconds;
        public IActiveItemDetails Details => _details;

        [SerializeField, Range(0, 240)] private float _cooldownSeconds = 30;
        [SerializeField] private ActiveItemDetailsBase _details;
    }
}
