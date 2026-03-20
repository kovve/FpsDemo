using System.Collections;
using System.Collections.Generic;
using Unity.FPS.AI;
using Unity.FPS.Game;
using Unity.FPS.Gameplay;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace Unity.FPS.UI
{
    public class RoundReplayRecorder : MonoBehaviour
    {
        const float k_MinimumSampleInterval = 1f / 60f;

        [Tooltip("How often actor state samples are captured for replay")]
        public float SampleInterval = 0.05f;

        class RecordedActor
        {
            public readonly string TrackId;
            public readonly ReplayActorTrack Track;
            public readonly Transform RootTransform;
            public readonly Health Health;
            public readonly Camera PlayerCamera;
            public readonly Actor Actor;
            public readonly PlayerCharacterController PlayerCharacterController;
            public readonly PlayerWeaponsManager PlayerWeaponsManager;
            public readonly WeaponController[] Weapons;
            public readonly Animator Animator;
            public UnityAction OnDieCallback;
            public bool DeathCaptured;

            public RecordedActor(GameObject rootObject, ReplayTrackType trackType)
            {
                RootTransform = rootObject.transform;
                TrackId = ReplayTrackIdUtility.BuildTrackId(RootTransform);
                Health = rootObject.GetComponent<Health>();
                Actor = rootObject.GetComponent<Actor>();
                PlayerCharacterController = rootObject.GetComponent<PlayerCharacterController>();
                PlayerCamera = rootObject.GetComponent<PlayerCharacterController>()?.PlayerCamera;
                PlayerWeaponsManager = rootObject.GetComponent<PlayerWeaponsManager>();
                Weapons = rootObject.GetComponentsInChildren<WeaponController>(true);
                Animator = rootObject.GetComponent<EnemyMobile>()?.Animator ??
                           rootObject.GetComponent<EnemyTurret>()?.Animator ??
                           rootObject.GetComponentInChildren<Animator>();
                Track = new ReplayActorTrack
                {
                    TrackId = TrackId,
                    TrackType = trackType,
                };
            }

            public ReplayActorSample CreateSample(float sampleTime, bool isAliveOverride)
            {
                int activeWeaponIndex = -1;
                float cameraPitch = 0f;
                float healthValue = Health != null ? Health.CurrentHealth : 0f;
                float activeWeaponAmmoRatio = 0f;
                int activeWeaponCarriedBullets = 0;
                Vector3 cameraLocalPosition = PlayerCamera != null ? PlayerCamera.transform.localPosition : Vector3.zero;
                Vector3 aimPointLocalPosition = Actor != null && Actor.AimPoint != null
                    ? Actor.AimPoint.localPosition
                    : Vector3.zero;
                Vector3 weaponSocketLocalPosition = PlayerWeaponsManager != null && PlayerWeaponsManager.WeaponParentSocket != null
                    ? PlayerWeaponsManager.WeaponParentSocket.localPosition
                    : Vector3.zero;
                Vector3 activeWeaponLocalPosition = Vector3.zero;
                Quaternion activeWeaponLocalRotation = Quaternion.identity;
                int animatorLayerCount = 0;
                int animatorLayer0StateHash = 0;
                float animatorLayer0NormalizedTime = 0f;
                float animatorLayer0Weight = 0f;
                int animatorLayer1StateHash = 0;
                float animatorLayer1NormalizedTime = 0f;
                float animatorLayer1Weight = 0f;
                int animatorLayer2StateHash = 0;
                float animatorLayer2NormalizedTime = 0f;
                float animatorLayer2Weight = 0f;
                float playerCameraFov = PlayerCamera != null ? PlayerCamera.fieldOfView : 0f;
                float weaponCameraFov = PlayerWeaponsManager != null && PlayerWeaponsManager.WeaponCamera != null
                    ? PlayerWeaponsManager.WeaponCamera.fieldOfView
                    : 0f;

                if (PlayerWeaponsManager != null)
                {
                    activeWeaponIndex = PlayerWeaponsManager.ActiveWeaponIndex;
                }
                else if (Weapons != null && Weapons.Length > 0)
                {
                    activeWeaponIndex = 0;
                    for (int i = 0; i < Weapons.Length; i++)
                    {
                        if (Weapons[i] != null && Weapons[i].IsWeaponActive)
                        {
                            activeWeaponIndex = i;
                            break;
                        }
                    }
                }

                if (PlayerCamera != null)
                {
                    cameraPitch = ReplayTrackIdUtility.NormalizeAngle(PlayerCamera.transform.localEulerAngles.x);
                }

                WeaponController activeWeapon = null;
                if (PlayerWeaponsManager != null)
                {
                    activeWeapon = PlayerWeaponsManager.GetWeaponAtSlotIndex(activeWeaponIndex);
                }
                else if (Weapons != null &&
                         activeWeaponIndex >= 0 &&
                         activeWeaponIndex < Weapons.Length)
                {
                    activeWeapon = Weapons[activeWeaponIndex];
                }

                if (activeWeapon != null)
                {
                    activeWeaponAmmoRatio = activeWeapon.CurrentAmmoRatio;
                    activeWeaponCarriedBullets = activeWeapon.GetCarriedPhysicalBullets();
                    activeWeaponLocalPosition = activeWeapon.transform.localPosition;
                    activeWeaponLocalRotation = activeWeapon.transform.localRotation;
                }

                if (Animator != null)
                {
                    animatorLayerCount = Mathf.Min(Animator.layerCount, 3);

                    if (animatorLayerCount > 0)
                    {
                        AnimatorStateInfo stateInfo = Animator.GetCurrentAnimatorStateInfo(0);
                        animatorLayer0StateHash = stateInfo.fullPathHash;
                        animatorLayer0NormalizedTime = stateInfo.normalizedTime;
                        animatorLayer0Weight = Animator.GetLayerWeight(0);
                    }

                    if (animatorLayerCount > 1)
                    {
                        AnimatorStateInfo stateInfo = Animator.GetCurrentAnimatorStateInfo(1);
                        animatorLayer1StateHash = stateInfo.fullPathHash;
                        animatorLayer1NormalizedTime = stateInfo.normalizedTime;
                        animatorLayer1Weight = Animator.GetLayerWeight(1);
                    }

                    if (animatorLayerCount > 2)
                    {
                        AnimatorStateInfo stateInfo = Animator.GetCurrentAnimatorStateInfo(2);
                        animatorLayer2StateHash = stateInfo.fullPathHash;
                        animatorLayer2NormalizedTime = stateInfo.normalizedTime;
                        animatorLayer2Weight = Animator.GetLayerWeight(2);
                    }
                }

                return new ReplayActorSample
                {
                    Time = sampleTime,
                    Position = RootTransform.position,
                    Rotation = RootTransform.rotation,
                    CameraPitch = cameraPitch,
                    ActiveWeaponIndex = activeWeaponIndex,
                    HealthValue = healthValue,
                    ActiveWeaponAmmoRatio = activeWeaponAmmoRatio,
                    ActiveWeaponCarriedBullets = activeWeaponCarriedBullets,
                    CameraLocalPosition = cameraLocalPosition,
                    AimPointLocalPosition = aimPointLocalPosition,
                    WeaponSocketLocalPosition = weaponSocketLocalPosition,
                    ActiveWeaponLocalPosition = activeWeaponLocalPosition,
                    ActiveWeaponLocalRotation = activeWeaponLocalRotation,
                    AnimatorLayerCount = animatorLayerCount,
                    AnimatorLayer0StateHash = animatorLayer0StateHash,
                    AnimatorLayer0NormalizedTime = animatorLayer0NormalizedTime,
                    AnimatorLayer0Weight = animatorLayer0Weight,
                    AnimatorLayer1StateHash = animatorLayer1StateHash,
                    AnimatorLayer1NormalizedTime = animatorLayer1NormalizedTime,
                    AnimatorLayer1Weight = animatorLayer1Weight,
                    AnimatorLayer2StateHash = animatorLayer2StateHash,
                    AnimatorLayer2NormalizedTime = animatorLayer2NormalizedTime,
                    AnimatorLayer2Weight = animatorLayer2Weight,
                    PlayerCameraFov = playerCameraFov,
                    WeaponCameraFov = weaponCameraFov,
                    IsAlive = isAliveOverride,
                };
            }
        }

        GameFlowManager m_GameFlowManager;
        RoundReplayData m_ReplayData;
        readonly List<RecordedActor> m_RecordedActors = new List<RecordedActor>();
        readonly Dictionary<GameObject, RecordedActor> m_ActorsByObject = new Dictionary<GameObject, RecordedActor>();
        readonly Dictionary<WeaponController, int> m_WeaponIndices = new Dictionary<WeaponController, int>();
        readonly Dictionary<ProjectileBase, int> m_ProjectileEventIndices = new Dictionary<ProjectileBase, int>();
        float m_RecordingStartTime;
        float m_NextSampleTime;
        float m_LastCapturedSampleTime = -1f;
        bool m_Initialized;
        bool m_Finalized;
        int m_NextProjectileId;

        IEnumerator Start()
        {
            if (RoundReplaySession.Mode == ReplayMode.Playback)
            {
                enabled = false;
                yield break;
            }

            yield return null;

            SampleInterval = Mathf.Min(SampleInterval, k_MinimumSampleInterval);
            InitializeRecorder();
        }

        void Update()
        {
            if (!m_Initialized || m_Finalized)
                return;

            float replayTime = Time.time - m_RecordingStartTime;
            while (replayTime >= m_NextSampleTime)
            {
                CaptureSamples(m_NextSampleTime);
                m_NextSampleTime += SampleInterval;
            }
        }

        void OnDestroy()
        {
            EventManager.RemoveListener<AllObjectivesCompletedEvent>(OnAllObjectivesCompleted);
            EventManager.RemoveListener<PlayerDeathEvent>(OnPlayerDeath);
            WeaponController.ShotFiredGlobal -= OnWeaponShot;
            ProjectileBase.ProjectileSpawnedGlobal -= OnProjectileSpawned;
            ProjectileStandard.ProjectileImpactGlobal -= OnProjectileImpact;
            EnemyController.LootDroppedGlobal -= OnLootDropped;

            for (int i = 0; i < m_RecordedActors.Count; i++)
            {
                RecordedActor actor = m_RecordedActors[i];
                if (actor.Health != null && actor.OnDieCallback != null)
                {
                    actor.Health.OnDie -= actor.OnDieCallback;
                }
            }
        }

        void InitializeRecorder()
        {
            m_GameFlowManager = FindObjectOfType<GameFlowManager>();
            DebugUtility.HandleErrorIfNullFindObject<GameFlowManager, RoundReplayRecorder>(m_GameFlowManager, this);

            m_ReplayData = new RoundReplayData
            {
                SourceSceneName = SceneManager.GetActiveScene().name,
            };

            RegisterActor(FindObjectOfType<PlayerCharacterController>()?.gameObject, ReplayTrackType.Player);

            EnemyController[] enemies = FindObjectsOfType<EnemyController>();
            for (int i = 0; i < enemies.Length; i++)
            {
            RegisterActor(enemies[i].gameObject, ReplayTrackType.Enemy);
            }

            CaptureSamplesIfNeeded(0f);

            m_RecordingStartTime = Time.time;
            m_NextSampleTime = SampleInterval;
            m_Initialized = true;

            EventManager.AddListener<AllObjectivesCompletedEvent>(OnAllObjectivesCompleted);
            EventManager.AddListener<PlayerDeathEvent>(OnPlayerDeath);
            WeaponController.ShotFiredGlobal += OnWeaponShot;
            ProjectileBase.ProjectileSpawnedGlobal += OnProjectileSpawned;
            ProjectileStandard.ProjectileImpactGlobal += OnProjectileImpact;
            EnemyController.LootDroppedGlobal += OnLootDropped;
        }

        void RegisterActor(GameObject actorObject, ReplayTrackType trackType)
        {
            if (actorObject == null || m_ActorsByObject.ContainsKey(actorObject))
                return;

            RecordedActor actor = new RecordedActor(actorObject, trackType);
            m_RecordedActors.Add(actor);
            m_ActorsByObject[actorObject] = actor;
            m_ReplayData.ActorTracks.Add(actor.Track);

            if (actor.Health != null)
            {
                actor.OnDieCallback = () => CaptureDeathSample(actor);
                actor.Health.OnDie += actor.OnDieCallback;
            }

            if (actor.PlayerWeaponsManager != null)
            {
                for (int slotIndex = 0; slotIndex < 9; slotIndex++)
                {
                    WeaponController weapon = actor.PlayerWeaponsManager.GetWeaponAtSlotIndex(slotIndex);
                    if (weapon != null)
                    {
                        m_WeaponIndices[weapon] = slotIndex;
                    }
                }
            }
            else
            {
                for (int i = 0; i < actor.Weapons.Length; i++)
                {
                    if (actor.Weapons[i] != null)
                    {
                        m_WeaponIndices[actor.Weapons[i]] = i;
                    }
                }
            }
        }

        void CaptureSamples(float sampleTime)
        {
            for (int i = 0; i < m_RecordedActors.Count; i++)
            {
                RecordedActor actor = m_RecordedActors[i];
                if (actor.RootTransform == null)
                    continue;

                bool isAlive = actor.Health == null || actor.Health.CurrentHealth > 0f;
                actor.Track.Samples.Add(actor.CreateSample(sampleTime, isAlive));
            }

            m_LastCapturedSampleTime = sampleTime;
        }

        void CaptureSamplesIfNeeded(float sampleTime)
        {
            if (m_LastCapturedSampleTime >= 0f && Mathf.Abs(sampleTime - m_LastCapturedSampleTime) <= 0.0001f)
                return;

            CaptureSamples(sampleTime);
        }

        void CaptureDeathSample(RecordedActor actor)
        {
            if (m_Finalized || actor == null || actor.RootTransform == null || actor.DeathCaptured)
                return;

            float sampleTime = Mathf.Max(0f, Time.time - m_RecordingStartTime);
            actor.Track.Samples.Add(actor.CreateSample(sampleTime, false));
            actor.DeathCaptured = true;
        }

        void OnAllObjectivesCompleted(AllObjectivesCompletedEvent evt)
        {
            FinalizeReplay(m_GameFlowManager.WinSceneName);
        }

        void OnPlayerDeath(PlayerDeathEvent evt)
        {
            FinalizeReplay(m_GameFlowManager.LoseSceneName);
        }

        void OnWeaponShot(WeaponController weapon)
        {
            if (!m_Initialized || m_Finalized || weapon == null)
                return;

            GameObject owner = weapon.Owner;
            if (owner == null || !m_ActorsByObject.TryGetValue(owner, out RecordedActor actor))
                return;

            if (!m_WeaponIndices.TryGetValue(weapon, out int weaponIndex))
            {
                weaponIndex = 0;
            }

            m_ReplayData.FireEvents.Add(new ReplayFireEvent
            {
                Time = Mathf.Max(0f, Time.time - m_RecordingStartTime),
                ShooterTrackId = actor.TrackId,
                WeaponIndex = weaponIndex,
            });

            CaptureSamplesIfNeeded(Mathf.Max(0f, Time.time - m_RecordingStartTime));
        }

        void OnProjectileImpact(ProjectileStandard projectile, Vector3 point, Vector3 normal)
        {
            if (!m_Initialized || m_Finalized || projectile == null)
                return;

            if (!m_ProjectileEventIndices.TryGetValue(projectile, out int projectileEventIndex))
                return;

            ReplayProjectileEvent projectileEvent = m_ReplayData.ProjectileEvents[projectileEventIndex];
            projectileEvent.HasImpact = true;
            projectileEvent.ImpactTime = Mathf.Max(0f, Time.time - m_RecordingStartTime);
            projectileEvent.ImpactPosition = point;
            projectileEvent.ImpactNormal = normal;
            projectileEvent.ImpactVfxPrefab = projectile.ImpactVfx;
            projectileEvent.ImpactVfxLifetime = projectile.ImpactVfxLifetime;
            projectileEvent.ImpactVfxSpawnOffset = projectile.ImpactVfxSpawnOffset;
            projectileEvent.ImpactSfxClip = projectile.ImpactSfxClip;
            m_ReplayData.ProjectileEvents[projectileEventIndex] = projectileEvent;

            m_ReplayData.ImpactEvents.Add(new ReplayImpactEvent
            {
                Time = projectileEvent.ImpactTime,
                Position = point,
                Normal = normal,
                ImpactVfxPrefab = projectile.ImpactVfx,
                ImpactVfxLifetime = projectile.ImpactVfxLifetime,
                ImpactVfxSpawnOffset = projectile.ImpactVfxSpawnOffset,
                ImpactSfxClip = projectile.ImpactSfxClip,
            });
        }

        void OnProjectileSpawned(ProjectileBase projectile, WeaponController weapon)
        {
            if (!m_Initialized || m_Finalized || projectile == null || weapon == null)
                return;

            GameObject owner = weapon.Owner;
            if (owner == null || !m_ActorsByObject.TryGetValue(owner, out RecordedActor actor))
                return;

            if (!m_WeaponIndices.TryGetValue(weapon, out int weaponIndex))
            {
                weaponIndex = 0;
            }

            ProjectileStandard projectileStandard = projectile as ProjectileStandard;
            if (projectileStandard == null)
                return;

            ReplayProjectileEvent projectileEvent = new ReplayProjectileEvent
            {
                ProjectileId = m_NextProjectileId++,
                SpawnTime = Mathf.Max(0f, Time.time - m_RecordingStartTime),
                ShooterTrackId = actor.TrackId,
                WeaponIndex = weaponIndex,
                InitialPosition = projectile.InitialPosition,
                InitialDirection = projectile.InitialDirection,
                InheritedVelocity = projectile.InheritedMuzzleVelocity,
                Speed = projectileStandard.Speed,
                GravityDownAcceleration = projectileStandard.GravityDownAcceleration,
                InheritWeaponVelocity = projectileStandard.InheritWeaponVelocity,
                MaxLifeTime = projectileStandard.MaxLifeTime,
                TrajectoryCorrectionDistance = projectileStandard.TrajectoryCorrectionDistance,
                HasTrajectoryOverride = projectileStandard.HasTrajectoryOverride,
                TrajectoryCorrectionVector = projectileStandard.TrajectoryCorrectionVector,
                ConsumedTrajectoryCorrectionVector = projectileStandard.ConsumedTrajectoryCorrectionVector,
                ProjectilePrefab = weapon.ProjectilePrefab != null ? weapon.ProjectilePrefab.gameObject : null,
            };

            m_ReplayData.ProjectileEvents.Add(projectileEvent);
            m_ProjectileEventIndices[projectile] = m_ReplayData.ProjectileEvents.Count - 1;
        }

        void FinalizeReplay(string resultSceneName)
        {
            if (m_Finalized)
                return;

            float endTime = Mathf.Max(0f, Time.time - m_RecordingStartTime);
            CaptureSamplesIfNeeded(endTime);

            m_ReplayData.ResultSceneName = resultSceneName;
            m_ReplayData.Duration = endTime;
            m_ReplayData.FireEvents.Sort((a, b) => a.Time.CompareTo(b.Time));
            m_ReplayData.ImpactEvents.Sort((a, b) => a.Time.CompareTo(b.Time));
            m_ReplayData.ProjectileEvents.Sort((a, b) => a.SpawnTime.CompareTo(b.SpawnTime));
            m_ReplayData.PickupDropEvents.Sort((a, b) => a.Time.CompareTo(b.Time));

            RoundReplaySession.StoreReplay(m_ReplayData);
            m_Finalized = true;
        }

        void OnLootDropped(EnemyController enemy, GameObject lootPrefab, Vector3 position, Quaternion rotation)
        {
            if (!m_Initialized || m_Finalized || lootPrefab == null)
                return;

            m_ReplayData.PickupDropEvents.Add(new ReplayPickupDropEvent
            {
                Time = Mathf.Max(0f, Time.time - m_RecordingStartTime),
                PickupPrefab = lootPrefab,
                Position = position,
                Rotation = rotation,
            });
        }
    }
}
