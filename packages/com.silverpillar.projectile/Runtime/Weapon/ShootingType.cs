using SilverPillar.Core;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using System.Collections.Generic;
using UnityEngine;

namespace SilverPillar.Projectile
{

    //you can create objects and retrieve them, but those are two different pipelines
    // When you create objects, you decide the pool of their placement data and the spawning direction data
    // when you retrieve them, you decide when to retrieve them, You also decide the max weapon depth
    // the conditions for retrieval and you have checks so as to not form an infinite retrieval loop,
    // of course also have the possibility of notifying if there is an infinite retrieval loop

    //each weapon can control other weapons and/or control projectiles
    [CreateAssetMenu(fileName = "ShootingType", menuName = "SilverPillar/Projectile/Weapon/ShootingType")]
    public class ShootingType : SaveableScriptableObject
    {
        [BoxGroup("Spawn Type Settings")]
        [OdinSerialize, Tooltip("There are two types of projectile spawn points. " +
            "Ones that spawn other spawn points and ones that spawn projectiles." +
            "A Spawn Type determines the PlacementType and the SpawningDirectionType " +
            "of the things that are going to be spawned from the spawn point" +
            "Spawn Types can be nested, meaning that instead of spawning projectiles," +
            "other spawn points with their respective spawn " +
            "type can be spawned from the parent's projectile spawn points." +
            "The minimum value here is 1, which means there is just one spawn point that spawns projectiles." +
            "If the value here is null, zero or less, the value will default to 1.")]
        private IntCachedScore m_NumberOfNestedSpawnTypes;


        [BoxGroup("Spawn Types Generation")]
        [Title("Where To Spawn It")]
        [OdinSerialize, ShowInInspector, Tooltip("Only one will be chosen independently of the number of instances chosen. The chosen one will be the first.")]
        private ChooseValue<SpawningPlacementType> m_PlacementData;


        [BoxGroup("Spawn Types Generation")]
        [Title("Spawn It Facing What Direction")]
        [OdinSerialize, ShowInInspector, Tooltip("Only one will be chosen independently of the number of instances chosen. The chosen one will be the first.")]
        private ChooseValue<SpawningDirectionType> m_SpawningDirectionData;

        public ShootingData CreateData()
        {
            return new ShootingData();//complete this
        }
    }

    public class SpawnType
    {
        private ShapePlacement m_PlacementData;
        private SpawningDirectionData m_SpawningDirectionData;
    }

    public class ShootingData
    {
        private List<SpawnType> m_NestedSpawnTypes;
    }
}
