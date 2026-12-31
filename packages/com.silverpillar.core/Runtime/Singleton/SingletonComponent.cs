using UnityEngine;
using UnityEngine.SceneManagement;
using Sirenix.OdinInspector;
using System;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SilverPillar.Core
{
#if UNITY_EDITOR
    /// <summary>
    /// Internal non-generic class to handle Editor events safely.
    /// Unity attributes like [InitializeOnLoadMethod] do not support generic classes.
    /// </summary>
    internal static class SingletonEditorWarmup
    {
        public static event Action OnPostExitPlayMode;

        [InitializeOnLoadMethod]
        private static void Init()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingPlayMode)
                {
                    OnPostExitPlayMode?.Invoke();
                }
            };
        }
    }
#endif

    /// <summary>
    /// Generic singleton base class for MonoBehaviours using Odin's
    /// SerializedMonoBehaviour.
    /// Provides a scene-persistent singleton pattern with lifecycle control.
    /// </summary>
    public abstract class SingletonComponent<T> : SerializedMonoBehaviour
        where T : SingletonComponent<T>
    {
        // ─── Inspector ───────────────────────────────────────────────────────

        [TitleGroup("Singleton Settings")]
        [Tooltip("If true, this GameObject will persist across scene loads.")]
        [SerializeField, ShowIf(nameof(IsPersistenceConfigurable))]
        private bool m_Persistent = true;

        protected virtual bool IsPersistenceConfigurable => true;

        public virtual bool IsPersistent => m_Persistent;

        // ─── Static State ────────────────────────────────────────────────────

        private static T m_Instance;
        private static readonly object m_Lock = new object();
        private static bool m_ApplicationIsQuitting = false;

        // ─── Instance State ──────────────────────────────────────────────────

        private bool m_SingletonInitialized;
        private bool m_HasShutdown;

        // ─── Public API ──────────────────────────────────────────────────────

        /// <summary>
        /// Returns the singleton instance. Returns null during application quit.
        /// </summary>
        public static T Instance
        {
            get
            {
                if (m_ApplicationIsQuitting)
                {
                    Debug.LogWarning(
                        $"[SingletonComponent] Instance of '{typeof(T).Name}' requested after application quit.");

                    return null;
                }

                lock (m_Lock)
                {
                    if (m_Instance == null)
                    {
                        m_Instance = FindFirstObjectByType<T>();

                        if (m_Instance == null)
                        {
                            Debug.LogWarning(
                                $"[SingletonComponent] No instance of '{typeof(T).Name}' found in scene.");
                        }
                    }

                    return m_Instance;
                }
            }
        }

        public static bool IsInitialized => m_Instance != null;

        // ─── Lifecycle ───────────────────────────────────────────────────────

        private void Awake()
        {
            lock (m_Lock)
            {
                if (m_Instance != null && m_Instance != this)
                {
                    Debug.LogWarning(
                        $"[SingletonComponent] Duplicate instance of '{typeof(T).Name}' detected. Destroying duplicate.");

                    Destroy(gameObject);
                    return;
                }

                m_Instance = (T)this;
                m_ApplicationIsQuitting = false;

#if UNITY_EDITOR
                SingletonEditorWarmup.OnPostExitPlayMode -= ResetStatics;
                SingletonEditorWarmup.OnPostExitPlayMode += ResetStatics;
#endif

                if (IsPersistent)
                {
                    if (transform.parent != null)
                    {
                        Debug.LogWarning(
                            $"[SingletonComponent] '{typeof(T).Name}' is persistent but not root. Detaching.");

                        transform.SetParent(null);
                    }

                    DontDestroyOnLoad(gameObject);
                }
            }

            m_SingletonInitialized = true;

            SceneManager.sceneLoaded += HandleSceneLoaded;
            SceneManager.sceneUnloaded += HandleSceneUnloaded;

            OnAwake();
        }

        private void OnDestroy()
        {
            if (!m_SingletonInitialized)
            {
                return;
            }

            Shutdown();

#if UNITY_EDITOR
            SingletonEditorWarmup.OnPostExitPlayMode -= ResetStatics;
#endif

            if (m_Instance == this)
            {
                m_Instance = null;
            }
        }

        private void OnApplicationQuit()
        {
            if (!m_SingletonInitialized)
            {
                return;
            }

            m_ApplicationIsQuitting = true;

            Shutdown();
        }

        private void Shutdown()
        {
            if (m_HasShutdown)
            {
                return;
            }

            m_HasShutdown = true;

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneUnloaded -= HandleSceneUnloaded;

            OnShutdown();
        }

        // ─── Scene Lifecycle ─────────────────────────────────────────────────

        private void HandleSceneLoaded(Scene scene, LoadSceneMode loadMode)
        {
            OnSceneStart(scene);
        }

        private void HandleSceneUnloaded(Scene scene)
        {
            OnSceneEnd(scene);
        }

        // ─── Extension Points ────────────────────────────────────────────────

        protected abstract void OnAwake();

        protected abstract void OnShutdown();

        /// <summary>
        /// Called after a scene has finished loading.
        /// Supports both single and additive scene loading.
        /// </summary>
        protected virtual void OnSceneStart(Scene scene)
        {
        }

        /// <summary>
        /// Called after a scene has finished unloading.
        /// The objects belonging to that scene have already been destroyed.
        /// </summary>
        protected virtual void OnSceneEnd(Scene scene)
        {
        }

        /// <summary>
        /// Resets the static references. Called manually or via Editor event.
        /// </summary>
        private static void ResetStatics()
        {
            m_Instance = null;
            m_ApplicationIsQuitting = false;
        }

        // ─── Editor Utilities ────────────────────────────────────────────────

#if UNITY_EDITOR
        [TitleGroup("Singleton Settings")]
        [ShowInInspector, ReadOnly, LabelText("Is Active Instance")]
        private bool m_IsActiveInstance => m_Instance == this;
#endif
    }
}