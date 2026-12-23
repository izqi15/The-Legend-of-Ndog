using UnityEngine;

public enum DungeonCue
{
    Step, Sword, Hit, Growl, Roar, Hurt, Flame, Ice, Charge, Thunder,
    Loot, Seal, Rise, Victory, Defeat
}

// One instance on the existing dungeon setup. No persistent audio or extra listener.
[DisallowMultipleComponent]
public sealed class DungeonAudio : MonoBehaviour
{
    const string Root="NdogDungeon/";
    const int Voices=8;
    readonly AudioSource[] pool=new AudioSource[Voices];
    readonly float[] gains=new float[Voices];
    readonly float[] next=new float[(int)DungeonCue.Defeat+1];
    readonly AudioClip[] clips=new AudioClip[(int)DungeonCue.Defeat+1];
    AudioSource theme,battle;
    NdogMainMenu menu;
    DungeonInventory inventory;
    internal void Bind(NdogMainMenu panel,DungeonInventory bag)
    {
        menu=panel;
        inventory=bag;
    }
    bool live,paused,boss,won,lost;
    float stride,blend,musicGain,duckUntil,roarAt;
    int variation;

    public static string Track(int chapter)
    {
        switch(chapter)
        {
            case 1:return "Cinders";
            case 2:return "Frost";
            case 3:return "Tempest";
            case 4:return "Hollow";
            default:return null;
        }
    }

    AudioClip Load(string key)
    {
        var clip=Resources.Load<AudioClip>(Root+key);
        if(!clip)Debug.LogWarning("[DungeonAudio] Periksa Assets/Resources/"+Root+key+".ogg");
        return clip;
    }

    AudioSource Source(string id,bool loop=false)
    {
        var child=new GameObject(id);
        child.transform.SetParent(transform,false);
        var s=child.AddComponent<AudioSource>();
        s.playOnAwake=false;
        s.loop=loop;
        s.spatialBlend=0;
        s.volume=0;
        s.priority=loop?55:105;
        return s;
    }

    internal void Begin(ChapterOne stage,bool finale)
    {
        if(live || stage==null)return;
        live=true;
        boss=stage.IsBoss && !finale;
        won=finale;
        theme=Source("Dungeon • "+stage.ChapterNumber,true);
        theme.clip=Load(Track(stage.ChapterNumber));
        if(boss)
        {
            battle=Source("Boss • Siege",true);
            battle.clip=Load("Siege");
            boss=battle.clip!=null;
            if(boss)battle.Play();
            roarAt=1.1f;
        }
        if(!boss && theme.clip)theme.Play();
        for(int i=0;i<Voices;i++)pool[i]=Source("Dungeon FX "+i);
        for(int i=0;i<clips.Length;i++)clips[i]=Load(((DungeonCue)i).ToString());
    }

    internal void Walk(float distance,bool grounded)
    {
        if(!grounded || distance<.00001f){stride=0;return;}
        stride+=distance;
        if(stride>=1.65f)
        {
            stride%=1.65f;
            Play(DungeonCue.Step);
        }
    }

    internal void Play(DungeonCue cue)
    {
        if(!live || lost || paused)return;
        int id=(int)cue;
        float now=Time.unscaledTime;
        if(now<next[id])return;
        float gain=.52f, gap=.09f;
        int channel=-1;
        bool vary=false;
        switch(cue)
        {
            case DungeonCue.Step: gain=.30f;gap=.16f;channel=0;vary=true;break;
            case DungeonCue.Sword:gain=.43f;vary=true;break;
            case DungeonCue.Hit:gain=.51f;gap=.105f;vary=true;break;
            case DungeonCue.Growl:gain=.34f;gap=.4f;vary=true;break;
            case DungeonCue.Hurt:gain=.41f;gap=.24f;break;
            case DungeonCue.Roar:gain=.48f;gap=3;break;
            case DungeonCue.Loot:gain=.43f;break;
            case DungeonCue.Charge:gain=.28f;break;
            case DungeonCue.Flame:case DungeonCue.Ice:case DungeonCue.Thunder:
                channel=5;gain=.57f;duckUntil=now+.75f;break;
            case DungeonCue.Rise:case DungeonCue.Seal:channel=6;gain=.39f;break;
            case DungeonCue.Victory:
                if(won)return;
                won=true;
                if(boss && theme.clip)theme.Play();
                boss=false;
                roarAt=0;
                channel=7;gain=.58f;duckUntil=now+2.75f;
                break;
            case DungeonCue.Defeat:
                lost=true;
                foreach(var s in pool)s.Stop();
                channel=7;gain=.56f;
                break;
        }
        if(!clips[id])return;
        if(channel<0)
            for(int i=1;i<=4;i++)
                if(!pool[i].isPlaying){channel=i;break;}
        if(channel<0)return;
        next[id]=now+gap;
        var voice=pool[channel];
        voice.Stop();
        voice.clip=clips[id];
        // Do not consume UnityEngine.Random used by loot and gameplay.
        voice.pitch=vary ? .94f+.02f*((++variation*3)%7):1f;
        gains[channel]=gain;
        voice.volume=gain*NdogMainMenu.EffectVolume;
        voice.Play();
    }

    void SetPaused(bool value)
    {
        paused=value;
        foreach(var s in pool)Toggle(s,value);
        Toggle(theme,value);
        Toggle(battle,value);
    }

    static void Toggle(AudioSource s,bool value)
    {
        if(!s)return;
        if(value)s.Pause();else s.UnPause();
    }

    void LateUpdate()
    {
        if(!live)return;
        bool hold=!lost && ((menu && menu.DungeonPaused) || (inventory && inventory.IsOpen));
        if(hold!=paused)SetPaused(hold);
        float fx=NdogMainMenu.EffectVolume;
        for(int i=0;i<Voices;i++)pool[i].volume=fx*gains[i];
        if(hold)return;
        float dt=Time.unscaledDeltaTime;
        if(roarAt>0 && (roarAt-=dt)<=0)Play(DungeonCue.Roar);
        blend=Mathf.MoveTowards(blend,boss?1f:0f,dt*1.5f);
        float target=lost?0:Time.unscaledTime<duckUntil ? .15f : won ? .27f:.44f;
        musicGain=Mathf.MoveTowards(musicGain,target,dt*(target<musicGain?1.6f:.42f));
        float volume=musicGain*NdogMainMenu.MusicVolume;
        theme.volume=volume*(1-blend);
        if(battle)
        {
            battle.volume=volume*blend;
            if(!boss && blend<=0 && battle.isPlaying)battle.Stop();
        }
        if(lost && musicGain<=0)
        {
            if(theme.isPlaying)theme.Stop();
            if(battle && battle.isPlaying)battle.Stop();
        }
    }
}
