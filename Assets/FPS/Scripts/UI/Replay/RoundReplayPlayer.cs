using System.Collections.Generic;
using Unity.FPS.AI;
using Unity.FPS.Game;
using Unity.FPS.Gameplay;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Unity.FPS.UI
{
    [DefaultExecutionOrder(1000)]
    public class RoundReplayPlayer : MonoBehaviour
    {
        class BoundActor
        {
            public ReplayActorTrack Track;
            public Transform RootTransform;
            public Camera PlayerCamera;
            public Health Health;
            public Actor Actor;
            public PlayerWeaponsManager PlayerWeaponsManager;
            public WeaponController[] Weapons;
            public Animator Animator;
            public Renderer[] Renderers;
            public Collider[] Colliders;
            public WorldspaceHealthBar[] WorldspaceHealthBars;
            public int SampleCursor;
            public int CurrentWeaponIndex = int.MinValue;
            public bool IsPlayer;
            public bool VisibilityApplied = true;
        }

        class ActiveProjectile
        {
            public ReplayProjectileEvent ProjectileEvent;
            public GameObject GameObject;
            public Transform Transform;
            public Vector3 Velocity;
            public Vector3 ConsumedTrajectoryCorrectionVector;
        }

        readonly Dictionary<string, BoundActor> m_ActorsByTrackId = new Dictionary<string, BoundActor>();
        readonly List<ActiveProjectile> m_ActiveProjectiles = new List<ActiveProjectile>();
        readonly List<GameObject> m_SpawnedPickups = new List<GameObject>();
        RoundReplayData m_ReplayData;
        float m_ReplayTime;
        int m_NextFireEventIndex;
        int m_NextProjectileEventIndex;
        int m_NextPickupDropEventIndex;
        bool m_IsPlaybackScene;

        void Awake()
        {
            m_IsPlaybackScene = RoundReplaySession.IsPlaybackScene(SceneManager.GetActiveScene().name);
            if (!m_IsPlaybackScene)
            {
                enabled = false;
                return;
            }

            m_ReplayData = RoundReplaySession.LastReplay;
            if (m_ReplayData == null)
            {
                enabled = false;
                return;
            }
        }

        void Start()
        {
            if (!m_IsPlaybackScene || m_ReplayData == null)
                return;

            DisableGameplaySystems();
            BindReplayActors();
            ApplyReplayState(0f);
        }

        void Update()
        {
            if (!m_IsPlaybackScene || m_ReplayData == null)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ReturnToResults();
                return;
            }

            m_ReplayTime += Time.unscaledDeltaTime;
            ProcessReplayEvents();
            ApplyReplayState(m_ReplayTime);
            UpdateProjectiles(Time.unscaledDeltaTime);

            if (m_ReplayTime >= m_ReplayData.Duration &&
                m_NextFireEventIndex >= m_ReplayData.FireEvents.Count &&
                m_NextProjectileEventIndex >= m_ReplayData.ProjectileEvents.Count &&
                m_NextPickupDropEventIndex >= m_ReplayData.PickupDropEvents.Count &&
                m_ActiveProjectiles.Count == 0)
            {
                ReturnToResults();
            }
        }

        void DisableGameplaySystems()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            GameFlowManager gameFlowManager = FindObjectOfType<GameFlowManager>();
            if (gameFlowManager != null)
            {
                gameFlowManager.enabled = false;
            }

            ObjectiveManager objectiveManager = FindObjectOfType<ObjectiveManager>();
            if (objectiveManager != null)
            {
                objectiveManager.enabled = false;
            }

            InGameMenuManager inGameMenuManager = FindObjectOfType<InGameMenuManager>();
            if (inGameMenuManager != null)
            {
                inGameMenuManager.enabled = false;
                if (inGameMenuManager.MenuRoot != null)
                {
                    inGameMenuManager.MenuRoot.SetActive(false);
                }
            }

            PlayerCharacterController playerCharacterController = FindObjectOfType<PlayerCharacterController>();
            if (playerCharacterController != null)
            {
                CharacterController characterController = playerCharacterController.GetComponent<CharacterController>();
                if (characterController != null)
                {
                    characterController.enabled = false;
                }

                PlayerInputHandler playerInputHandler = playerCharacterController.GetComponent<PlayerInputHandler>();
                if (playerInputHandler != null)
                {
                    playerInputHandler.enabled = false;
                }

                PlayerWeaponsManager weaponsManager = playerCharacterController.GetComponent<PlayerWeaponsManager>();
                if (weaponsManager != null)
                {
                    weaponsManager.IsReplayDriven = true;
                    weaponsManager.enabled = false;
                }

                playerCharacterController.enabled = false;
            }

            EnemyController[] enemies = FindObjectsOfType<EnemyController>();
            for (int i = 0; i < enemies.Length; i++)
            {
                NavMeshAgent navMeshAgent = enemies[i].GetComponent<NavMeshAgent>();
                if (navMeshAgent != null)
                {
                    navMeshAgent.enabled = false;
                }

                EnemyMobile enemyMobile = enemies[i].GetComponent<EnemyMobile>();
                if (enemyMobile != null)
                {
                    enemyMobile.enabled = false;
                }

                EnemyTurret enemyTurret = enemies[i].GetComponent<EnemyTurret>();
                if (enemyTurret != null)
                {
                    enemyTurret.enabled = false;
                }

                enemies[i].enabled = false;
            }
        }

        void BindReplayActors()
        {
            PlayerCharacterController player = FindObjectOfType<PlayerCharacterController>();
            if (player != null)
            {
                BindActor(player.gameObject, true);
            }

            EnemyController[] enemies = FindObjectsOfType<EnemyController>();
            for (int i = 0; i < enemies.Length; i++)
            {
                BindActor(enemies[i].gameObject, false);
            }
        }

        void BindActor(GameObject actorObject, bool isPlayer)
        {
            string trackId = ReplayTrackIdUtility.BuildTrackId(actorObject.transform);
            ReplayActorTrack track = null;
            for (int i = 0; i < m_ReplayData.ActorTracks.Count; i++)
            {
                if (m_ReplayData.ActorTracks[i].TrackId == trackId)
                {
                    track = m_ReplayData.ActorTracks[i];
                    break;
                }
            }

            if (track == null)
                return;

            BoundActor actor = new BoundActor
            {
                Track = track,
                RootTransform = actorObject.transform,
                PlayerCamera = actorObject.GetComponent<PlayerCharacterController>()?.PlayerCamera,
                Health = actorObject.GetComponent<Health>(),
                Actor = actorObject.GetComponent<Actor>(),
                PlayerWeaponsManager = actorObject.GetComponent<PlayerWeaponsManager>(),
                Weapons = actorObject.GetComponentsInChildren<WeaponController>(true),
                Animator = actorObject.GetComponent<EnemyMobile>()?.Animator ??
                           actorObject.GetComponent<EnemyTurret>()?.Animator ??
                           actorObject.GetComponentInChildren<Animator>(),
                Renderers = actorObject.GetComponentsInChildren<Renderer>(true),
                Colliders = actorObject.GetComponentsInChildren<Collider>(true),
                WorldspaceHealthBars = actorObject.GetComponentsInChildren<WorldspaceHealthBar>(true),
                IsPlayer = isPlayer,
            };

            for (int i = 0; i < actor.Weapons.Length; i++)
            {
                if (actor.Weapons[i] != null)
                {
                    actor.Weapons[i].IsReplayDriven = true;
                }
            }

            m_ActorsByTrackId[trackId] = actor;
        }

        void ProcessReplayEvents()
        {
            while (m_NextFireEventIndex < m_ReplayData.FireEvents.Count &&
                   m_ReplayData.FireEvents[m_NextFireEventIndex].Time <= m_ReplayTime)
            {
                PlayFireEvent(m_ReplayData.FireEvents[m_NextFireEventIndex]);
                m_NextFireEventIndex++;
            }

            while (m_NextProjectileEventIndex < m_ReplayData.ProjectileEvents.Count &&
                   m_ReplayData.ProjectileEvents[m_NextProjectileEventIndex].SpawnTime <= m_ReplayTime)
            {
                SpawnProjectile(m_ReplayData.ProjectileEvents[m_NextProjectileEventIndex]);
                m_NextProjectileEventIndex++;
            }

            while (m_NextPickupDropEventIndex < m_ReplayData.PickupDropEvents.Count &&
                   m_ReplayData.PickupDropEvents[m_NextPickupDropEventIndex].Time <= m_ReplayTime)
            {
                SpawnPickupDrop(m_ReplayData.PickupDropEvents[m_NextPickupDropEventIndex]);
                m_NextPickupDropEventIndex++;
            }
        }

        void ApplyReplayState(float replayTime)
        {
            foreach (KeyValuePair<string, BoundActor> kvp in m_ActorsByTrackId)
            {
                BoundActor actor = kvp.Value;
                if (actor.Track == null || actor.Track.Samples.Count == 0 || actor.RootTransform == null)
                    continue;

                ReplayActorSample sample = GetSampleAtTime(actor, replayTime);
                actor.RootTransform.position = sample.Position;
                actor.RootTransform.rotation = sample.Rotation;

                if (actor.PlayerCamera != null)
                {
                    actor.PlayerCamera.transform.localRotation = Quaternion.Euler(sample.CameraPitch, 0f, 0f);
                }

                ApplyHealthState(actor, sample);
                ApplyActorVisibility(actor, sample.IsAlive);
                SetWeaponVisibility(actor, sample.ActiveWeaponIndex);
            }
        }

        ReplayActorSample GetSampleAtTime(BoundActor actor, float replayTime)
        {
            List<ReplayActorSample> samples = actor.Track.Samples;
            if (samples.Count == 1 || replayTime <= samples[0].Time)
            {
                return samples[0];
            }

            int lastIndex = samples.Count - 1;
            if (replayTime >= samples[lastIndex].Time)
            {
                actor.SampleCursor = lastIndex;
                return samples[lastIndex];
            }

            while (actor.SampleCursor < lastIndex - 1 &&
                   samples[actor.SampleCursor + 1].Time <= replayTime)
            {
                actor.SampleCursor++;
            }

            ReplayActorSample from = samples[actor.SampleCursor];
            ReplayActorSample to = samples[actor.SampleCursor + 1];
            float duration = to.Time - from.Time;
            float interpolation = duration > 0f ? Mathf.InverseLerp(from.Time, to.Time, replayTime) : 0f;

            return new ReplayActorSample
            {
                Time = replayTime,
                Position = Vector3.Lerp(from.Position, to.Position, interpolation),
                Rotation = Quaternion.Slerp(from.Rotation, to.Rotation, interpolation),
                CameraPitch = Mathf.Lerp(from.CameraPitch, to.CameraPitch, interpolation),
                ActiveWeaponIndex = interpolation < 1f ? from.ActiveWeaponIndex : to.ActiveWeaponIndex,
                HealthValue = Mathf.Lerp(from.HealthValue, to.HealthValue, interpolation),
                ActiveWeaponAmmoRatio = Mathf.Lerp(from.ActiveWeaponAmmoRatio, to.ActiveWeaponAmmoRatio, interpolation),
                ActiveWeaponCarriedBullets = interpolation < 1f ? from.ActiveWeaponCarriedBullets : to.ActiveWeaponCarriedBullets,
                CameraLocalPosition = Vector3.Lerp(from.CameraLocalPosition, to.CameraLocalPosition, interpolation),
                AimPointLocalPosition = Vector3.Lerp(from.AimPointLocalPosition, to.AimPointLocalPosition, interpolation),
                WeaponSocketLocalPosition = Vector3.Lerp(from.WeaponSocketLocalPosition, to.WeaponSocketLocalPosition, interpolation),
                ActiveWeaponLocalPosition = Vector3.Lerp(from.ActiveWeaponLocalPosition, to.ActiveWeaponLocalPosition, interpolation),
                ActiveWeaponLocalRotation = Quaternion.Slerp(from.ActiveWeaponLocalRotation, to.ActiveWeaponLocalRotation, interpolation),
                AnimatorLayerCount = interpolation < 1f ? from.AnimatorLayerCount : to.AnimatorLayerCount,
                AnimatorLayer0StateHash = interpolation < 1f ? from.AnimatorLayer0StateHash : to.AnimatorLayer0StateHash,
                AnimatorLayer0NormalizedTime = Mathf.Lerp(from.AnimatorLayer0NormalizedTime, to.AnimatorLayer0NormalizedTime, interpolation),
                AnimatorLayer0Weight = Mathf.Lerp(from.AnimatorLayer0Weight, to.AnimatorLayer0Weight, interpolation),
                AnimatorLayer1StateHash = interpolation < 1f ? from.AnimatorLayer1StateHash : to.AnimatorLayer1StateHash,
                AnimatorLayer1NormalizedTime = Mathf.Lerp(from.AnimatorLayer1NormalizedTime, to.AnimatorLayer1NormalizedTime, interpolation),
                AnimatorLayer1Weight = Mathf.Lerp(from.AnimatorLayer1Weight, to.AnimatorLayer1Weight, interpolation),
                AnimatorLayer2StateHash = interpolation < 1f ? from.AnimatorLayer2StateHash : to.AnimatorLayer2StateHash,
                AnimatorLayer2NormalizedTime = Mathf.Lerp(from.AnimatorLayer2NormalizedTime, to.AnimatorLayer2NormalizedTime, interpolation),
                AnimatorLayer2Weight = Mathf.Lerp(from.AnimatorLayer2Weight, to.AnimatorLayer2Weight, interpolation),
                PlayerCameraFov = Mathf.Lerp(from.PlayerCameraFov, to.PlayerCameraFov, interpolation),
                WeaponCameraFov = Mathf.Lerp(from.WeaponCameraFov, to.WeaponCameraFov, interpolation),
                IsAlive = replayTime < to.Time ? from.IsAlive : to.IsAlive,
            };
        }

        void ApplyHealthState(BoundActor actor, ReplayActorSample sample)
        {
            if (actor.Health != null)
            {
                actor.Health.CurrentHealth = Mathf.Clamp(sample.HealthValue, 0f, actor.Health.MaxHealth);
            }

            if (actor.PlayerCamera != null)
            {
                actor.PlayerCamera.transform.localPosition = sample.CameraLocalPosition;
                actor.PlayerCamera.fieldOfView = sample.PlayerCameraFov;
            }

            if (actor.Actor != null && actor.Actor.AimPoint != null)
            {
                actor.Actor.AimPoint.localPosition = sample.AimPointLocalPosition;
            }

            if (actor.PlayerWeaponsManager != null)
            {
                actor.PlayerWeaponsManager.ApplyReplayPresentation(
                    sample.WeaponSocketLocalPosition,
                    sample.PlayerCameraFov,
                    sample.WeaponCameraFov);
            }

            if (actor.Animator != null)
            {
                actor.Animator.speed = 0f;

                if (sample.AnimatorLayerCount > 0 && sample.AnimatorLayer0StateHash != 0)
                {
                    actor.Animator.SetLayerWeight(0, sample.AnimatorLayer0Weight);
                    actor.Animator.Play(sample.AnimatorLayer0StateHash, 0, sample.AnimatorLayer0NormalizedTime);
                }

                if (sample.AnimatorLayerCount > 1 && sample.AnimatorLayer1StateHash != 0)
                {
                    actor.Animator.SetLayerWeight(1, sample.AnimatorLayer1Weight);
                    actor.Animator.Play(sample.AnimatorLayer1StateHash, 1, sample.AnimatorLayer1NormalizedTime);
                }

                if (sample.AnimatorLayerCount > 2 && sample.AnimatorLayer2StateHash != 0)
                {
                    actor.Animator.SetLayerWeight(2, sample.AnimatorLayer2Weight);
                    actor.Animator.Play(sample.AnimatorLayer2StateHash, 2, sample.AnimatorLayer2NormalizedTime);
                }

                actor.Animator.Update(0f);
            }

            if (sample.ActiveWeaponIndex < 0)
                return;

            WeaponController activeWeapon = null;
            if (actor.PlayerWeaponsManager != null)
            {
                activeWeapon = actor.PlayerWeaponsManager.GetWeaponAtSlotIndex(sample.ActiveWeaponIndex);
            }
            else if (sample.ActiveWeaponIndex < actor.Weapons.Length)
            {
                activeWeapon = actor.Weapons[sample.ActiveWeaponIndex];
            }

            if (activeWeapon != null)
            {
                activeWeapon.transform.localPosition = sample.ActiveWeaponLocalPosition;
                activeWeapon.transform.localRotation = sample.ActiveWeaponLocalRotation;
                activeWeapon.SetReplayAmmo(sample.ActiveWeaponAmmoRatio, sample.ActiveWeaponCarriedBullets);
            }
        }

        void ApplyActorVisibility(BoundActor actor, bool isAlive)
        {
            if (actor.IsPlayer)
                return;

            if (actor.VisibilityApplied == isAlive)
                return;

            actor.VisibilityApplied = isAlive;

            for (int i = 0; i < actor.Renderers.Length; i++)
            {
                actor.Renderers[i].enabled = isAlive;
            }

            for (int i = 0; i < actor.Colliders.Length; i++)
            {
                actor.Colliders[i].enabled = isAlive;
            }

            for (int i = 0; i < actor.WorldspaceHealthBars.Length; i++)
            {
                if (actor.WorldspaceHealthBars[i] != null)
                {
                    actor.WorldspaceHealthBars[i].gameObject.SetActive(isAlive);
                }
            }
        }

        void SetWeaponVisibility(BoundActor actor, int weaponIndex)
        {
            if (actor.CurrentWeaponIndex == weaponIndex)
                return;

            actor.CurrentWeaponIndex = weaponIndex;

            if (actor.PlayerWeaponsManager != null)
            {
                for (int slotIndex = 0; slotIndex < 9; slotIndex++)
                {
                    WeaponController weapon = actor.PlayerWeaponsManager.GetWeaponAtSlotIndex(slotIndex);
                    if (weapon != null)
                    {
                        bool shouldShow = slotIndex == weaponIndex;
                        if (weapon.IsWeaponActive != shouldShow)
                        {
                            weapon.ShowWeapon(shouldShow);
                        }
                    }
                }

                return;
            }

            for (int i = 0; i < actor.Weapons.Length; i++)
            {
                if (actor.Weapons[i] != null)
                {
                    bool shouldShow = weaponIndex >= 0 && i == weaponIndex;
                    if (actor.Weapons[i].IsWeaponActive != shouldShow)
                    {
                        actor.Weapons[i].ShowWeapon(shouldShow);
                    }
                }
            }
        }

        void PlayFireEvent(ReplayFireEvent fireEvent)
        {
            if (!m_ActorsByTrackId.TryGetValue(fireEvent.ShooterTrackId, out BoundActor actor))
                return;

            SetWeaponVisibility(actor, fireEvent.WeaponIndex);

            WeaponController weapon = null;
            if (actor.PlayerWeaponsManager != null)
            {
                weapon = actor.PlayerWeaponsManager.GetWeaponAtSlotIndex(fireEvent.WeaponIndex);
            }
            else if (actor.Weapons != null &&
                     fireEvent.WeaponIndex >= 0 &&
                     fireEvent.WeaponIndex < actor.Weapons.Length)
            {
                weapon = actor.Weapons[fireEvent.WeaponIndex];
            }

            if (weapon != null)
            {
                weapon.PlayReplayShootEffects();
            }
        }

        void SpawnProjectile(ReplayProjectileEvent projectileEvent)
        {
            if (projectileEvent.ProjectilePrefab == null)
            {
                return;
            }

            GameObject projectileInstance = Instantiate(
                projectileEvent.ProjectilePrefab,
                projectileEvent.InitialPosition,
                Quaternion.LookRotation(projectileEvent.InitialDirection));

            ProjectileBase projectileBase = projectileInstance.GetComponent<ProjectileBase>();
            if (projectileBase != null)
            {
                projectileBase.enabled = false;
            }

            Collider[] colliders = projectileInstance.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            m_ActiveProjectiles.Add(new ActiveProjectile
            {
                ProjectileEvent = projectileEvent,
                GameObject = projectileInstance,
                Transform = projectileInstance.transform,
                Velocity = projectileEvent.InitialDirection * projectileEvent.Speed,
                ConsumedTrajectoryCorrectionVector = projectileEvent.ConsumedTrajectoryCorrectionVector,
            });
        }

        void UpdateProjectiles(float deltaTime)
        {
            for (int i = m_ActiveProjectiles.Count - 1; i >= 0; i--)
            {
                ActiveProjectile projectile = m_ActiveProjectiles[i];
                if (projectile.GameObject == null)
                {
                    m_ActiveProjectiles.RemoveAt(i);
                    continue;
                }

                float projectileLifetime = m_ReplayTime - projectile.ProjectileEvent.SpawnTime;
                bool reachedImpact = projectile.ProjectileEvent.HasImpact &&
                                     m_ReplayTime >= projectile.ProjectileEvent.ImpactTime;
                bool reachedLifetime = projectileLifetime >= projectile.ProjectileEvent.MaxLifeTime;

                if (reachedImpact)
                {
                    projectile.Transform.position = projectile.ProjectileEvent.ImpactPosition;
                    PlayImpactEvent(projectile.ProjectileEvent);
                    Destroy(projectile.GameObject);
                    m_ActiveProjectiles.RemoveAt(i);
                    continue;
                }

                if (reachedLifetime)
                {
                    Destroy(projectile.GameObject);
                    m_ActiveProjectiles.RemoveAt(i);
                    continue;
                }

                projectile.Transform.position += projectile.Velocity * deltaTime;
                if (projectile.ProjectileEvent.InheritWeaponVelocity)
                {
                    projectile.Transform.position += projectile.ProjectileEvent.InheritedVelocity * deltaTime;
                }

                if (projectile.ProjectileEvent.HasTrajectoryOverride &&
                    projectile.ProjectileEvent.TrajectoryCorrectionDistance > 0f &&
                    projectile.ConsumedTrajectoryCorrectionVector.sqrMagnitude <
                    projectile.ProjectileEvent.TrajectoryCorrectionVector.sqrMagnitude)
                {
                    Vector3 correctionLeft =
                        projectile.ProjectileEvent.TrajectoryCorrectionVector -
                        projectile.ConsumedTrajectoryCorrectionVector;
                    float distanceThisFrame = projectile.Velocity.magnitude * deltaTime;
                    Vector3 correctionThisFrame =
                        (distanceThisFrame / projectile.ProjectileEvent.TrajectoryCorrectionDistance) *
                        projectile.ProjectileEvent.TrajectoryCorrectionVector;
                    correctionThisFrame = Vector3.ClampMagnitude(correctionThisFrame, correctionLeft.magnitude);
                    projectile.ConsumedTrajectoryCorrectionVector += correctionThisFrame;
                    projectile.Transform.position += correctionThisFrame;
                }

                if (projectile.ProjectileEvent.GravityDownAcceleration > 0f)
                {
                    projectile.Velocity += Vector3.down * projectile.ProjectileEvent.GravityDownAcceleration * deltaTime;
                }

                if (projectile.Velocity.sqrMagnitude > 0f)
                {
                    projectile.Transform.forward = projectile.Velocity.normalized;
                }
            }
        }

        void PlayImpactEvent(ReplayProjectileEvent projectileEvent)
        {
            if (projectileEvent.ImpactVfxPrefab != null)
            {
                GameObject impactVfxInstance = Instantiate(
                    projectileEvent.ImpactVfxPrefab,
                    projectileEvent.ImpactPosition + projectileEvent.ImpactNormal * projectileEvent.ImpactVfxSpawnOffset,
                    Quaternion.LookRotation(projectileEvent.ImpactNormal));

                if (projectileEvent.ImpactVfxLifetime > 0f)
                {
                    Destroy(impactVfxInstance, projectileEvent.ImpactVfxLifetime);
                }
            }

            if (projectileEvent.ImpactSfxClip != null)
            {
                AudioUtility.CreateSFX(
                    projectileEvent.ImpactSfxClip,
                    projectileEvent.ImpactPosition,
                    AudioUtility.AudioGroups.Impact,
                    1f,
                    3f);
            }
        }

        void SpawnPickupDrop(ReplayPickupDropEvent pickupDropEvent)
        {
            if (pickupDropEvent.PickupPrefab == null)
                return;

            GameObject pickupInstance = Instantiate(
                pickupDropEvent.PickupPrefab,
                pickupDropEvent.Position,
                pickupDropEvent.Rotation);

            m_SpawnedPickups.Add(pickupInstance);
        }

        void ReturnToResults()
        {
            RoundReplaySession.EndPlayback();
            SceneManager.LoadScene(m_ReplayData.ResultSceneName);
        }
    }
}
