using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace SkillsExtended.DeveloperTools;

internal sealed class EditorSceneHandles
{
    internal Vector2 Center;
    internal readonly Vector2[] Ends = new Vector2[3];
    internal bool Rotate;
    internal bool Active;
    private bool _paintedActive, _paintedRotate;
    private Vector2 _paintedCenter;
    private readonly Vector2[] _paintedEnds = new Vector2[3];
    private static readonly Color[] AxisColors =
        { new(.95f, .35f, .3f), new(.35f, .95f, .45f), new(.35f, .6f, 1) };
    internal readonly VisualElement Root = new() { pickingMode = PickingMode.Ignore };
    private readonly VisualElement[] _lines = new VisualElement[9];
    private readonly VisualElement _ring = new() { pickingMode = PickingMode.Ignore };

    internal EditorSceneHandles()
    {
        Root.style.position = Position.Absolute;
        Root.style.left = Root.style.top = Root.style.right = Root.style.bottom = 0;
        Root.style.display = DisplayStyle.None;
        for (var i = 0; i < _lines.Length; i++)
        {
            var line = _lines[i] = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.position = Position.Absolute;
            line.style.height = 3;
            line.style.backgroundColor = AxisColors[i / 3];
            Root.Add(line);
        }
        var style = _ring.style;
        style.position = Position.Absolute;
        style.width = style.height = 96;
        style.borderTopWidth = style.borderBottomWidth = style.borderLeftWidth = style.borderRightWidth = 3;
        style.borderTopColor = style.borderBottomColor = style.borderLeftColor = style.borderRightColor = new Color(.85f, .75f, .35f);
        style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = 48;
        Root.Add(_ring);
    }

    private void Line(int index, Vector2 from, Vector2 to)
    {
        var delta = to - from;
        var style = _lines[index].style;
        style.width = delta.magnitude;
        style.left = (from.x + to.x - delta.magnitude) / 2;
        style.top = (from.y + to.y - 3) / 2;
        style.rotate = new UnityEngine.UIElements.Rotate(new UnityEngine.UIElements.Angle(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg));
    }

    internal void RepaintIfChanged()
    {
        var changed = Active != _paintedActive;
        if (Active)
        {
            changed |= Rotate != _paintedRotate || !Center.Equals(_paintedCenter);
            if (!Rotate)
                for (var i = 0; i < 3; i++) changed |= !Ends[i].Equals(_paintedEnds[i]);
        }
        if (!changed) return;
        _paintedActive = Active; _paintedRotate = Rotate; _paintedCenter = Center;
        for (var i = 0; i < 3; i++) _paintedEnds[i] = Ends[i];
        Root.style.display = Active ? DisplayStyle.Flex : DisplayStyle.None;
        if (!Active) return;
        _ring.style.display = Rotate ? DisplayStyle.Flex : DisplayStyle.None;
        _ring.style.left = Center.x - 48;
        _ring.style.top = Center.y - 48;
        foreach (var line in _lines) line.style.display = Rotate ? DisplayStyle.None : DisplayStyle.Flex;
        if (Rotate) return;
        for (var i = 0; i < 3; i++)
        {
            var tangent = (Ends[i] - Center).normalized;
            var cross = new Vector2(-tangent.y, tangent.x);
            Line(i * 3, Center, Ends[i]);
            Line(i * 3 + 1, Ends[i], Ends[i] - tangent * 9 + cross * 5);
            Line(i * 3 + 2, Ends[i], Ends[i] - tangent * 9 - cross * 5);
        }
    }

    internal int Pick(Vector2 pointer)
    {
        if (!Active) return -1;
        if (Rotate) return Math.Abs(Vector2.Distance(pointer, Center) - 48) < 12 ? 3 : -1;
        var best = 11f; var axis = -1;
        for (var i = 0; i < 3; i++)
        {
            var direction = Ends[i] - Center;
            if (direction.sqrMagnitude < 36) continue;
            var t = Mathf.Clamp01(Vector2.Dot(pointer - Center, direction) / direction.sqrMagnitude);
            if (t < .15f) continue;
            var distance = Vector2.Distance(pointer, Center + direction * t);
            if (distance < best) { axis = i; best = distance; }
        }
        return axis;
    }
    internal static Vector2 Project(Camera camera, VisualElement root, Vector3 position, out bool visible)
    {
        var pixel = camera.WorldToScreenPoint(position);
        visible = pixel.z > .01f;
        return RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(pixel.x, Screen.height - pixel.y));
    }
    internal static bool TryAxisDistance(Ray ray, Vector3 origin, Vector3 axis, out float distance)
    {
        return EditorHandleMath.TryAxisDistance(
            new(ray.origin.x, ray.origin.y, ray.origin.z), new(ray.direction.x, ray.direction.y, ray.direction.z),
            new(origin.x, origin.y, origin.z), new(axis.x, axis.y, axis.z), out distance);
    }
    internal static Vector3 Axis(int axis, float yaw)
    {
        var direction = EditorHandleMath.Axis(axis, yaw);
        return new Vector3(direction.X, direction.Y, direction.Z);
    }
    internal static float RotationDelta(Vector2 pivot, Vector2 previous, Vector2 current)
    {
        return EditorHandleMath.RotationDelta(new(pivot.x, pivot.y), new(previous.x, previous.y), new(current.x, current.y));
    }
}
