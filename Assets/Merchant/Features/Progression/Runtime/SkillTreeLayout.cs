using System;
using System.Collections.Generic;
using UnityEngine;

namespace Merchant.Features.Progression
{
    [Serializable]public sealed class NodePosition { public string id;public Vector2Int position; }
    public sealed class SkillTreeLayout:ScriptableObject
    {
        public List<NodePosition> positions=new List<NodePosition>();
        public Vector2Int Position(string id,Vector2Int fallback)=>positions.Find(p=>p.id==id)?.position??fallback;
    }
}
