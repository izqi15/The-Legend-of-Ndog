using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class AbyssEpilogue : MonoBehaviour
{
    float time;
    bool rolling;
    const float Credits=8, End=17;

    public IEnumerator Play(Transform hero)
    {
        Camera cam=Camera.main;
        if(!cam || !hero) yield break;
        var dragons=GetComponent<DragonCompanion>();
        GetComponent<PrototypeSetup>().enabled=false;
        GetComponent<CombatSystem>().enabled=false;
        GetComponent<DungeonInventory>().enabled=false;
        dragons.enabled=false;
        foreach(var canvas in GetComponentsInChildren<Canvas>()) canvas.enabled=false;
        var actors=dragons.EndingCast();
        var controller=hero.GetComponent<CharacterController>();
        if(controller) controller.enabled=false;
        var fallen=FindAnyObjectByType<MalgrathBoss>();
        bool atCamp=GetComponent<CampJourney>().InCamp;
        Vector3 center=transform.TransformPoint(new Vector3(0,.06f,atCamp ? -2f : 10f));
        if(fallen) fallen.transform.position=center+Vector3.forward*3;
        hero.SetPositionAndRotation(center-Vector3.forward*2,Quaternion.identity);
        var halo=new GameObject("First light").AddComponent<Light>();
        halo.transform.position=center+Vector3.up*3;
        halo.range=12;
        halo.color=new Color(1,.72f,.32f);
        halo.shadows=LightShadows.None;
        rolling=true;
        while(time<End)
        {
            time+=Time.unscaledDeltaTime;
            bool skip=(Keyboard.current!=null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
                (Touchscreen.current!=null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) ||
                (Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame);
            if(skip && time>.6f)
            {
                if(time<Credits) time=Credits;
                else if(time>Credits+.5f) break;
            }
            float f=Mathf.SmoothStep(0,1,time/5);
            Vector3 focus=center+Vector3.up*1.2f+Vector3.forward*Mathf.Lerp(2.8f,-1.7f,f);
            cam.transform.position=focus+new Vector3(5-7*f,4+2*f,-10);
            cam.transform.LookAt(focus);
            cam.orthographicSize=Mathf.Lerp(3.3f,4.7f,f);
            halo.intensity=1+5*f;
            if(fallen) fallen.transform.position=center+Vector3.forward*3-Vector3.up*(5*f*f);
            hero.rotation=Quaternion.Euler(0,180*Mathf.SmoothStep(0,1,(time-3)/2),0);
            for(int i=0;i<actors.Length;i++)
            {
                float a=i*Mathf.PI*2/3+time*1.4f;
                Vector3 orbit=new Vector3(Mathf.Cos(a)*3,2.1f,Mathf.Sin(a)*3);
                Vector3 rest=new Vector3((i-1)*2.3f,i==1?2.9f:1.36f,-1.65f);
                actors[i].position=center+Vector3.Lerp(orbit,rest,f)+Vector3.up*.18f*Mathf.Sin(i+time*3);
                actors[i].rotation=Quaternion.Slerp(Quaternion.LookRotation(-new Vector3(orbit.x,0,orbit.z)),Quaternion.Euler(0,180,0),f);
            }
            dragons.EndingWings(time);
            yield return null;
        }
        rolling=false;
        Destroy(halo.gameObject);
    }
    void OnGUI()
    {
        if(!rolling) return;
        var old=GUI.color;
        float w=Screen.width,h=Screen.height;
        GUI.color=new Color(.024f,.01f,.06f,.92f);
        GUI.DrawTexture(new Rect(0,0,w,h*.105f),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(0,h*.8f,w,h*.2f),Texture2D.whiteTexture);
        if(time>=Credits)
        {
            GUI.color=new Color(.023f,.012f,.055f,.91f);
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
            TextAt("THE LEGEND OF NDOG",.17f,.062f,true);
            TextAt("Hatch Your Destiny, Forge Your Legend.",.28f,.032f,false);
            TextAt("TIM PENGEMBANG",.41f,.032f,true);
            TextAt("Damar Ghulamul Abror",.49f,.036f,false);
            TextAt("Mohamad Izza Assidiqi",.55f,.036f,false);
            TextAt("Haidar Hanif Wahyudi",.61f,.036f,false);
            TextAt("Abdullah Azzam Rabbani",.67f,.036f,false);
            TextAt("Terima kasih sudah bermain.",.81f,.035f,true);
        }
        else TextAt(time<3.4f?"Malgrath tumbang. Sunyi kembali menyelimuti Abyss.":
            "Keeper, Ignis, Glacius dan Voltra pulang bersama.",.835f,.035f,true);
        TextAt(time<Credits?"Spasi / Ketuk untuk kredit":"Spasi / Ketuk untuk kembali ke Camp",.935f,.025f,false);
        GUI.color=old;
    }
    void TextAt(string message,float y,float size,bool gold)
    {
        GUI.color=Color.white;
        var s=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,
            fontSize=Mathf.Max(10,Mathf.RoundToInt(Mathf.Min(Screen.height,Screen.width/1.24f)*size)),
            fontStyle=gold ? FontStyle.Bold:FontStyle.Normal,wordWrap=true};
        s.normal.textColor=gold ? new Color(1,.78f,.36f):Color.white;
        GUI.Label(new Rect(0,y*Screen.height,Screen.width,Screen.height*size*1.65f),message,s);
    }
}
