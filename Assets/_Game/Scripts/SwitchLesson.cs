using UnityEngine;

// Render in the same slot as puzzle hints. Active puzzle messages have priority.
internal sealed class SwitchLesson
{
    DragonCompanion dragon;
    NdogDragon element;
    float began;
    float puzzleAt=-1f;
    public void Begin(DragonCompanion companion,NdogDragon unlocked)
    {
        dragon=companion;
        element=unlocked;
        began=Time.time;
        puzzleAt=-1f;
    }

    public void Draw(bool puzzleReady)
    {
        if(!dragon || !dragon.isActiveAndEnabled || !dragon.CanCycle || Time.timeScale<=0) return;
        float age=Time.time-began;
        if(puzzleReady && puzzleAt<0) puzzleAt=Time.time;
        if(age>=9f && (!puzzleReady || Time.time-puzzleAt>=8f)) return;
        bool ice=element==NdogDragon.Glacius;
        float left=dragon.SwitchRemaining;
        string wait=left>0 ? "Jeda ganti "+left.ToString("0.0")+" dtk" : "Jeda selesai";
        string title=dragon.Active+" aktif    /    "+wait;
        string hint=age<5 ? "Tab atau GANTI untuk bertukar. Jeda tiap pergantian "+dragon.switchCooldown.ToString("0.#")+" dtk."
            : dragon.Active!=element ? "Pilih "+element+" dengan "+(ice?"2":"3")+" atau tekan GANTI saat siap."
            : age<9 && !puzzleReady ? (ice?"1 Ignis   /   2 Glacius   /   GANTI memilih naga berikutnya."
                           :"1 Ignis   /   2 Glacius   /   3 Voltra   /   Tab untuk bergilir.")
            : ice ? "Di tepi air, hadap danau lalu tekan E atau GLACIUS untuk membekukan jalur."
                  : "Dekati inti emas. Tahan E atau VOLTRA, arahkan area ke inti, lalu lepas.";
        Color old=GUI.color;
        Color tint=ice?new Color(.5f,.92f,1):new Color(1,.79f,.35f);
        float w=Mathf.Min(760,Screen.width*.57f);
        int size=Mathf.Clamp(Mathf.RoundToInt(w/36),10,20);
        float h=size*4.7f;
        Rect r=new Rect((Screen.width-w)/2,Screen.height*.215f,w,h);
        GUI.color=new Color(.04f,.045f,.09f,.94f);
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=tint;
        GUI.DrawTexture(new Rect(r.x,r.yMax-3,w*(1-Mathf.Clamp01(left/Mathf.Max(.1f,dragon.switchCooldown))),3),Texture2D.whiteTexture);
        GUI.color=Color.white;
        var label=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true,fontStyle=FontStyle.Bold,fontSize=size};
        label.normal.textColor=tint;
        GUI.Label(new Rect(r.x,r.y,w,size*1.7f),title,label);
        label.normal.textColor=Color.white;
        label.fontSize=Mathf.Max(9,size-2);
        GUI.Label(new Rect(r.x+6,r.y+size*1.48f,w-12,h-size*1.55f-3),hint,label);
        GUI.color=old;
    }
}
