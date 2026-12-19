using System.Collections.Generic;
using UnityEngine;

internal sealed class MapRenderResources : MonoBehaviour
{
    readonly List<Object> owned = new();

    internal T Own<T>(T resource) where T : Object
    {
        owned.Add(resource);
        return resource;
    }

    internal void Release()
    {
        foreach (Object resource in owned)
        {
            if (resource == null) continue;
            if (Application.isPlaying) Destroy(resource);
            else DestroyImmediate(resource);
        }
        owned.Clear();
    }

    void OnDestroy() => Release();
}
