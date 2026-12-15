using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 与当前场景一同卸载，音量保存在跨场景的 SVAudio。
[DefaultExecutionOrder(-500)]
public sealed class SVVolumePanel : MonoBehaviour
{
    static SVVolumePanel active;
    static readonly Color Ink=new Color(.052f,.045f,.045f,.97f);
    static readonly Color Paper=new Color(1,.969f,.91f);
    static readonly Color Red=new Color(.84f,.182f,.152f);
    bool menu;
    RectTransform tab, panel;
    TMP_Text title;

    public static void Install(int scene)
    {
        if (scene<0 || scene>2 || !SVAudio.Instance) return;
        var root=new GameObject("音量设置",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=root.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=30000;
        var scale=root.GetComponent<CanvasScaler>();
        scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1920,1080);
        scale.matchWidthOrHeight=.5f;
        active=root.AddComponent<SVVolumePanel>();
        active.menu=scene==0;
        active.Build();
    }
    public static bool BlocksMenu => active && active.menu &&
        (active.panel.gameObject.activeSelf || RectTransformUtility.RectangleContainsScreenPoint(active.tab,GameInput.Pointer));
    public static bool Expanded => active && active.panel.gameObject.activeSelf;

    static RectTransform Box(Transform parent,string label,float x,float y,float w,float h)
    {
        var rect=new GameObject(label,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.zero;
        rect.anchoredPosition=new Vector2(x,y);
        rect.sizeDelta=new Vector2(w,h);
        return rect;
    }
    static Image Paint(RectTransform rect,Color color)
    {
        var img=rect.gameObject.AddComponent<Image>();
        img.color=color;
        return img;
    }
    static TMP_Text Text(Transform parent,string label,float x,float y,float w,float h,int size)
    {
        var rect=Box(parent,label,x,y,w,h);
        var tmp=rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (SVAudio.Instance.font) tmp.font=SVAudio.Instance.font;
        tmp.raycastTarget=false;
        tmp.color=Paper;
        tmp.fontSize=size;
        tmp.alignment=TextAlignmentOptions.Center;
        tmp.text=label;
        return tmp;
    }
    void Build()
    {
        tab=Box(transform,"音量",42,40,162,56);
        var background=Paint(tab,Ink);
        Paint(Box(tab,"朱线",0,0,6,56),Red).raycastTarget=false;
        title=Text(tab,"音量设置",0,0,162,56,27);
        var button=tab.gameObject.AddComponent<Button>();
        button.targetGraphic=background;
        button.onClick.AddListener(()=>{ Toggle(!Expanded); SVAudio.Play(SVCue.Pause); });
        panel=Box(transform,"音量面板",42,108,470,366);
        Paint(panel,Ink);
        Paint(Box(panel,"上沿",0,361,470,5),Red);
        string[] labels={"总音量","音乐","音效","环境","界面"};
        for(int row=0;row<labels.Length;row++)
        {
            int i=row;
            float y=282-i*62;
            Text(panel,labels[i],14,y,106,56,25);
            var number=Text(panel,"",374,y,82,56,23);
            var track=Box(panel,labels[i],136,y+6,230,44);
            Paint(track,Color.clear);
            Paint(Box(track,"轨道",0,19,230,6),new Color(.37f,.34f,.31f));
            var fill=Box(track,"进度",0,0,0,0);
            Paint(fill,Red);
            fill.offsetMin=new Vector2(0,19);
            fill.offsetMax=new Vector2(0,-19);
            var knob=Box(track,"滑块",0,0,12,0);
            knob.pivot=new Vector2(.5f,.5f);
            knob.anchoredPosition=Vector2.zero;
            knob.sizeDelta=new Vector2(12,-16);
            var thumb=Paint(knob,Paper);
            var slider=track.gameObject.AddComponent<Slider>();
            slider.fillRect=fill;
            slider.handleRect=knob;
            slider.targetGraphic=thumb;
            slider.value=SVAudio.GetVolume(i);
            number.text=Mathf.RoundToInt(slider.value*100)+"%";
            slider.onValueChanged.AddListener(value=>{
                SVAudio.Instance.SetVolume(i,value);
                number.text=Mathf.RoundToInt(value*100)+"%";
            });
        }
        Toggle(false);
        tab.gameObject.SetActive(menu);
    }

    void Toggle(bool show)
    {
        if (!show && Expanded) PlayerPrefs.Save();
        panel.gameObject.SetActive(show);
        title.text=show ? "收起设置" : "音量设置";
    }

    void LateUpdate()
    {
        bool visible=menu || PausePanelController.VolumeAccessible;
        if (!visible || GameInput.CancelPressed)
        {
            if (Expanded) Toggle(false);
        }
        if (tab.gameObject.activeSelf!=visible) tab.gameObject.SetActive(visible);
    }
    void OnDestroy()
    {
        if (active!=this) return;
        PlayerPrefs.Save();
        active=null;
    }
}
