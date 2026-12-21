using UnityEngine;
using static UnityEngine.Mathf;
using static Turfquake.Print;

namespace Turfquake
{
    public sealed partial class Arcade
    {
        static readonly string[] MainItems={"Quick play","Career","Practice","How to play","Options"};
        static readonly Icon[] MainIcons={Icon.Play,Icon.Trophy,Icon.Target,Icon.Book,Icon.Gear};
        static readonly string[] MainHints={
            "Pick a team. Play a full game against friends or bots.",
            "Beat seven rivals and build a championship squad.",
            "Learn the playbook with unlimited time between snaps.",
            "See controls, scoring rules and tips for big hits.",
            "Tune difficulty, quarter length, sound and camera."
        };
        void Title()
        {
            ui.Photo();
            ui.Gradient(ui.Left,ui.Top,WideRatio(925),ui.Tall,Ink.Alpha(.57f),Ink.Alpha(0));
            ui.Gradient(ui.Left,ui.Bottom-222,ui.Wide,222,Ink.Alpha(0),Ink.Alpha(.97f),true);
            float slide=Pow(1-Clamp01(age*4.2f),3)*79;
            ui.Logo(46-slide,22,640);
            MoveRow(MainItems.Length,input.dy);
            bool confirm=input.accept;
            for(int i=0;i<MainItems.Length;i++)
            {
                float y=400+i*72,x=122-i*10-slide*.4f;
                if (Hover(i,x-14,y-3,478,67)) {row=i;confirm=true;}
                bool active=row==i;
                if(active)
                {
                    float dx=Sin(time*4)*3;
                    ui.Box(x-17,y+7,476,62,Red,14);
                    ui.Box(x-25,y,500,62,Gold,14);
                    ui.Box(x-15,y,477,3,Milk.Alpha(.65f));
                    ui.Box(x+489,y,18,62,Gold,14);
                    ui.Box(x+514,y,7,62,Gold,14);
                    ui.Symbol(Icon.Next,x+412+dx,y+13,37,Ink);
                    ui.Dots(x+315,y+13,97,49,Ink.Alpha(.12f));
                }
                else
                {
                    ui.Box(x-18,y,439,60,Navy.Alpha(.75f),14);
                    ui.Box(x-18,y+57,439,3,Slate.Alpha(.74f),1);
                }
                Color color=active?Ink:Milk;
                ui.Symbol(MainIcons[i],x+9,y+11,40,active?Ink:Pale);
                ui.Text(MainItems[i],x+69,y+(active?12:15),active?38:30,color);
            }
            ui.Text(MainHints[row],78,779,18,Milk,2,0,655);
            ui.Box(ui.Left,823,ui.Wide,ui.Bottom-822,Ink.Alpha(.79f));
            ui.Box(ui.Left,823,ui.Wide,2,Slate.Alpha(.85f));
            ui.Bolt(71,840,63);
            ui.Text(input.touchMode ? "Tap a mode to play":input.current.IsPad?"D-pad   /   A to select":"W S   /   Enter to select",149,851,21,Milk,1,0,428,.04f);
            ui.Text("1–4 LOCAL PLAYERS",744,850,21,Pale,1,.5f);
            ui.Text(input.touchMode?"Connect a controller to join":"Join with  1  /  2  or controller Menu",1518,851,21,Gold,1,1,559,.02f);
            if(TileIcon(config.mute?Icon.Off:Icon.Sound,1481,menuTop+8,61))
            {
                config.mute=!config.mute; Save(); audio.Tap();
            }
            if(confirm)
            {
                if(row<3) Setup((Mode)row);
                else Go(row==3?Page.Guide:Page.Options);
            }
        }
        float WideRatio(float end) => end-ui.Left;
        void Preview(float dt)
        {
            view ??= new FieldView(camera);
            if (preview==null)
            {
                preview=new Match(new MatchSettings{home=home,away=away});
                view.Bind(preview);
            }
            view.ShowTeams(home,away,time,dt,config.chrome && career.Chrome);
        }

