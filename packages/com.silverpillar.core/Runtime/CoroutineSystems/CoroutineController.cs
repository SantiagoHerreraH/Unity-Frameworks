using System;
using System.Collections;
using System.Collections.Generic;
using SilverPillar.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SilverPillar.EventTools
{
    /// <summary>
    /// Provides a persistent host for coroutines whose lifetime
    /// should be independent of their originating GameObject.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CoroutineController
        : PersistentSingletonComponent<CoroutineController>
    {
        private readonly HashSet<Coroutine> m_SceneBoundCoroutines = new();

        private ulong m_SceneStartVersion;

        private sealed class CoroutineData
        {
            public Coroutine Coroutine;
            public bool Completed;
        }

        // ??? Lifecycle ??????????????????????????????????????????????

        protected override void OnAwake()
        {
        }

        protected override void OnShutdown()
        {
            m_SceneBoundCoroutines.Clear();
            StopAllCoroutines();
        }

        protected override void OnSceneStart(Scene scene)
        {
            unchecked
            {
                m_SceneStartVersion++;
            }
        }

        protected override void OnSceneEnd(Scene scene)
        {
            StopSceneBoundCoroutines();
        }

        // ??? Public API ?????????????????????????????????????????????

        /// <summary>
        /// Starts a coroutine whose lifetime is bound to the
        /// CoroutineController instead of the caller.
        /// If stopOnSceneEnd is true, the coroutine is stopped
        /// when a scene is unloaded.
        /// </summary>
        public static Coroutine Run(
            IEnumerator routine,
            bool stopOnSceneEnd = false)
        {
            if (routine == null)
            {
                return null;
            }

            CoroutineController instance = Instance;

            if (instance == null ||
                !instance.gameObject.activeInHierarchy)
            {
                return null;
            }

            // Fast path: no additional tracking or wrapping.
            if (!stopOnSceneEnd)
            {
                return instance.StartCoroutine(routine);
            }

            CoroutineData data = new CoroutineData();

            data.Coroutine = instance.StartCoroutine(
                instance.ExecuteSceneBoundCoroutine(routine, data));

            // StartCoroutine can complete synchronously.
            // Only register coroutines that are still running.
            if (!data.Completed && data.Coroutine != null)
            {
                instance.m_SceneBoundCoroutines.Add(data.Coroutine);
            }

            return data.Coroutine;
        }

        /// <summary>
        /// Schedules a coroutine to execute the next time a scene
        /// is loaded.
        /// If stopOnSceneEnd is true, the coroutine is stopped when
        /// a scene is unloaded after its execution has started.
        /// </summary>
        public static Coroutine ScheduleOnSceneStart(
            IEnumerator routine,
            bool stopOnSceneEnd = false)
        {
            if (routine == null)
            {
                return null;
            }

            CoroutineController instance = Instance;

            if (instance == null ||
                !instance.gameObject.activeInHierarchy)
            {
                return null;
            }

            CoroutineData data = new CoroutineData();

            data.Coroutine = instance.StartCoroutine(
                instance.ExecuteOnSceneStart(
                    routine,
                    stopOnSceneEnd,
                    data));

            return data.Coroutine;
        }

        /// <summary>
        /// Stops a running or scheduled coroutine previously
        /// started by this controller.
        /// </summary>
        public static void Stop(Coroutine coroutine)
        {
            if (coroutine == null || !IsInitialized)
            {
                return;
            }

            CoroutineController instance = Instance;

            if (instance == null)
            {
                return;
            }

            instance.m_SceneBoundCoroutines.Remove(coroutine);
            instance.StopCoroutine(coroutine);
        }

        /// <summary>
        /// Stops all running and scheduled coroutines hosted
        /// by this controller.
        /// </summary>
        public static void StopAll()
        {
            if (!IsInitialized)
            {
                return;
            }

            CoroutineController instance = Instance;

            if (instance == null)
            {
                return;
            }

            instance.m_SceneBoundCoroutines.Clear();
            instance.StopAllCoroutines();
        }

        // ??? Coroutine Execution ????????????????????????????????????

        private IEnumerator ExecuteSceneBoundCoroutine(
            IEnumerator routine,
            CoroutineData data)
        {
            try
            {
                while (routine.MoveNext())
                {
                    yield return routine.Current;
                }
            }
            finally
            {
                data.Completed = true;

                if (data.Coroutine != null)
                {
                    m_SceneBoundCoroutines.Remove(data.Coroutine);
                }

                (routine as IDisposable)?.Dispose();
            }
        }

        private IEnumerator ExecuteOnSceneStart(
            IEnumerator routine,
            bool stopOnSceneEnd,
            CoroutineData data)
        {
            ulong scheduledVersion = m_SceneStartVersion;

            try
            {
                // Wait until the next scene has been loaded.
                while (scheduledVersion == m_SceneStartVersion)
                {
                    yield return null;
                }

                // Register only after the next scene starts.
                // Otherwise, unloading the current scene would
                // cancel the coroutine before it could execute.
                if (stopOnSceneEnd && data.Coroutine != null)
                {
                    m_SceneBoundCoroutines.Add(data.Coroutine);
                }

                while (routine.MoveNext())
                {
                    yield return routine.Current;
                }
            }
            finally
            {
                data.Completed = true;

                if (stopOnSceneEnd && data.Coroutine != null)
                {
                    m_SceneBoundCoroutines.Remove(data.Coroutine);
                }

                (routine as IDisposable)?.Dispose();
            }
        }

        // ??? Scene-Bound Coroutine Management ????????????????????????

        private void StopSceneBoundCoroutines()
        {
            if (m_SceneBoundCoroutines.Count == 0)
            {
                return;
            }

            // Snapshot the collection to prevent modification
            // during coroutine cancellation and cleanup.
            Coroutine[] coroutines =
                new Coroutine[m_SceneBoundCoroutines.Count];

            m_SceneBoundCoroutines.CopyTo(coroutines);
            m_SceneBoundCoroutines.Clear();

            foreach (Coroutine coroutine in coroutines)
            {
                StopCoroutine(coroutine);
            }
        }
    }
}