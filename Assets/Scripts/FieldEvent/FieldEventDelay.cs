using Cysharp.Threading.Tasks;
using Terrain;

namespace FieldEvent
{
    public class FieldEventDelay : FieldEventBase
    {
        public FieldEventDelay(TerrainTriggerResult triggerResult) : base(triggerResult)
        {
        }

        public override async UniTask Execute()
        {
            await UniTask.Delay(1000);
        }
    }
}