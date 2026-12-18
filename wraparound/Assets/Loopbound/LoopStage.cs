using System.Collections.Generic;
using UnityEngine;


// Runtime art for the integration scenes only. Original colliders drive each platform.
internal sealed class LoopStage : MonoBehaviour
{
    static readonly string[][] Decks = {
        new[]{"Left ground","Central barrier","Right step 1","Right step 2","Right high launch","Left high exit platform"},
        new[]{"Floor","Wall","Left step 1","Left step 2","Right step 1","Right step 2","Right step 3","Right step 4","Left landing platform"},
        new[]{"Service floor","Isolation bulkhead","Right stair 1","Right stair 2","Right takeoff","Left key landing","Right exit deck","B landing","Insulator","Power lift","Shuttle"}
    };
    static readonly Rect[] Frames = {
        new Rect(36,11,244,290),new Rect(347,2,255,299),new Rect(655,18,249,283),new Rect(964,19,254,282),
        new Rect(38,323,258,288),new Rect(362,322,238,289),new Rect(672,327,232,284),new Rect(977,328,235,283),
        new Rect(25,643,254,279),new Rect(357,636,242,285),new Rect(665,638,242,283),new Rect(961,635,281,259),
        new Rect(28,989,244,259),new Rect(349,942,237,298),new Rect(650,937,260,246),new Rect(962,956,257,285)
    };
    static readonly int[] Heights={282,289,279,279,278,278,278,278,276,276,276,276,276,289,265,274};
    readonly List<Sprite> owned = new List<Sprite>();
    readonly Sprite[] frames=new Sprite[16], doors=new Sprite[7];
    readonly List<Beam> beams=new List<Beam>();
    sealed class Beam
    {
        public SpriteRenderer image;
        public Sprite[] phases=new Sprite[3];
        public System.Func<int> read;
        public int last;
    }
    LevelFlow flow;
    LoopAudio sound;
    Rigidbody2D body;
    SpriteRenderer pip, copy, door, pickup, coreB, liftPanel;
    Level03PowerLift lift;
    float open, width, lastX, previousY, land, run, bob;
    bool powered, rail;
    int recovered;
    public int Wraps {get;private set;}
    public int Resets {get;private set;}
    public int Phase {get;private set;}
    public Level03PowerLift Lift => lift;
    public SyncTower Tower {get;private set;}
    public TransitDepot Depot {get;private set;}
    public CalibrationRoom Calib {get;private set;}

