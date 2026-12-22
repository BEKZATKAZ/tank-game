using NSubstitute;
using NUnit.Framework;
using System.Collections;
using Tanks.Audio;
using Tanks.Client.Weapons.Projectiles.Modules;
using Tanks.Shared.Adapters;
using Tanks.Shared.Weapons.Projectiles.Modules;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tanks.Client.Tests.Runtime.Weapons
{
    public sealed class ProjectileVisualEmitterTests
    {
        private const string SOUND_PATH = "event:/SFX/Weapons/Ricochet";

        private IAudioFactory _audioFactory;
        private IAudioPool _pool;
        private ProjectileVisualEmitter _emitter;

        [SetUp]
        public void Setup()
        {
            _audioFactory = Substitute.For<IAudioFactory>();
            _pool = Substitute.For<IAudioPool>();
            GameObject projectile = new GameObject("Projectile");

            _audioFactory.CreatePool(SOUND_PATH).Returns(_pool);
            _emitter = projectile.AddComponent<ProjectileVisualEmitter>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_emitter) Object.DestroyImmediate(_emitter.gameObject);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void NoSoundPath_SkipsPoolCreation(string soundPath)
        {
            _emitter.SoundPath = soundPath;
            _emitter.EmitOn = ProjectileModuleCallbackFlags.HitWall;

            _emitter.Construct(_audioFactory);
            _emitter.HitWall(default, default);

            _audioFactory.DidNotReceiveWithAnyArgs().CreatePool(default);
            _audioFactory.DidNotReceiveWithAnyArgs().CreateInstance(default);
        }

        [TestCase(ProjectileModuleCallbackFlags.HitWall)]
        [TestCase(ProjectileModuleCallbackFlags.HitEntity)]
        [TestCase(ProjectileModuleCallbackFlags.ProjectileDone)]
        public void Playback_OnlyRunsForConfiguredCallback(
            ProjectileModuleCallbackFlags callback)
        {
            _emitter.SoundPath = SOUND_PATH;
            _emitter.EmitOn = callback;
            _emitter.Construct(_audioFactory);

            ITransform target = _emitter.Transform;

            int wallPlayCount = callback == ProjectileModuleCallbackFlags.HitWall
                ? 1 : 0;

            int entityPlayCount = callback.HasFlag(
                ProjectileModuleCallbackFlags.HitEntity) ? 1 : 0;

            int donePlayCount = callback.HasFlag(
                ProjectileModuleCallbackFlags.ProjectileDone) ? 1 : 0;

            _emitter.HitWall(default, default);
            _pool.Received(wallPlayCount).PlayInstance(target);

            _pool.ClearReceivedCalls();

            _emitter.HitEntity(null, null);
            _pool.Received(entityPlayCount).PlayInstance(target);

            _pool.ClearReceivedCalls();

            _emitter.ProjectileDone();
            _pool.Received(donePlayCount).PlayInstance(target);
        }

        [UnityTest]
        public IEnumerator Pool_IsReusedAndTickedUntilEmitterIsDestroyed()
        {
            _emitter.SoundPath = SOUND_PATH;
            _emitter.EmitOn = ProjectileModuleCallbackFlags.HitWall;
            _emitter.Construct(_audioFactory);

            GameObject projectile = _emitter.gameObject;
            ITransform target = _emitter.Transform;

            _emitter.HitWall(default, default);
            projectile.SetActive(false);
            projectile.SetActive(true);
            _emitter.HitWall(default, default);

            yield return null;

            _audioFactory.ReceivedWithAnyArgs(1).CreatePool(default);
            _audioFactory.Received(1).CreatePool(SOUND_PATH);
            _audioFactory.DidNotReceiveWithAnyArgs().CreateInstance(default);
            _pool.Received(2).PlayInstance(target);
            _pool.Received().Tick(Arg.Any<float>());
            _pool.DidNotReceive().Dispose();

            Object.Destroy(projectile);
            yield return null;

            _pool.Received(1).Dispose();
        }
    }
}
