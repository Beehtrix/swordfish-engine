using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Swordfish.Graphics;
using Swordfish.Graphics.SilkNET.OpenGL;
using Swordfish.Graphics.SilkNET.OpenGL.Renderers;
using Xunit;

namespace Swordfish.Tests;

public class LineRendererVisibilityTests
{
    private sealed class StubLineRenderer : ILineRenderer
    {
        public readonly List<Line> Lines = [];

        public Line CreateLine(bool alwaysOnTop = false)
        {
            return CreateLine(Vector3.Zero, Vector3.Zero, Vector4.One, alwaysOnTop);
        }

        public Line CreateLine(Vector3 start, Vector3 end, bool alwaysOnTop = false)
        {
            return CreateLine(start, end, Vector4.One, alwaysOnTop);
        }

        public Line CreateLine(Vector3 start, Vector3 end, Vector4 color, bool alwaysOnTop = false)
        {
            // alwaysOnTop is recorded only so tests can assert the create overloads
            // still accept it; draw filtering is independent of that flag.
            _ = alwaysOnTop;
            var line = new Line(this, start, end, color);
            Lines.Add(line);
            return line;
        }

        public void DeleteLine(Line line)
        {
            Lines.Remove(line);
        }
    }

    [Fact]
    public void NewLineIsVisibleAndShouldDraw()
    {
        var renderer = new StubLineRenderer();
        Line line = renderer.CreateLine(Vector3.Zero, Vector3.UnitX, new Vector4(1f, 0f, 0f, 1f));

        Assert.True(line.Visible);
        Assert.True(line.ShouldDraw);
    }

    [Theory]
    [InlineData(0f)]
    [InlineData(-0.1f)]
    public void ZeroOrNegativeAlphaDoesNotDraw(float alpha)
    {
        var renderer = new StubLineRenderer();
        Line line = renderer.CreateLine(Vector3.Zero, Vector3.UnitY, new Vector4(1f, 1f, 1f, alpha));

        Assert.True(line.Visible);
        Assert.False(line.ShouldDraw);
    }

    [Fact]
    public void PartialAlphaStillDraws()
    {
        var renderer = new StubLineRenderer();
        Line line = renderer.CreateLine(Vector3.Zero, Vector3.UnitZ, new Vector4(0f, 1f, 0f, 0.25f));

        Assert.True(line.ShouldDraw);
    }

    [Fact]
    public void VisibleFlagHidesWithoutChangingColorOrDisposing()
    {
        var renderer = new StubLineRenderer();
        Line line = renderer.CreateLine(Vector3.Zero, Vector3.One, new Vector4(0.2f, 0.4f, 0.6f, 0.8f));
        Vector4 color = line.Color;

        line.Visible = false;
        Assert.False(line.ShouldDraw);
        Assert.Equal(color, line.Color);
        Assert.Contains(line, renderer.Lines);

        line.Visible = true;
        Assert.True(line.ShouldDraw);
        Assert.Contains(line, renderer.Lines);
    }

    [Fact]
    public void Vector4ZeroHideToggleDoesNotAllocateOrDispose()
    {
        var renderer = new StubLineRenderer();
        Line line = renderer.CreateLine(Vector3.Zero, Vector3.UnitX, Vector4.One);
        Vector4 visible = new(1f, 0.5f, 0f, 1f);

        for (var i = 0; i < 8; i++)
        {
            line.Color = Vector4.Zero;
            Assert.False(line.ShouldDraw);

            line.Color = visible;
            Assert.True(line.ShouldDraw);
        }

        Assert.Single(renderer.Lines);
        Assert.Same(line, renderer.Lines[0]);
    }

    [Fact]
    public void CollectVisibleDrawsSkipsHiddenAndZeroAlphaKeepsVisibleIndices()
    {
        var renderer = new StubLineRenderer();
        Line visible = renderer.CreateLine(Vector3.Zero, Vector3.UnitX, new Vector4(1f, 0f, 0f, 1f));
        Line zeroAlpha = renderer.CreateLine(Vector3.Zero, Vector3.UnitY, Vector4.Zero);
        Line hidden = renderer.CreateLine(Vector3.Zero, Vector3.UnitZ, new Vector4(0f, 1f, 0f, 1f));
        Line partial = renderer.CreateLine(Vector3.Zero, Vector3.One, new Vector4(0f, 0f, 1f, 0.5f));
        Line alwaysOnTopStyle = renderer.CreateLine(Vector3.One, Vector3.UnitX, new Vector4(1f, 1f, 0f, 1f), alwaysOnTop: true);

        hidden.Visible = false;

        var offsets = new List<int>();
        var counts = new List<uint>();
        int drawn = GLLineRenderer.CollectVisibleDraws(renderer.Lines, offsets, counts);

        Assert.Equal(3, drawn);
        Assert.Equal([0, 6, 8], offsets);
        Assert.Equal([2u, 2u, 2u], counts);
        Assert.True(visible.ShouldDraw);
        Assert.False(zeroAlpha.ShouldDraw);
        Assert.False(hidden.ShouldDraw);
        Assert.True(partial.ShouldDraw);
        Assert.True(alwaysOnTopStyle.ShouldDraw);
    }

    [Fact]
    public void CollectVisibleDrawsReturnsEmptyWhenEveryLineIsHidden()
    {
        var renderer = new StubLineRenderer();
        renderer.CreateLine(Vector3.Zero, Vector3.UnitX, Vector4.Zero);
        Line flagged = renderer.CreateLine(Vector3.Zero, Vector3.UnitY, Vector4.One);
        flagged.Visible = false;

        var offsets = new List<int>();
        var counts = new List<uint>();

        Assert.Equal(0, GLLineRenderer.CollectVisibleDraws(renderer.Lines, offsets, counts));
        Assert.Empty(offsets);
        Assert.Empty(counts);
    }

    [Fact]
    public void LineShaderDiscardsZeroAlphaFragments()
    {
        string source = File.ReadAllText("assets/shaders/lines.glsl");

        Assert.Contains("VertexColor.a <= 0.0", source);
        Assert.Contains("discard;", source);
        Assert.Contains("return VertexColor;", source);
    }
}
