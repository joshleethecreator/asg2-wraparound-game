using UnityEngine;

// All interface coordinates are based on the 1280 x 818 preview. The 16:9 playfield
// sits between the two HUD strips, so window shape cannot move a wrap boundary.
public sealed partial class Loopbound
{
    static readonly Color Cream=new Color32(255,242,207,255), Gold=new Color32(255,207,136,255),
        Teal=new Color32(131,222,208,255), Ink=new Color32(12,32,41,255), Gray=new Color32(196,215,209,255);
    readonly System.Collections.Generic.Dictionary<string,float> highlights =
        new System.Collections.Generic.Dictionary<string,float>();
    void ButtonLayer(Texture2D art,Rect rect,Color tint)
    {
        var image=Element<UnityEngine.UI.RawImage>(rect);
        image.texture=art;
        image.color=tint;
    }
    bool Button(string title,float x,float y,float w=310,float h=60,bool primary=false,int size=21,bool link=false)
    {
        Rect r=new Rect(x,y,w,h);
        bool hover=r.Contains(pointer);
        highlights.TryGetValue(title,out float glow);
        glow=Mathf.MoveTowards(glow,hover?1:0,Time.unscaledDeltaTime*9f);
        highlights[title]=glow;
        bool held=hover && pressValid && r.Contains(pressPoint) && Input.GetMouseButton(0);
        float lift=held ? -1f : 2f*glow;
        if(!link){
            // Preserve the painted corners on both shadow and brass rim.
            var face=Art(primary?"Primary":"Button");
            float edge=1.25f*glow;
            ButtonLayer(face,new Rect(x,y+2,w,h),new Color(0,.08f,.1f,.4f));
            ButtonLayer(Art("Primary"),new Rect(x-edge,y-lift-edge,w+2*edge,h+2*edge),
                new Color(1,.94f,.78f,glow*(primary ? .36f : .85f)));
            ButtonLayer(face,new Rect(x,y-lift,w,h),held?new Color(.9f,.86f,.8f):Color.white);
        }
        Color label=link?Color.Lerp(Gold,Cream,glow):primary?Ink:Color.Lerp(Cream,Gold,glow);
        Text(title,x,y+h*.5f-2-lift,w,size,label,true);
        if(!Hit(r))return false;
        sound.Fx("click",.16f);
        return true;
    }
    void Town()
    {
        bool dawn=sector==4;
        Picture(dawn?"Dawn":"Night",0,0,1280,818);
        var hero=Art("Hero");
        Picture("Hero",692,407+Mathf.Sin(Time.unscaledTime*1.6f)*3,265f*hero.width/hero.height,265);
        for(int i=0;i<28;i++){
            float a=.35f+.3f*Mathf.Sin(Time.unscaledTime+i);
            Box(520+i*179%749,740-Mathf.Repeat(Time.unscaledTime*(9+i%7)+i*59,680),3,3,new Color(1,.83f,.47f,a));
        }
    }
    void Panel(string eyebrow,string title,float width=620,float height=540)
    {
        Box(0,0,1280,818,new Color(.015f,.06f,.09f,.82f));
        float top=409-height/2;
        Picture("Panel",640-width/2,top,width,height);
        Text("—   "+eyebrow+"   —",0,top+53,1280,16,Gold,true);
        Text(title,0,top+106,1280,39,Cream,true);
    }
    static string Clock(float t)=>$"{(int)t/60:00}:{(int)t%60:00}.{(int)(t*100)%100:00}";
    void Stats(float cx,float y,bool final=false)
    {
        Box(cx-190,y-45,380,1,Gold);Box(cx-190,y+45,380,1,Gold);
        Text(Clock(final?totalTime:elapsed),cx-190,y-13,155,24,Gold,true);
        Text((final?totalWraps:stage.Wraps).ToString(),cx-32,y-13,108,25,Gold,true);
        Text((final?totalResets:stage.Resets).ToString(),cx+78,y-13,108,25,Gold,true);
        Text("Time",cx-190,y+18,155,16,Gray);
        Text("Wraps",cx-32,y+18,108,16,Gray);
        Text("Resets",cx+78,y+18,108,16,Gray);
    }
    void Home()
    {
        Text("—   L U M A   C I T Y   —",40,149,420,16,Gold,true);
        Picture("Title",10,159,480,130);
        Text("T H E   L A S T   I N S P E C T O R",40,283,420,18,Gold,true);
        Text("The Loop has failed. Luma sleeps.",30,343,440,20,Gray);
        Text("Help Pip bring the city back to life.",30,375,440,20,Gray);
        if(Button("Start Game",95,413,310,60,true))Begin(1);
        if(Button("Level Select",95,483))Show(ScreenMode.Select);
        if(Button("Watch Demo",95,553))Begin(1,true);
        if(Button("How to Play",54,631,143,45,false,17,true))Show(ScreenMode.Help);
        if(Button("Settings",198,631,105,45,false,17,true))Show(ScreenMode.Settings);
        if(Button("Credits",307,631,97,45,false,17,true))Show(ScreenMode.Credits);
        if(Button("Quit Game",1094,752,160,44,false,16,true))Application.Quit();
        Text("P-01  /  Inspection Prototype",42,780,350,16,Gray,false,TextAnchor.MiddleLeft);
    }
    void SelectLevel()
    {
        Box(0,0,1280,818,new Color(.018f,.063f,.09f,.84f));
        Text("—   R E P A I R    R O U T E   —",0,100,1280,17,Gold,true);
        Text("Choose a Sector",0,157,1280,43,Cream,true);
        for(int i=1;i<=3;i++){
            int x=68+(i-1)*390;
            Picture("Panel",x,226,364,391);
            Picture(Scenes[i],x+14,240,336,189);
            Text("0"+i+"    /    "+new[]{"CALIBRATE","CROSS","RECONNECT"}[i-1],x,452,364,15,Gold,true);
            Text(Titles[i],x,491,364,26,Cream,true);
            Text(Goals[i],x,532,364,16,Gray);
            if(Button("Enter Sector  >",x+10,554,344,45,false,18,true))Begin(i);
        }
        if(Button(back==ScreenMode.Pause?"Back to Pause":"Main Menu",490,673))Show(back);
    }
    void PausePage()
    {
        Panel("P-01    /    STANDBY","Game Paused",676,608);
        Text("0"+sector+"   "+Titles[sector]+(demo?"   /   Demo":"   /   Manual"),0,270,1280,20,Gray);
        Stats(640,350);
        if(Button("Resume",410,426,460,60,true))Show(ScreenMode.Play);
        if(Button("Restart Level",410,496,224))Retry();
        if(Button("Level Select",646,496,224))Show(ScreenMode.Select);
        if(Button("Settings",410,566,224))Show(ScreenMode.Settings);
        if(Button("Main Menu",646,566,224))Load("MainMenu");
        Text("A / D to move    ·    Space to jump    ·    Esc to resume",0,662,1280,16,Gray);
    }
    void Slider(string name,ref float value,int y)
    {
        Text(name,435,y,330,21,Cream,false,TextAnchor.MiddleLeft);
        Text(Mathf.RoundToInt(value*100)+"%",746,y,99,22,Gold,true,TextAnchor.MiddleRight);
        Rect bar=new Rect(422,y+19,436,37);
        ReadSlider(name,ref value,bar);
        Box(435,y+33,410,7,new Color(.21f,.32f,.36f));Box(435,y+33,410*value,7,Teal);
        Picture("Knob",421+410*value,y+22,28,28);
    }
    void Settings()
    {
        Panel("P-01   /   AUDIO","Settings",620,580);
        Box(407,267,466,203,Ink);
        Slider("Background Music",ref sound.Music,303);
        Slider("Sound Effects",ref sound.Effects,392);
        if(Button("Test Sound",407,482,192,54,false,18))sound.Fx("confirmation",.25f);
        if(Button("Reset Defaults",651,482,222,54,false,18,true)){sound.Music=.7f;sound.Effects=.8f;sound.Save();}
        Text(sound.Muted?"All audio muted. Press M to unmute.":sound.MusicOff?"Music is off. Press B to turn it on.":"Changes apply immediately.",0,564,1280,17,Gray);
        if(Button(back==ScreenMode.Pause?"Back to Pause":"Back to Menu",510,600,260,57,true))Show(back);
    }
    string Hint()
    {
        bool key=flow.HasKey;
        if(sector==1)return stage.Calib ? stage.Calib.RouteHint() : (key?"Climb the steps and cross the right edge from the top platform.":"Walk off the left edge to find the golden key.");
        if(sector==2){
            if(stage.Depot)return stage.Depot.RouteHint();
            if(!key)return "Climb the left steps. Jump left from the edge.";
            return stage.Phase==2?"Warning! Wait for the next safe window.":stage.Phase==3?"Laser active. Stay on the right platform.":"Climb the right steps. Watch the exit scanner.";
        }
        var l=stage.Lift;
        if(stage.Tower && (!l.Powered||l.Returned))return stage.Tower.RouteHint();
        if(!l.Powered)return "Wrap left, climb the steps, then jump through the right edge to Core A.";
        if(l.Returned)return l.Green?"Jump through the left edge to reach the exit.":"Wait for the exit laser to switch off.";
        if(!l.RailOpen)return "Jump onto the gold lift.";
        if(!key)return "Ride the shuttle right and jump to Core B.";
        if(l.Cleared)return "Jump left onto the lift.";
        if(l.JumpWindow)return "Jump now! Release the movement keys.";
        return l.OnShuttle?"Release the movement keys and jump over the low beam.":"Ride the shuttle back to the lift on the left.";
    }
    void Hud()
    {
        Box(0,0,1280,48,Ink);Box(0,768,1280,50,Ink);
        Box(0,46,1280,2,Gold);Box(0,768,1280,2,Gold);
        for(int y=58;y<755;y+=16){Box(5,y,3,9,Teal);Box(1272,y,3,9,Teal);}
        Picture("Badge",9,4,40,40);
        Text("0"+sector+"   "+Titles[sector],55,23,232,21,Gold,true,TextAnchor.MiddleLeft);
        if(sector<3){
            Picture("Key",280,1,46,46);
            Text(flow.HasKey?"Key found":"Find the key",324,23,149,18,flow.HasKey?Teal:Cream,true,TextAnchor.MiddleLeft);
        }else{
            for(int i=0;i<2;i++){
                bool on=i==0?stage.Lift.Powered:flow.HasKey;
                Picture("Core"+i,240+i*122,0,48,48);
                Text(on?"Online":"Offline",284+i*122,23,74,17,on?Teal:Gray);
            }
        }
        Text(demo?"DEMO  /  Move to take over":"P-01   /   On duty",490,23,300,16,Teal,true);
        if(page==ScreenMode.Play)Text("Wraps   "+stage.Wraps+"      Resets   "+stage.Resets+"       "+Clock(elapsed),808,23,368,18,Cream,true);
        Text("TASK   /   0"+sector,8,793,135,17,Gold,true);
        Text(flow.IsComplete?Repairs[sector]:Hint(),148,793,984,20,Cream,true);
        Text("ESC   Pause",1137,793,138,16,Gray);
        if(page==ScreenMode.Play&&Button("II",1208,2,54,44))Pause();
        if((Application.isMobilePlatform||Input.touchCount>0)&&page==ScreenMode.Play){
            Text("<         >",15,710,240,38,Cream,true);Text("Jump",1110,710,164,24,Cream,true);
        }
    }
    void Ending()
    {
        Text("—   L U M A   O N L I N E   —",20,149,460,17,Gold,true);
        Text("Dawn Over Luma",15,215,470,43,Cream,true);
        Text("The last link clicks into place.",15,279,470,20,Cream);
        Text("The first tram crosses the viaduct.",15,312,470,20,Cream);
        Text("“Welcome back, Pip.”",15,345,470,21,Cream,true);
        Text(demo?"Demo complete":"Mission complete",15,404,470,17,Teal,true);
        Stats(250,482,true);
        if(Button("Play Again",95,557,310,60,true))Begin(1);
        if(Button("Main Menu",95,628))Load("MainMenu");
        if(Button("Credits",95,700,310,44,false,17,true))Show(ScreenMode.Credits);
    }
    void LateUpdate()
    {
        if(!sound||scale<=0||!surface)return;
        ReadPointer();
        cursor=0;
        surface.localScale=Vector3.one*scale;
        if(stage)Hud();else Town();
        switch(page){
            case ScreenMode.Menu:Home();break;
            case ScreenMode.Ending:Ending();break;
            case ScreenMode.Pause:PausePage();break;
            case ScreenMode.Settings:Settings();break;
            case ScreenMode.Select:SelectLevel();break;
            case ScreenMode.Help:
                Panel("FIELD MANUAL","How to Play",850);
                Text("Cross either edge to appear at the same height on the other side.",0,319,1280,20,Gray);
                Text("Keep your momentum to reach higher ledges.",0,351,1280,20,Gray);
                Text("A / D     Move          Space     Jump          R     Restart          Esc     Pause",0,415,1280,20,Gold,true);
                Text("Teal is safe. Amber warns you. A red beam sends you back.",0,476,1280,20,Gray);
                Text("Release left and right before jumping on the return shuttle.",0,509,1280,20,Gray);
                Text("B   Toggle music       /       M   Toggle all sound",0,549,1280,17,Teal);
                if(Button("Main Menu",367,587,260))Show(ScreenMode.Menu);
                if(Button("Start Game",653,587,260,60,true))Begin(1);
                break;
            case ScreenMode.Clear:
                Panel("SECTOR   0"+sector+"   /   ONLINE",Repairs[sector],688,468);
                Stats(640,383);
                Text("Up next     "+Titles[sector+1],0,475,1280,21,Gold,true);
                if(Button("Main Menu",376,532,250))Load("MainMenu");
                if(Button(sector==3?"Ending":"Next Level",654,532,250,60,true))Load(next);
                break;
            case ScreenMode.Credits:
                Panel("LOOPBOUND","Credits",940,736);
                Credits();
                if(Button("Back",513,685,254))Show(back);
                break;
        }
        if(page!=ScreenMode.Play){
            if(Button(sound.MusicOff?"Music Off":"Music On",953,15,126,45,false,16))sound.MusicOff=!sound.MusicOff;
            if(Button(sound.Muted?"Unmute":"Mute",1088,15,88,45,false,15))sound.Muted=!sound.Muted;
            if(Button("Full",1185,15,74,45,false,15))Screen.fullScreen=!Screen.fullScreen;
        }
        float dx=ox/scale+1,dy=oy/scale+1;
        Box(-dx,-dy,dx,818+2*dy,Color.black);Box(1280,-dy,dx,818+2*dy,Color.black);
        Box(0,-dy,1280,dy,Color.black);Box(0,818,1280,dy,Color.black);
        for(int i=cursor;i<pool.Count;i++)pool[i].enabled=false;
    }
}
