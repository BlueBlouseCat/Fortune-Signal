using Cysharp.Threading.Tasks;
using Terrain;

namespace FieldEvent
{
    public abstract class FieldEventBase
    {
        private TerrainTriggerResult m_triggerResult;

        protected FieldEventBase(Terrain.TerrainTriggerResult triggerResult)
        {
            m_triggerResult = triggerResult;
        }

        public abstract UniTask Execute();
    }
}