    Sprite Make(string id)
    {
        Texture2D t=Loopbound.Art(id);
        var sp=Sprite.Create(t,new Rect(0,0,t.width,t.height),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        owned.Add(sp);
        return sp;
    }
    SpriteRenderer Paint(string id,Vector2 pos,float w,float h,int order,Transform parent=null)
    {
        var r=new GameObject("Art - "+id).AddComponent<SpriteRenderer>();
        r.sprite=Make(id);
        r.sortingOrder=order;
        r.transform.position=pos;
        r.transform.localScale=new Vector3(w/r.sprite.bounds.size.x,h/r.sprite.bounds.size.y,1);
        r.transform.SetParent(parent,true);
        return r;
    }
    public void Bind(int n,LevelFlow level,PlayerController2D player,LoopAudio audioBus)
    {
        flow=level; sound=audioBus;
        body=player.GetComponent<Rigidbody2D>(); lastX=body.position.x;
        lift=FindObjectOfType<Level03PowerLift>();
        var cam=Camera.main;
        float height=cam.orthographicSize*2,u=720/height;
        width=height*16/9;
        foreach(var r in FindObjectsOfType<Renderer>(true))
            if(r.gameObject.scene==gameObject.scene && r.name!="Guide" && r.name!="Track"
                && !r.GetComponent<LoopHazard>())r.forceRenderingOff=true;
        foreach(var a in FindObjectsOfType<AudioSource>(true))
            if(a.gameObject.scene==gameObject.scene)a.mute=true;
        Tower=cam.GetComponent<SyncTower>();
        Depot=cam.GetComponent<TransitDepot>();
        Calib=cam.GetComponent<CalibrationRoom>();
        float stretch=(Tower||Depot||Calib)?1.26f:1;
        var backdrop=Paint("Level0"+n,cam.transform.position,width*stretch,height*stretch,-100);
        backdrop.color=new Color(.74f,.75f,.77f);
        if(Tower)Tower.SetScenery(backdrop,Paint("Dawn",cam.transform.position,width,height*818f/720f*1.08f,-99));
        if(Depot)Depot.SetScenery(backdrop,Paint("Dawn",cam.transform.position,width,height*818f/720f*1.08f,-99));
        if(Calib)Calib.SetScenery(backdrop,Paint("Dawn",cam.transform.position,width,height*818f/720f*1.08f,-99));
        foreach(var box in FindObjectsOfType<BoxCollider2D>(true))
        {
            int i=System.Array.IndexOf(Decks[n-1],box.name);
            if(Tower && box.name=="Service divider")i=1;
            if(Tower && box.name.StartsWith("Relay "))i=5;
            if(Depot && box.name=="Lower divider")i=1;
            if(Depot && box.name.StartsWith("Depot "))i=(box.name=="Depot 01"?2:box.name=="Depot 15"?8:5);
            if(Calib && box.name.StartsWith("Calib "))i=(box.name=="Calib 01"||box.name=="Calib 02")?0:box.name=="Calib 08"?4:box.name=="Calib 11"?5:2;
            if(i<0)continue;
            Vector2 size=Vector2.Scale(box.size,box.transform.lossyScale);
            Vector2 pos=box.transform.TransformPoint(box.offset);
            if(Tower && i==0){pos.y-=.45f;size.y+=.90f;}
            if(n==1 && i==0 && !Calib){pos.x=0;size.x=20;}
            // Thin jump-through treads keep the same walking surface as their collider.
            if(Tower && box.usedByEffector && box.attachedRigidbody==null){
                pos.y+=(size.y-.16f)*.5f;
                size.y=.16f;
            }
            var r=Paint("Deck"+(n-1)+"_"+i,pos,size.x,size.y,2,box.transform);
            if(i==9)liftPanel=r;
        }
        var exit=FindObjectOfType<LevelExit>();
        door=Paint("Door0",exit.transform.position,1.32f,1.57f,4);
        doors[0]=door.sprite;
        for(int i=1;i<7;i++)doors[i]=Make("Door"+i);
        if(lift){
            pickup=Paint("Core0",GameObject.Find("Core A").transform.position,80/u,80/u,5);
            coreB=Paint("Core1",GameObject.Find("Core B").transform.position,80/u,80/u,5);
        }else pickup=Paint("Key",FindObjectOfType<LevelKey>().transform.position,1.3f,1.3f,5);
        bob=pickup.transform.position.y;
        foreach(var l in FindObjectsOfType<Laser>())AddBeam(l,0,u,()=>(int)l.State);
        foreach(var l in FindObjectsOfType<Level03Laser>(true))AddBeam(l,l.name=="Rail Laser"?2:1,u,()=>l.isActiveAndEnabled?(int)l.State:0);
        Texture2D sheet=Loopbound.Art("Pip");
        for(int i=0;i<16;i++){
            Rect rect=Frames[i];rect.y=sheet.height-rect.yMax;
            frames[i]=Sprite.Create(sheet,rect,new Vector2(.53f,5/rect.height),Heights[i]/.97f,0,SpriteMeshType.FullRect);
            owned.Add(frames[i]);
        }
        pip=new GameObject("Pip").AddComponent<SpriteRenderer>();
        copy=new GameObject("Pip - wrap edge").AddComponent<SpriteRenderer>();
        pip.sortingOrder=copy.sortingOrder=12;
        flow.KeyStateChanged+=OnKey;
        flow.CompletionChanged+=OnReset;
        Refresh();
    }
    void AddBeam(Component src,int index,float u,System.Func<int> read)
    {
        var beam=new Beam{read=read};
        var box=src.GetComponent<BoxCollider2D>();
        float length=box.size.x*Mathf.Abs(src.transform.lossyScale.x);
        beam.image=Paint("Ray"+index+"_0",src.transform.TransformPoint(box.offset),48/u,length+32/u,7);
        beam.phases[0]=beam.image.sprite;
        for(int j=1;j<=2;j++)beam.phases[j]=Make("Ray"+index+"_"+j);
        beams.Add(beam);
    }
    void OnKey(bool found)
    {
        if(!found){open=0;return;}
        sound.Fx("glass",.35f,1.2f);sound.Fx("doorOpen",.14f,1.25f);
    }
    void OnReset(bool complete)
    {
        if(complete)return;
        Resets++;lastX=body.position.x;previousY=0;recovered=0;
        sound.Fx("impactMetal",.22f,.91f);
    }
    void LateUpdate(){if(flow && Time.timeScale>0)Refresh();}
    void Refresh()
    {
        if(flow.HasKey)open=Mathf.Min(1,open+Time.deltaTime/.42f);
        door.sprite=doors[Mathf.RoundToInt(Mathf.SmoothStep(0,6,open))];
        pickup.enabled=lift?!lift.Powered:!flow.HasKey;
        var pos=pickup.transform.position;pos.y=bob+Mathf.Cos(Time.time*4.6f)*.035f;pickup.transform.position=pos;
        if(lift){
            coreB.enabled=lift.Powered&&!flow.HasKey;
            liftPanel.color=lift.Powered?Color.white:new Color(.62f,.63f,.67f);
            if(lift.Powered&&!powered)sound.Fx("maximize",.24f);
            if(lift.RailOpen&&!rail)sound.Fx("switch",.21f,.76f);
            if(lift.Resets>recovered){Resets++;sound.Fx("impactMetal",.22f);lastX=body.position.x;}
            powered=lift.Powered;rail=lift.RailOpen;recovered=lift.Resets;
        }
        else if(Depot && Depot.Resets>recovered){
            Resets++;sound.Fx("impactMetal",.22f,.91f);lastX=body.position.x;recovered=Depot.Resets;
        }
        else if(Calib && Calib.Resets>recovered){
            Resets++;sound.Fx("impactMetal",.22f,.91f);lastX=body.position.x;recovered=Calib.Resets;
        }
        foreach(var b in beams){
            int state=b.read();
            if(state!=b.last){
                if(state==2)sound.Fx("error",.19f,1.1f);
                if(state==3)sound.Fx("laserSmall",.16f,.85f);
                b.last=state;
            }
            b.image.enabled=state!=0;
            b.image.sprite=b.phases[Mathf.Max(0,state-1)];
            b.image.color=new Color(1,1,1,state==2?.7f+.3f*Mathf.Sin(Time.time*27):1);
            if(state!=0)Phase=state;
        }
        Vector2 velocity=body.velocity;
        if(Mathf.Abs(body.position.x-lastX)>width*.8f){Wraps++;sound.Fx("forceField",.14f,1.55f);}
        lastX=body.position.x;
        if(velocity.y>7 && previousY<=.1f)sound.Fx("pluck",.23f,1.23f);
        if(previousY<-3 && Mathf.Abs(velocity.y)<.2f){land=.08f;sound.Fx("drop",.13f,.83f);}
        previousY=velocity.y;land-=Time.deltaTime;
        bool moving=Mathf.Abs(velocity.x)>.1f;
        if(moving)pip.flipX=velocity.x<0;
        run=moving?run+Time.deltaTime:0;
        int idle=(int)(Time.time*50)%140;
        int frame=Mathf.Abs(velocity.y)>.2f?(velocity.y>3?13:velocity.y< -3?15:14):
            land>0?12:moving?4+(int)(run*15)%8:idle<23?1:idle<29?2:idle<47?3:0;
        pip.sprite=copy.sprite=frames[frame];copy.flipX=pip.flipX;
        pip.transform.position=body.transform.position+Vector3.up*(-.475f+(frame==11?.1f:frame==7?.06f:0));
        copy.transform.position=pip.transform.position+Vector3.right*(lastX>0?-width:width);
    }
    void OnDestroy(){foreach(var sprite in owned)Destroy(sprite);}
}
