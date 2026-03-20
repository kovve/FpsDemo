using System;
using UnityEngine;
using UnityEngine.Events;

namespace Unity.FPS.Game
{
    public abstract class ProjectileBase : MonoBehaviour
    {
        public static event Action<ProjectileBase, WeaponController> ProjectileSpawnedGlobal;

        public GameObject Owner { get; private set; }
        public Vector3 InitialPosition { get; private set; }
        public Vector3 InitialDirection { get; private set; }
        public Vector3 InheritedMuzzleVelocity { get; private set; }
        public float InitialCharge { get; private set; }

        public UnityAction OnShoot;
        WeaponController m_ShootController;
        bool m_HasReportedSpawn;

        public void Shoot(WeaponController controller)
        {
            Owner = controller.Owner;
            InitialPosition = transform.position;
            InitialDirection = transform.forward;
            InheritedMuzzleVelocity = controller.MuzzleWorldVelocity;
            InitialCharge = controller.CurrentCharge;
            m_ShootController = controller;
            m_HasReportedSpawn = false;

            OnShoot?.Invoke();
            ReportSpawnIfNeeded();
        }

        public void ReportSpawnIfNeeded()
        {
            if (m_HasReportedSpawn || m_ShootController == null)
                return;

            InitialPosition = transform.position;
            InitialDirection = transform.forward;
            m_HasReportedSpawn = true;
            ProjectileSpawnedGlobal?.Invoke(this, m_ShootController);
        }
    }
}
