using System;
using UnityEditor;
using UnityEngine;

namespace SLG.Editor.UI.Binding
{
    // Local recovery state survives domain reloads and editor restarts, but is not shipped/versioned.
    [FilePath("Library/SLG/UIBindingJob.asset", FilePathAttribute.Location.ProjectFolder)]
    public sealed class UIBindingJobStore : ScriptableSingleton<UIBindingJobStore>
    {
        [Serializable]
        public sealed class Job
        {
            public Target[] targets;
            public string source;
            public bool failed;
        }

        [Serializable]
        public sealed class Target
        {
            public string manifestGuid;
            public string signature;
        }

        [SerializeField] private Job job;
        [SerializeField] private bool hasJob;
        [SerializeField] private string status = "请选择或创建绑定配置。";
        public Job Current => hasJob ? job : null;
        public string Status => status;

        public void Set(Job next, string message)
        {
            job = next;
            hasJob = next != null;
            status = message;
            Save(true);
        }
    }
}