        void CycleClub(int side,int delta)
        {
            if(delta==0) return;
            if(side==0) {do {home=(home+delta+8)%8;} while (home==away && !tourMode);}
            else {do {away=(away+delta+8)%8;} while (away==home);}
            if(tourMode) away=home==7?0:home+1;
            audio.Tap();
        }
        void Matchup()
        {
            ui.Gradient(ui.Left,ui.Top,ui.Wide,350-ui.Top,Ink.Alpha(.99f),Ink.Alpha(0),true);
            ui.Gradient(ui.Left,370,ui.Wide,227,Ink.Alpha(0),Ink.Alpha(.97f),true);
            ui.Box(ui.Left,597,ui.Wide,ui.Bottom-595,Ink.Alpha(.973f));
            string tag=tourMode ? "Pick your club" : practice ? "Unlimited drills" : Preferences.Levels[config.level]+"   /   "+Preferences.Seconds[config.length]+"s quarters";
            if (Header(tourMode?"New career":practice?"Practice":"Matchup",tag)) {Go(Page.Title,(int)mode);return;}
            if(!tourMode && (input.dy!=0 || input.tabL || input.tabR)) {row=1-row;audio.Tap();}
            bool start=input.accept;
            if(tourMode) row=0;
            if(input.dx!=0)
            {
                if(input.current.Active && input.current.team==1 && !tourMode) row=1;
                CycleClub(row,input.dx);
            }
            ui.Box(726,283,141,111,Ink.Alpha(.92f),20);
            ui.Box(726,394,141,6,Red,2);
            ui.Shadow("VS",805,297,77,Gold);
            for(int side=0;side<2;side++)
            {
                int id=side==0?home:away;
                float x=side==0?342:1258;
                var club=Club.All[id];
                bool hot=row==side;
                bool canChange=side==0 || !tourMode;
                ui.Box(x-174,124,343,41,hot?Gold:Ink,10);
                ui.Text(side==0?(tourMode?"Your club":"Home"):(tourMode?"First rival":"Away"),x,134,21,hot?Ink:Milk,1,.5f,314,.06f);
                if(canChange)
                {
                    if(ui.Tap(x-187,125,374,329)) row=side;
                    if(TileIcon(Icon.Prev,x-275,276,62,hot)) { row=side;CycleClub(side,-1); }
                    if(TileIcon(Icon.Next,x+205,276,62,hot)) { row=side;CycleClub(side,1); }
                }
                ui.Box(x-267,447,532,121,ui.secondary[id].Alpha(.94f),23);
                ui.Box(x-267,560,532,9,ui.primary[id],1);
                ui.Badge(id,x-260,425,151);
                ui.Text(club.city,x-90,461,22,ui.trim[id],1,0,310,.05f);
                ui.Text(club.name,x-96,489,56,Milk,0,0,337);
                string[] r={"Speed","Power","Hands"};
                for(int j=0;j<3;j++)
                {
                    float lx=x-255+j*175;
                    int value=j==0?club.pace:j==1?club.muscle:club.hands;
                    ui.Text(r[j],lx,589,18,Pale,1);
                    ui.Text(value.ToString(),lx+144,586,21,Milk,0,1);
                    for(int v=0;v<10;v++)ui.Box(lx+v*15,617,12,11,v<value?(hot?Gold:ui.primary[id]):Slate,2);
                }
            }
            ui.Text(Club.All[home].trait,342,647,17,Milk,2,.5f,470);
            ui.Text(Club.All[away].trait,1258,647,17,Milk,2,.5f,470);
            ui.Text(input.touchMode?"Tap arrows to change teams":"Left / Right     Team       Up / Down     Side",800,598,17,Pale,1,.5f,456);
            SeatsBar(180,688,1240,true);
            if(input.current.change && input.current.Active && !tourMode)
                input.Side(input.current,1-input.current.team);
            ui.Text(tourMode?"All players join your club":"Tap a seat to change sides",78,810,19,Pale,1);
            ui.Text(input.touchMode?"Menu on a pad to join":"1 / 2 / Menu to join",1518,810,19,Pale,1,1);
            start|=Button(tourMode?"Start tour":practice?"Take the field":"Kick off",565,775,459,78,true,Icon.Play,36);
            if(start)
            {
                if(tourMode) { career.Start(home);stop=0;Save();Go(Page.Tour); }
                else StartMatch();
            }
        }

