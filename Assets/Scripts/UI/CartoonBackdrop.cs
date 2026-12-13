using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

// 全屏只画一个四边形。漫画层只在翻页时切换纹理，流体相位贯穿整个开场。
internal sealed class CartoonBackdrop
{
    private readonly Image surface;
    private readonly CartoonStyle style;
    private readonly Material material;
    private float spin, phase;
    private int previousMode, currentMode;

    internal CartoonBackdrop(Image surface, CartoonStyle style)
    {
        this.surface = surface;
        this.style = style;
        material = new Material(style.shader) { hideFlags = HideFlags.HideAndDontSave };
        surface.type = Image.Type.Simple;
        surface.sprite = null;
        surface.color = Color.white;
        surface.material = material;
        surface.raycastTarget = true;
    }

    internal void Dispose()
    {
        if (material != null) Object.Destroy(material);
    }

    internal void SetPages(Sprite previous, Sprite current)
    {
        if (previous == null) spin = phase = 0;
        previousMode = Bind(previous, "_Before", "_OldUV");
        currentMode = Bind(current, "_After", "_NewUV");
    }

    private int Bind(Sprite sprite, string texture, string rect)
    {
        if (sprite == null) return 0;
        material.SetTexture(texture, sprite.texture);
        material.SetVector(rect, DataUtility.GetOuterUV(sprite));
        return style.Mode(sprite);
    }

    internal void Draw(float dt, float intro, float change, float oldAlpha, float newAlpha)
    {
        spin += dt * style.spin * Mathf.Deg2Rad;
        phase += dt * style.flow;
        var rect = surface.rectTransform.rect;
        float aspect = Mathf.Max(1, rect.width) / Mathf.Max(1, rect.height);
        float pulse = 4 * change * (1 - change) * style.pulse;
        float scale = 1 + style.push * (1-change) * (1-change);
        var frame = style.artRect;
        material.SetVector("_View", new Vector4(style.center.x,style.center.y,aspect,style.zoom));
        material.SetVector("_Clock", new Vector4(spin,phase,intro,pulse));
        material.SetVector("_Swirl", new Vector4(style.twist,style.detail,style.turbulence,style.contrast));
        material.SetVector("_Finish", new Vector4(style.shine,style.lineWidth,style.brightness,style.vignette));
        material.SetVector("_Rim", style.rim);
        material.SetVector("_Core", style.core);
        material.SetVector("_Shadow", style.shadow);
        material.SetVector("_Glint", style.glint);
        material.SetVector("_Frame", new Vector4(frame.xMin,frame.yMin,frame.xMax,frame.yMax));
        material.SetVector("_Ink", new Vector4(style.black,style.ink,style.shade,0));
        material.SetVector("_Light", new Vector4(scale,0,0,0));
        material.SetVector("_Page", new Vector4(oldAlpha,previousMode,newAlpha,currentMode));
    }
}
