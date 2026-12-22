using FMOD.Studio;
using FMODUnity;
using UnityEngine;

namespace Tanks.Audio
{
    public interface IAudioFactory
    {
        IAudioPool CreatePool(string path, float rate = 1);
        IAudioInstance CreateInstance(string path);
    }

    public sealed class FMODAudioFactory : IAudioFactory
    {
        public FMODAudioFactory(IAudioPlayer player)
        {
            _player = player;
        }

        private readonly IAudioPlayer _player;

        public IAudioPool CreatePool(string path, float rate = 1)
        {
            return new FMODAudioPool(path, rate, _player);
        }

        public IAudioInstance CreateInstance(string path)
        {
            EventInstance instance = RuntimeManager.CreateInstance(path);

            instance.set3DAttributes(RuntimeUtils.To3DAttributes(Vector3.zero));
            return new FMODAudioInstance(instance);
        }
    }
}
