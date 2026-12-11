// Adapted from the upstream tooltip interface; Merchant uses a small uGUI view.
// MIT, Copyright (c) 2026 Daria Romanko. See LICENSE.txt and THIRD_PARTY.md.
using UnityEngine;
using UnityEngine.UI;

namespace Merchant.Features.Progression
{
    public sealed class SkillTooltip:MonoBehaviour
    {
        public GameObject panel;public Text text;
        SkillNodeData current;SkillTreeRuntime runtime;
        public void Show(SkillNodeData node,SkillTreeRuntime source,RectTransform anchor){current=node;runtime=source;panel.SetActive(true);RefreshCurrent();}
        public void Hide(){current=null;panel.SetActive(false);}
        public void RefreshCurrent(){if(current!=null&&runtime)text.text=runtime.Describe(current);}
    }
}
