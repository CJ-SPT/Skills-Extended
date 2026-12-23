using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkillsExtended;

// Let native CanvasRenderer own the geometry. IL2CPP cannot safely dispatch
// the managed MaskableGraphic mesh override used by the old Mono client.
public abstract class UiMesh<T> where T : UiMesh<T>
{
    private UiMeshDriver _driver;
    private RectTransform _geometry;

    // The mesh belongs to the stretched child. The owner's pivot may be at the
    // top left (controls) or change after attachment (the outer PDA and sliders).
    protected Rect GeometryRect => _geometry.rect;
    public RectTransform rectTransform { get; private set; }
    public Transform transform => rectTransform;
    public GameObject gameObject => rectTransform.gameObject;
    public Image HitTarget { get; private set; }
    protected Color color => HitTarget ? HitTarget.canvasRenderer.GetColor() : Color.white;

    public bool raycastTarget
    {
        set
        {
            if (value && !HitTarget)
            {
                HitTarget = gameObject.AddComponent<Image>();
                HitTarget.color = Color.clear;
            }
            if (HitTarget) HitTarget.raycastTarget = value;
        }
    }

    public T Attach(GameObject owner)
    {
        rectTransform = owner.GetComponent<RectTransform>();
        var child = new GameObject("Geometry", Il2CppInterop.Runtime.Il2CppType.Of<RectTransform>());
        _geometry = child.GetComponent<RectTransform>();
        _geometry.SetParent(rectTransform, false);
        _geometry.anchorMin = Vector2.zero;
        _geometry.anchorMax = Vector2.one;
        _geometry.pivot = new Vector2(.5f, .5f);
        _geometry.sizeDelta = Vector2.zero;
        _geometry.anchoredPosition = Vector2.zero;
        _driver = child.AddComponent<UiMeshDriver>();
        _driver.Draw = OnPopulateMesh;
        return (T)this;
    }

    protected abstract void OnPopulateMesh(VertexHelper vertices);
    public void SetVerticesDirty() => _driver.Dirty = true;
}

internal static class UiMeshExtensions
{
    internal static T AddMesh<T>(this GameObject owner) where T : UiMesh<T>, new() =>
        new T().Attach(owner);
}

internal sealed class UiMeshDriver(IntPtr pointer) : MonoBehaviour(pointer)
{
    internal Action<VertexHelper> Draw;
    internal bool Dirty = true;
    private CanvasRenderer _renderer;
    private Mesh _mesh;
    private VertexHelper _vertices;

    private void Awake()
    {
        _renderer = gameObject.AddComponent<CanvasRenderer>();
        _mesh = new Mesh { name = "Skills Extended UI" };
        _vertices = new VertexHelper();
    }

    private void OnEnable() => Dirty = true;
    private void OnRectTransformDimensionsChange() => Dirty = true;

    private void LateUpdate()
    {
        if (!Dirty || Draw == null) return;
        Dirty = false;
        Draw(_vertices);
        _vertices.FillMesh(_mesh);
        _renderer.SetMaterial(Graphic.defaultGraphicMaterial, Texture2D.whiteTexture);
        _renderer.SetMesh(_mesh);
    }

    private void OnDestroy()
    {
        _vertices?.Dispose();
        if (_mesh) Destroy(_mesh);
        Draw = null;
    }
}
