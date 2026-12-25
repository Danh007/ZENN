/*
 * IMobileDragInputProvider: shared drag input. InputVector's meaning depends on the source
 * (joystick: stick position; camera swipe: movement this frame).
 */
using UnityEngine;
namespace ZENN.Core
{
    public interface IMobileDragInputProvider
    {
        bool IsDragging { get; }
        Vector2 InputVector { get; }
    }
}