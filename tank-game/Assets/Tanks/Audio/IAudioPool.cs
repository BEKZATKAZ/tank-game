using FMOD.Studio;
using FMODUnity;
using System;
using System.Buffers;
using System.Collections.Generic;
using Tanks.Shared.Adapters;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Audio
{
    public interface IAudioPool : IDisposable
    {
        void PlayInstance(ITransform target, bool useDefault = false);
        void Tick(float deltaTime);
    }

    public sealed class FMODAudioPool : IAudioPool
    {
        public FMODAudioPool(string eventPath, float rate, IAudioPlayer audioPlayer)
        {
            rate = math.max(rate, 0);

            _eventPath = eventPath;
            _audioPlayer = audioPlayer;

            int instanceCount = (int)math.ceil(rate);

            // Warmup
            for (int i = 0; i < instanceCount; i++)
            {
                _instances.Enqueue(CreateInstance());
            }
        }

        private readonly Queue<EventInstance> _instances = new();
        private readonly List<EventInstance> _playingInstances = new();

        private readonly IAudioPlayer _audioPlayer;
        private readonly string _eventPath;

        public void Dispose()
        {
            foreach (EventInstance leftover in _playingInstances)
            {
                leftover.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                leftover.release();
            }

            _playingInstances.Clear();

            while (_instances.TryDequeue(out EventInstance instance))
            {
                instance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                instance.release();
            }
        }

        public void PlayInstance(ITransform target, bool useDefault = false)
        {
            if (_instances.TryDequeue(out EventInstance result) == false)
            {
                result = CreateInstance();
                int count = _instances.Count + _playingInstances.Count + 1;
                Debug.Log($"Audio pool of {_eventPath} has grown, count: {count}");
            }

            if (useDefault)
            {
                RuntimeManager.AttachInstanceToGameObject(result, _audioPlayer.Default);
            }
            else
            {
                RuntimeManager.DetachInstanceFromGameObject(result);
                Vector3 position = (Vector2)target.WorldPosition;
                result.set3DAttributes(RuntimeUtils.To3DAttributes(position));
            }

            if (result.start() is not FMOD.RESULT.OK)
            {
                result.release();
                return;
            }

            _playingInstances.Add(result);
        }

        public void Tick(float deltaTime)
        {
            if (_playingInstances.Count == 0) return;

            for (int i = 0; i < _playingInstances.Count; i++)
            {
                EventInstance instance = _playingInstances[i];

                if (instance.getPlaybackState(out PLAYBACK_STATE state) is not FMOD.RESULT.OK)
                {
                    continue;
                }

                if (state is not PLAYBACK_STATE.STOPPED)
                {
                    continue;
                }

                _playingInstances[i--] = _playingInstances[^1];
                _playingInstances.RemoveAt(_playingInstances.Count - 1);
                _instances.Enqueue(instance);
            }
        }

        private EventInstance CreateInstance()
        {
            EventInstance instance = RuntimeManager.CreateInstance(_eventPath);
            instance.set3DAttributes(RuntimeUtils.To3DAttributes(Vector3.zero));
            return instance;
        }
    }
}