        void Pause()
        {
            Backdrop(.77f);
            if(input.pause || Header("Time out",game.teams[0].code+"  "+game.stats[0].score+"    /    "+game.stats[1].score+"  "+game.teams[1].code))
                { Go(Page.Play);return; }
            string finish=practice?"End practice":"Leave game";
            bool canReview=replay.Available;
            string[] choices=canReview ? new[]{"Resume","Players & sides","How to play","Options","Instant replay",finish} :
                new[]{"Resume","Players & sides","How to play","Options",finish};
            MoveRow(choices.Length,input.dy);
            int go=input.accept?row:-1;
            for(int i=0;i<choices.Length;i++)
            {
                float y=canReview?181+i*94:198+i*108;
                float height=canReview?72:83;
                if(Hover(i,108,y,513,height))go=i;
                if(Button(choices[i],108,y,513,height,row==i,null,canReview?32:35))go=i;
            }
            ui.Text("On the field",806,205,43,Gold);
            ui.Text("Team",810,299,19,Pale,1);
            ui.Text("Score",1179,299,19,Pale,1,.5f);
            ui.Text("Yards",1313,299,19,Pale,1,.5f);
            ui.Text("Hits",1438,299,19,Pale,1,.5f);
            for(int i=0;i<2;i++)
            {
                var line=game.stats[i];float y=340+i*91;
                ui.Badge(game.settings.ClubId(i),800,y-7,82);
                ui.Text(game.teams[i].name,899,y+14,31,Milk);
                ui.Text(line.score.ToString(),1179,y+13,34,Gold,0,.5f);
                ui.Text(line.Yards.ToString(),1313,y+16,28,Milk,1,.5f);
                ui.Text((line.bigHits+line.smashes).ToString(),1438,y+16,28,Milk,1,.5f);
            }
            ui.Text("Aftershock",810,562,29,Gold);
            ui.Text("You get three seconds for extra hits after the whistle.",810,618,17,Milk,2,0,669);
            ui.Text("Each hit adds charge for your next overdrive.",810,656,17,Milk,2);
            SeatsBar(132,789,1340,true);
            if(go==4 && canReview) WatchPlay();
            else if(go>=0) Go(go>=4?Page.Quit:new[]{Page.Play,Page.Players,Page.Guide,Page.Options}[go]);
        }

        void Players()
        {
            Backdrop(.85f);
            if(Header("Players & sides",tourMode?"Co-op career":"Local play")){Go(Page.Pause,1);return;}
            MoveRow(5,input.dy);
            ui.Text("Join or leave with 1, 2 or a controller. A bot fills every open position.",87,151,23,Milk,2,0,1430);
            for(int i=0;i<4;i++)
            {
                float y=224+124*i;
                var d=input.slots[i];
                bool active=Hover(i,87,y,1410,103) || row==i;
                ui.Box(87,y,1414,100,active?Slate:Navy,17);
                ui.Box(87,y,8,100,seatColors[i],17);
                ui.Text("P"+(i+1),140,y+30,39,seatColors[i]);
                ui.Text(d?.Label??"Open seat",256,y+34,32,Milk);
                if (d==null)
                {
                    ui.Text("Bot",672,y+35,30,Pale);
                    Device candidate=input.current;
                    if(candidate.Active)candidate=!input.Key.Active?input.Key:input.inputs[1];
                    if(Button("Join",1194,y+18,257,57,false,Icon.Plus,24) || (row==i && input.accept))
                    {
                        if(!candidate.available || !input.Add(candidate,tourMode?0:-1,game))
                            Announce("Press Menu on a free gamepad");
                        else audio.Tap();
                    }
                    continue;
                }
                ui.Badge(game.settings.ClubId(d.team),561,y+9,83);
                ui.Text(game.teams[d.team].name,666,y+35,30,Milk);
                if(!tourMode && (Button("Switch",936,y+18,237,57,false,null,24) || (row==i && input.dx!=0)))
                { input.Side(d,1-d.team,game);audio.Tap(); }
                if(Button("Drop out",1194,y+18,257,57,false,null,24) || (row==i && input.accept))
                { input.Drop(d,game);audio.Tap(); }
            }
            if(Button("Back to game",545,762,496,76,row==4,Icon.Play) || (row==4 && input.accept)) Go(Page.Play);
            ui.Text("D-pad to choose a seat     /     Left or right to switch teams     /     Select to join or drop out",800,866,17,Pale,1,.5f);
        }

        void Confirm()
        {
            bool restart=page==Page.Restart;
            Backdrop(.89f);
            ui.Shadow(restart?"Start a new tour?":"Leave this game?",800,264,70,Milk);
            ui.Text(restart?"Your season and upgrades reset. Career records and titles stay.":"This game will end without saving the result.",
                800,396,22,Pale,2,.5f,1300);
            MoveRow(2,input.dx);
            if(Button("Cancel",353,541,411,79,row==0) || input.uiBack || (input.accept && row==0))
                Go(restart?Page.Tour:Page.Pause);
            else if(Button(restart?"New tour":"Leave",824,541,411,79,row==1) || (input.accept && row==1))
            {
                if(restart)
                {
                    home=career.team;away=home==7?0:home+1;
                    Go(Page.Matchup);
                }
                else CloseMatch();
            }
        }
    }
}
