namespace SilverPillar.Core
{
    /// <summary>
    /// A singleton component whose lifetime extends across scene loads.
    /// Persistence is enforced by design and cannot be overridden
    /// by derived classes or serialized Inspector values.
    /// </summary>
    public abstract class PersistentSingletonComponent<T>
        : SingletonComponent<T>
        where T : PersistentSingletonComponent<T>
    {
        protected sealed override bool IsPersistenceConfigurable => false;

        public sealed override bool IsPersistent => true;
    }
}