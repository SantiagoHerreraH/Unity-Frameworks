using UnityEngine;

namespace SilverPillar.Core
{
    public class DebugTools
    {
        public static void Log(string message, LogType logType)
        {
            switch (logType)
            {
                case LogType.Error:
                    Debug.LogError(message);
                    break;
                case LogType.Assert:
                    Debug.LogAssertion(message);
                    break;
                case LogType.Warning:
                    Debug.LogWarning(message);
                    break;
                case LogType.Log:
                    Debug.Log(message);
                    break;
                case LogType.Exception:
                    Debug.LogException(new System.Exception(message));
                    break;
                default:
                    break;
            }
        }
    }
}
