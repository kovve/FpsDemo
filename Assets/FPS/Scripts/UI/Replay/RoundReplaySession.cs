using System;
using System.Collections.Generic;
using UnityEngine;

namespace Unity.FPS.UI
{
    public enum ReplayMode
    {
        Normal,
        Playback,
    }

    public enum ReplayTrackType
    {
        Player,
        Enemy,
    }

    [Serializable]
    public class RoundReplayData
    {
        public string SourceSceneName;
        public string ResultSceneName;
        public float Duration;
        public List<ReplayActorTrack> ActorTracks = new List<ReplayActorTrack>();
        public List<ReplayFireEvent> FireEvents = new List<ReplayFireEvent>();
        public List<ReplayImpactEvent> ImpactEvents = new List<ReplayImpactEvent>();
        public List<ReplayProjectileEvent> ProjectileEvents = new List<ReplayProjectileEvent>();
        public List<ReplayPickupDropEvent> PickupDropEvents = new List<ReplayPickupDropEvent>();
    }

    [Serializable]
    public class ReplayActorTrack
    {
        public string TrackId;
        public ReplayTrackType TrackType;
        public List<ReplayActorSample> Samples = new List<ReplayActorSample>();
    }

    [Serializable]
    public struct ReplayActorSample
    {
        public float Time;
        public Vector3 Position;
        public Quaternion Rotation;
        public float CameraPitch;
        public int ActiveWeaponIndex;
        public float HealthValue;
        public float ActiveWeaponAmmoRatio;
        public int ActiveWeaponCarriedBullets;
        public Vector3 CameraLocalPosition;
        public Vector3 AimPointLocalPosition;
        public Vector3 WeaponSocketLocalPosition;
        public Vector3 ActiveWeaponLocalPosition;
        public Quaternion ActiveWeaponLocalRotation;
        public float AnimatorMoveSpeed;
        public bool AnimatorAlerted;
        public bool AnimatorIsActive;
        public int AnimatorLayerCount;
        public int AnimatorLayer0StateHash;
        public float AnimatorLayer0NormalizedTime;
        public float AnimatorLayer0Weight;
        public int AnimatorLayer1StateHash;
        public float AnimatorLayer1NormalizedTime;
        public float AnimatorLayer1Weight;
        public int AnimatorLayer2StateHash;
        public float AnimatorLayer2NormalizedTime;
        public float AnimatorLayer2Weight;
        public float PlayerCameraFov;
        public float WeaponCameraFov;
        public bool IsAlive;
    }

    [Serializable]
    public struct ReplayFireEvent
    {
        public float Time;
        public string ShooterTrackId;
        public int WeaponIndex;
    }

    [Serializable]
    public struct ReplayImpactEvent
    {
        public float Time;
        public Vector3 Position;
        public Vector3 Normal;
        public GameObject ImpactVfxPrefab;
        public float ImpactVfxLifetime;
        public float ImpactVfxSpawnOffset;
        public AudioClip ImpactSfxClip;
    }

    [Serializable]
    public struct ReplayProjectileEvent
    {
        public int ProjectileId;
        public float SpawnTime;
        public string ShooterTrackId;
        public int WeaponIndex;
        public Vector3 InitialPosition;
        public Vector3 InitialDirection;
        public Vector3 InheritedVelocity;
        public float Speed;
        public float GravityDownAcceleration;
        public bool InheritWeaponVelocity;
        public float MaxLifeTime;
        public float TrajectoryCorrectionDistance;
        public bool HasTrajectoryOverride;
        public Vector3 TrajectoryCorrectionVector;
        public Vector3 ConsumedTrajectoryCorrectionVector;
        public GameObject ProjectilePrefab;
        public bool HasImpact;
        public float ImpactTime;
        public Vector3 ImpactPosition;
        public Vector3 ImpactNormal;
        public GameObject ImpactVfxPrefab;
        public float ImpactVfxLifetime;
        public float ImpactVfxSpawnOffset;
        public AudioClip ImpactSfxClip;
    }

    [Serializable]
    public struct ReplayPickupDropEvent
    {
        public float Time;
        public GameObject PickupPrefab;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    public static class RoundReplaySession
    {
        public static ReplayMode Mode { get; private set; } = ReplayMode.Normal;
        public static RoundReplayData LastReplay { get; private set; }
        public static bool HasReplay => LastReplay != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            Mode = ReplayMode.Normal;
            LastReplay = null;
        }

        public static void StoreReplay(RoundReplayData replayData)
        {
            if (replayData == null)
                return;

            LastReplay = replayData;
            Mode = ReplayMode.Normal;
        }

        public static bool TryBeginPlayback()
        {
            if (!HasReplay)
                return false;

            Mode = ReplayMode.Playback;
            return true;
        }

        public static bool IsPlaybackScene(string sceneName)
        {
            return Mode == ReplayMode.Playback &&
                   LastReplay != null &&
                   string.Equals(LastReplay.SourceSceneName, sceneName, StringComparison.Ordinal);
        }

        public static void EndPlayback()
        {
            Mode = ReplayMode.Normal;
        }
    }
}
