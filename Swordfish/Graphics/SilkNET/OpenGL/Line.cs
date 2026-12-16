using System.Numerics;
using Swordfish.Library.Types;

namespace Swordfish.Graphics.SilkNET.OpenGL;

public class Line : Handle
{
    public Vector3 Start;
    public Vector3 End;
    public Vector4 Color;

    /// <summary>
    /// When false, the line is kept alive but skipped by the renderer.
    /// Existing callers that hide with <c>Color = Vector4.Zero</c> remain safe:
    /// zero (or negative) alpha is also treated as hidden.
    /// </summary>
    public bool Visible = true;

    private readonly ILineRenderer _lineRenderer;

    internal Line(ILineRenderer lineRenderer, Vector3 start, Vector3 end, Vector4 color)
    {
        _lineRenderer = lineRenderer;
        Start = start;
        End = end;
        Color = color;
    }

    /// <summary>
    /// True when this line should contribute vertices to a draw call.
    /// Hidden or alpha-zero lines must not write color, depth, or stencil.
    /// </summary>
    public bool ShouldDraw => Visible && Color.W > 0f;

    protected override void OnDisposed()
    {
        _lineRenderer.DeleteLine(this);
    }
}