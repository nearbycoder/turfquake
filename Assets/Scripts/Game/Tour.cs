using UnityEngine;
using static UnityEngine.Mathf;
using static Turfquake.Print;

namespace Turfquake
{
    public sealed partial class Arcade
    {
        void Stars(int n,float x,float y,float size)
        {
            for(int i=0;i<3;i++)ui.Symbol(Icon.Star,x+(size+4)*i,y,size,i<n?Gold:Swatch.RGB("425374"));
        }
        void Tour()
        {
            Backdrop(.905f);
            if(Header("Faultline tour",career.wins+" W   /   "+career.losses+" L    •    "+career.Medals+" medals")) {Go(Page.Title,1);return;}
            int end=Min(Career.Stops-1,career.stage);
            if(input.dy!=0)
            {
                stop=(stop+end+1+input.dy)%(end+1);
                audio.Tap();
            }
            if(input.dx!=0)MoveRow(3,input.dx);
            ui.Text("Season",91,145,23,Pale,1);
            for(int i=0;i<Career.Stops;i++)
            {
                float y=187+79*i;
                bool locked=i>career.stage;
                bool hot=i==stop;
                ui.Box(88,y,549,72,hot?Gold:Navy.Alpha(locked?.51f:1),11);
                if(i==career.stage)ui.Box(88,y,6,72,Red,11);
                ui.Text("0"+(i+1),118,y+23,24,hot?Ink:locked?Slate:Pale,1);
                ui.Badge(career.Rival(i),172,y+6,60,locked?.49f:1);
                ui.Text(Career.Tour[i].name,251,y+23,26,hot?Ink:locked?Pale.Alpha(.65f):Milk,0,0,237);
                if(locked)ui.Text("Locked",593,y+27,17,Slate,1,1);
                else if(i==career.stage)ui.Text("Next",596,y+26,19,hot?Ink:Gold,1,1);
                else for(int j=0;j<3;j++)
                    ui.Symbol(Icon.Star,504+j*32,y+22,26,j<career.results[i]?(hot?Ink:Gold):Pale.Alpha(.39f));
                if(ui.Tap(90,y,550,73))
                {
                    if(locked)Announce("Win the previous game to unlock");
                    else {stop=i;row=0;audio.Tap();}
                }
            }
            var e=Career.Tour[stop];
            int id=career.Rival(stop);
            var club=Club.All[id];
            ui.Box(697,148,791,579,Navy.Alpha(.93f),18);
            ui.Box(713,148,793,7,ui.primary[id]);
            ui.Gradient(719,157,783,255,ui.primary[id].Alpha(.23f),Ink.Alpha(0),true);
            ui.Badge(id,744,183,200);
            ui.Text(club.city,976,198,25,ui.trim[id],1,0,463,.09f);
            ui.Text(club.name,969,245,70,Milk,0,0,481);
            ui.Text(club.stadium,977,340,23,Pale,1);
            ui.Box(758,403,657,2,Slate);
            ui.Text("House rule",757,437,22,Gold,1);
            ui.Text(e.rule,757,478,20,Milk,2,0,668);
            ui.Symbol(Icon.Star,750,539,31,Gold);
            ui.Text(e.objective,799,541,25,Milk,1);
            bool cleared=(career.bonusMask & (1<<stop))!=0;
            ui.Text(cleared?"Cleared":"+2 bolts",1422,543,20,cleared?Mint:Gold,1,1);
            ui.Symbol(Icon.Star,750,593,31,Gold);
            ui.Text("Win by 10+ points",799,596,25,Milk,1);
            bool big=(career.medalMask & (1<<stop))!=0;
            ui.Text(big?"Cleared":"+1 bolt",1422,599,20,big?Mint:Gold,1,1);
            ui.Box(758,653,660,2,Slate);
            ui.Text("Win the game to earn a medal and advance.",757,682,17,Pale,2);
            bool play=Button(stop<career.stage?"Replay":"Play game",86,767,521,84,row==0,Icon.Play,34);
            bool open=Button("Upgrades   /   "+career.coins,642,767,454,84,row==1,Icon.Bolt,29);
            bool restart=Button("New tour",1128,767,354,84,row==2,Icon.Trophy,27);
            if(play || (input.accept && row==0)) StartMatch();
            else if(open || (input.accept && row==1) || input.current.change)Go(Page.Garage);
            else if(restart || (input.accept && row==2))Go(Page.Restart);
        }

