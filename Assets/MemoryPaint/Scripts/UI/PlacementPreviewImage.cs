using UnityEngine;
using UnityEngine.UI;

namespace MemoryPaint
{
    [AddComponentMenu("")]
    public sealed class PlacementPreviewImage : Image
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if (Application.isPlaying) base.OnPopulateMesh(mesh);
            else mesh.Clear();
        }
    }
}
