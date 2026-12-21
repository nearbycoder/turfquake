using UnityEngine;
using static UnityEngine.Mathf;

namespace Turfquake
{
    public sealed class SoundDesk
    {
        readonly GameObject node;
        readonly Preferences prefs;
        readonly AudioSource music,crowd,bus;
        readonly AudioClip[] sounds=new AudioClip[labels.Length];
        bool musicStarted, crowdStarted;
        float wait, roar;
        int n;
        static readonly string[] labels={"Tick","Lock","Hut","Air","Catch","Whistle","Impact0","Impact1","Impact2","Charge","Score","Horn","Roar"};
        public SoundDesk(Preferences config, bool silent)
        {
            prefs=config;
            if(silent) return;
            node=new GameObject("Stadium PA");
            for(int i=0;i<labels.Length;i++) sounds[i]=Resources.Load<AudioClip>("Audio/"+labels[i]);
            bus=node.AddComponent<AudioSource>();
            bus.playOnAwake=false;
            music=Loop("Faultline");
            crowd=Loop("Crowd");
        }
        AudioSource Loop(string name)
        {
            var src=node.AddComponent<AudioSource>();
            src.clip=Resources.Load<AudioClip>("Audio/"+name);
            src.volume=0;src.loop=true;src.playOnAwake=false;
            return src;
        }
        static void StartLoop(AudioSource source, ref bool started)
        {
            if(started || source.clip.loadState!=AudioDataLoadState.Loaded) return;
            source.Play();
            started=true;
        }
        public void Frame(float dt,bool field,bool action)
        {
            if(!node) return;
            StartLoop(music,ref musicStarted);
            StartLoop(crowd,ref crowdStarted);
            wait=Max(wait-dt,0);
            roar=Max(roar-dt*.48f,0);
            float sfx=prefs.mute?0:prefs.sound*.2f;
            float bg=prefs.mute?0:prefs.music*.2f;
            music.volume=MoveTowards(music.volume,bg*(field?(action?.115f:.29f):.53f),dt*2f);
            crowd.volume=MoveTowards(crowd.volume,field?sfx*((action?.29f:.16f)+.22f*roar):0,dt*1.18f);
            bus.volume=sfx;
        }
        void Fire(int id,float gain)
        {
            if(node && !prefs.mute && sounds[id].loadState==AudioDataLoadState.Loaded)
                bus.PlayOneShot(sounds[id],gain);
        }
        public void Tap(bool confirm=false)=>Fire(confirm?1:0,confirm?.54f:.33f);
        public void Play(Signal cue)
        {
            switch(cue.type)
            {
                case Cue.Lock: Tap(true);break;
                case Cue.Ready: Fire(0,.36f);break;
                case Cue.Hike:Fire(2,.72f); Fire(4,.32f);break;
                case Cue.Charge:case Cue.Throw:case Cue.Spin:case Cue.Jump:case Cue.Dive:
                    if(wait<=0){Fire(3,cue.type==Cue.Throw?.52f:.26f);wait=.045f;}break;
                case Cue.Catch: Fire(4,.83f);roar=.56f;break;
                case Cue.Pick: Fire(4,.95f);Fire(12,.56f);roar=1;break;
                case Cue.Swat: Fire(4,.56f);break;
                case Cue.Hit:case Cue.Flatten:case Cue.Break:
                    if(wait<=0 || cue.force>.55f)
                    {
                        Fire(6+n++%3,Min(.9f,cue.force*.77f));
                        wait=.065f;roar=Max(roar,cue.force*.5f);
                    }
                    break;
                case Cue.Whistle:Fire(5,.34f);break;
                case Cue.Powered:Fire(9,.56f);break;
                case Cue.Score: Fire(10,.79f);Fire(12,.73f);roar=1;break;
                case Cue.Horn:Fire(11,.62f);break;
                case Cue.Turnover:case Cue.First:
                    Fire(5,.28f);Fire(12,.48f);Fire(1,.5f);break;
                case Cue.Kick: Fire(7,.34f);Fire(3,.46f);break;
            }
        }
        public void Release(){ if(node) Object.Destroy(node); }
    }
}
