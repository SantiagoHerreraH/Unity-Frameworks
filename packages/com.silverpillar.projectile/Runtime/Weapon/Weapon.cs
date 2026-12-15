using UnityEngine;
using Sirenix.OdinInspector;
using System;
using SilverPillar.Core;
using Sirenix.Serialization;
using System.Collections.Generic;

namespace SilverPillar.Projectile
{
    //OmniWeapon will just be in charge of spawning params and initial projectile direction params as well as projectile spawning type
    //
    public class Weapon : SerializedMonoBehaviour, IChoose
    {
        private enum WhenToRegister
        {
            OnEnable,
            OnAwake
        }

        private enum WhenToDeregister
        {
            OnDisable,
            OnDestroy
        }

        private static List<Weapon> AllRegisteredWeapons = new();

        [Title("Registration")]
        [SerializeField]
        private WhenToRegister m_WhenToRegister;
        [SerializeField]
        private WhenToDeregister m_WhenToDeregister;

        [Title("Data")]
        [OdinSerialize, ShowInInspector]
        private ChooseValue<WeaponType> m_WeaponTypesToChooseFrom;

        private ShootingData m_CurrentWeaponData;

        private void Awake()
        {
            if (m_WhenToRegister == WhenToRegister.OnAwake)
            {
                Register();
            }

            CreateObjects();
        }

        private void OnEnable()
        {
            if (m_WhenToRegister == WhenToRegister.OnEnable)
            {
                Register();
            }
        }

        private void Start()
        {
            RetrieveObjects();
        }

        private void OnDisable()
        {
            if (m_WhenToDeregister == WhenToDeregister.OnDisable)
            {
                Deregister();
            }
        }

        private void OnDestroy()
        {
            if (m_WhenToDeregister == WhenToDeregister.OnDestroy)
            {
                Deregister();
            }
        }

        private void Register()
        {
            AllRegisteredWeapons.Add(this);
        }

        private void Deregister()
        {

            AllRegisteredWeapons.Remove(this);
        }

        public void Choose()
        {
            throw new NotImplementedException();
        }

        private void CreateObjects()
        {
            //Create the objects determined by current weapon type
        }

        private void RetrieveObjects()
        {
            //Create the objects determined by current weapon type
        }
    }
}
