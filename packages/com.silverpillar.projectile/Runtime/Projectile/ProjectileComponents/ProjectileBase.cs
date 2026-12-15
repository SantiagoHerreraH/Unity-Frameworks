using Sirenix.OdinInspector;
using UnityEngine;

namespace SilverPillar.Projectile
{
    public abstract class ProjectileBase : SerializedMonoBehaviour
    {
        protected Weapon m_Owner;
        public virtual void SetOwner(Weapon owner)
        {
            m_Owner = owner;
        }
        public virtual Weapon GetOwner()
        {
            return m_Owner;
        }
        public abstract void Shoot(Vector3 worldDirection);

        public abstract void Redirect(Vector3 worldDirection);
    }
}