        void Garage()
        {
            Backdrop(.92f);
            if(Header("Upgrade squad",career.coins+" bolts available")) { Go(Page.Tour);return; }
            MoveRow(5,input.dy);
            ui.Badge(career.team,118,188,373);
            ui.Text(Club.All[career.team].name,301,593,65,Milk,0,.5f,455);
            ui.Text(career.Chrome?"Chrome kit unlocked":career.Medals+" / 8 medals for chrome",305,696,21,Gold,1,.5f);
            for(int i=0;i<4;i++)
            {
                float y=164+144*i;
                bool pressed=Hover(i,572,y,907,128);
                bool active=row==i;
                int value=career.upgrades[i],price=career.Price(i);
                bool max=value>=Career.MaxUpgrade;
                ui.Box(572,y,911,131,active?Slate:Navy,18);
                ui.Box(572,y,8,131,active?Gold:Slate,18);
                ui.Text(Career.Parts[i],637,y+25,34,Milk);
                ui.Text(Career.Benefits[i],637,y+81,17,Pale,2,0,363);
                for(int j=0;j<3;j++)
                    ui.Box(1044+j*47,y+46,41,37,j<value ? Gold:Ink,8);
                ui.Text(max?"Max":price+(price==1?" bolt":" bolts"),1345,y+49,27,max?Mint:price<=career.coins?Gold:Pale,0,.5f);
                if(pressed || (active && input.accept))
                {
                    if(career.Buy(i)){Save();audio.Tap(true);Announce(Career.Parts[i]+" upgraded");}
                    else Announce(max?"Fully upgraded":"Earn more bolts by playing a game");
                }
            }
            if(Button("Back to tour",942,775,534,72,row==4,Icon.Back) || (row==4 && input.accept))Go(Page.Tour);
            ui.Text("Upgrades apply to every player on your team for this tour.",99,803,18,Pale,2,0,806);
        }

        void Results()
        {
            Backdrop(.86f);
            bool won=game.Winner==0;
            string title=tourMode?(award.title?"Tour champions":won?"Victory":"Defeat"):game.teams[game.Winner].name+" win";
            ui.Shadow(title,798,53,71,Gold,.5f,936);
            if(replay.Available && (Button("Replay",1273,56,239,60,false,Icon.Play,23) || input.current.change))
            { WatchPlay();return; }
            for(int i=0;i<2;i++)
            {
                var club=game.teams[i];
                var line=game.stats[i];
                int id=game.settings.ClubId(i);
                float x=108+706*i;
                ui.Box(x,171,662,171,ui.secondary[id],31);
                ui.Box(x,335,662,8,ui.primary[id],1);
                ui.Badge(id,x+15,140,206);
                ui.Text(club.city,x+234,208,22,ui.trim[id],1,0,211);
                ui.Text(club.name,x+227,249,43,Milk,0,0,242);
                ui.Text(line.score.ToString(),x+600,211,72,i==game.Winner?Gold:Milk,0,1,120);
                for(int j=0;j<5;j++)
                {
                    int value=j==0?line.passYards:j==1?line.rushYards:j==2?line.touchdowns:j==3?line.sacks:line.smashes;
                    ui.Text(value.ToString(),800+(i==0?-287:287),388+j*54,28,Milk,0,.5f);
                }
            }
            string[] labels={"Passing yards","Rushing yards","Touchdowns","Sacks","Aftershock hits"};
            for(int i=0;i<labels.Length;i++)
            {
                ui.Text(labels[i],800,392+i*54,21,Pale,1,.5f);
                ui.Box(451,430+i*54,698,1,Slate);
            }
            if(tourMode)
            {
                Stars(award.stars,329,670,46);
                ui.Text("+"+award.pay+" bolts",574,682,28,Gold);
                string goal=award.unlocked ? "Chrome helmets unlocked" : Career.Tour[stop].objective+"   "+award.progress+" / "+Career.Tour[stop].target;
                ui.Text(goal,1300,687,21,award.goal?Mint:Pale,1,1,480);
            }
            else ui.Text(game.playCount+" plays   /   "+(game.Overtime?"Sudden death":game.settings.Quarters+" quarters"),800,682,24,Gold,1,.5f);
            MoveRow(2,input.dx);
            if(Button(tourMode?"Continue":"Rematch",302,768,473,77,row==0,Icon.Play,31) || (input.accept && row==0))
            {
                if(tourMode)
                {
                    if(won)stop=Min(career.stage,Career.Stops-1);
                    CloseMatch();
                }
                else StartMatch();
            }
            if(Button("Main menu",814,768,473,77,row==1,Icon.Back,31) || (input.accept && row==1) || input.uiBack) Go(Page.Title);
        }
    }
}
