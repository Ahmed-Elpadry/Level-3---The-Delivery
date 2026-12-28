using UnityEditor;
using UnityEngine;

namespace Unity.AI.Assistant.ControlsModuleCheck.Editor
{
    /// <summary>
    /// Compiles only on Unity 7 when the UI Toolkit Controls module is missing. Every other
    /// Assistant assembly is excluded then, so this tells the user why the Assistant is absent.
    /// </summary>
    [InitializeOnLoad]
    static class ControlsModuleCheck
    {
        const string k_SessionKey = "Unity.AI.Assistant.ControlsModuleCheck.Warned";

        static ControlsModuleCheck()
        {
            // The message is for people in the Editor. Batch mode (CI, package validation) keeps a
            // clean log: PVP-300 rejects any line the package writes on load.
            if (Application.isBatchMode || SessionState.GetBool(k_SessionKey, false))
                return;

            SessionState.SetBool(k_SessionKey, true);
            Debug.Log("AI Assistant is disabled: it needs the UI Toolkit Controls module " +
                "(com.unity.modules.uielementscontrols). Enable it in the Package Manager under Built-in.");
        }
    }
}
