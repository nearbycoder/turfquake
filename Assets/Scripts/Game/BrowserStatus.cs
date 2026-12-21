#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace Turfquake
{
    public sealed partial class Arcade
    {
        [DllImport("__Internal")]
        static extern void TQ_Status(string screen, string phase, int people, string description);

        int lastStatus=-1;
        void DescribeGame()
        {
            // Only send menu changes and public scoreboard changes to the page.
            int seats=input.Count;
            int state=(((int)page*8+(int)(game?.phase??0))*5+seats)*2+(game?.InAir==true?1:0);
            int key=state*1000000+(game?.stats[0].score??0)*1000+(game?.stats[1].score??0);
            if(key==lastStatus) return;
            lastStatus=key;
            string stage=live ? game.InAir ? "Flight" : game.phase.ToString() : "";
            string info="Turfquake. "+page+". ";
            if(page==Page.Title) info+="Choose a mode with W and S. Press Enter to select.";
            if(live) info+=stage+". "+game.teams[0].name+" "+game.stats[0].score+", "+
                game.teams[1].name+" "+game.stats[1].score+". Press P to pause.";
            TQ_Status(page.ToString(),stage,seats,info);
        }
    }
}
#endif
