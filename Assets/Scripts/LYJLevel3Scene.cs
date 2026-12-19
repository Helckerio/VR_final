using UnityEngine;

/// <summary>Scene-only environment: a long haunted corridor with two route choices and traps.</summary>
[ExecuteAlways]
public class LYJLevel3Scene : MonoBehaviour
{
    Material floor, wall, trim, stone, gold, flame, shadow, bone, hazard;
    const float W=5.6f, H=4.6f;
    bool built;
    void OnEnable(){if(!Application.isPlaying){if(transform.childCount>0)built=true;else RebuildScene();}}
    void Start(){if(Application.isPlaying&&!built)RebuildScene();}
    [ContextMenu("Regenerate Level Environment")]
    void RegenerateLevelEnvironment(){built=false;RebuildScene();}
    void RebuildScene(){
        if(built)return;
        for(int i=transform.childCount-1;i>=0;i--){var child=transform.GetChild(i).gameObject;if(Application.isPlaying)Destroy(child);else DestroyImmediate(child);}
        floor=Mat("Aged slate",new Color(.24f,.22f,.24f)); wall=Mat("Dungeon stone",new Color(.31f,.27f,.29f)); trim=Mat("Dark timber",new Color(.16f,.105f,.09f)); stone=Mat("Carved stone",new Color(.42f,.34f,.31f)); gold=Mat("Old brass",new Color(.62f,.39f,.13f),.3f); flame=Mat("Amber light",new Color(1f,.44f,.12f),2.1f); shadow=Mat("Shadow",new Color(.035f,.027f,.04f)); bone=Mat("Pale sigils",new Color(.69f,.54f,.41f),.15f); hazard=Mat("Trap warning",new Color(.65f,.075f,.045f),.35f);
        RenderSettings.ambientLight=new Color(.11f,.09f,.12f);RenderSettings.fog=true;RenderSettings.fogColor=new Color(.055f,.043f,.062f);RenderSettings.fogDensity=.013f;
        BuildFloor(); BuildCorridor(-W/2,W/2,0,44); BuildBranches(); BuildArches(); BuildTorches(); BuildTraps(); BuildEndGate(); BuildSecondLeg(); BuildThirdLeg(); BuildCamera();
        built=true;
    }
    Material Mat(string n,Color c,float emission=0){var m=new Material(Shader.Find("Standard")){name=n,color=c};if(emission>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*emission);}return m;}
    GameObject Box(string n,Vector3 p,Vector3 s,Material m){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=n;o.transform.SetParent(transform,true);o.transform.position=p;o.transform.localScale=s;o.GetComponent<Renderer>().sharedMaterial=m;return o;}
    GameObject Ball(string n,Vector3 p,Vector3 s,Material m){var o=GameObject.CreatePrimitive(PrimitiveType.Sphere);o.name=n;o.transform.SetParent(transform,true);o.transform.position=p;o.transform.localScale=s;o.GetComponent<Renderer>().sharedMaterial=m;return o;}
    void BuildFloor(){
        Box("Main passage floor",new Vector3(0,-.22f,22),new Vector3(W,.44f,44),floor);
        // Regular hand-laid flagstones establish scale and lead the eye toward the distant exit.
        for(int z=1;z<44;z+=2)for(int x=-2;x<=2;x+=2)Box("Worn floor flagstone",new Vector3(x,-.005f,z),new Vector3(1.72f,.08f,1.88f),((z+x)&1)==0?wall:floor);
        Box("Left approach wall",new Vector3(-W/2-.28f,H/2,5.5f),new Vector3(.56f,H,11),wall);Box("Left far wall",new Vector3(-W/2-.28f,H/2,35.25f),new Vector3(.56f,H,8.5f),wall);
        Box("Right approach wall",new Vector3(W/2+.28f,H/2,5.5f),new Vector3(.56f,H,11),wall);Box("Right far wall",new Vector3(W/2+.28f,H/2,37.5f),new Vector3(.56f,H,13),wall);
        Box("Vaulted ceiling",new Vector3(0,H+.05f,22),new Vector3(W+.6f,.55f,44),shadow);
        Box("Left wall dado",new Vector3(-W/2+.12f,.85f,22),new Vector3(.16f,.22f,44),trim);Box("Right wall dado",new Vector3(W/2-.12f,.85f,22),new Vector3(.16f,.22f,44),trim);
        Box("Left upper cornice",new Vector3(-W/2+.08f,H-.35f,22),new Vector3(.22f,.26f,44),trim);Box("Right upper cornice",new Vector3(W/2-.08f,H-.35f,22),new Vector3(.22f,.26f,44),trim);
    }
    void BuildCorridor(float left,float right,float z0,float z1){
        Box("Branch stone floor",new Vector3((left+right)/2,-.22f,(z0+z1)/2),new Vector3(right-left,.44f,z1-z0),floor);
        // Side walls are segmented separately so the two route openings stay open.
        Box("Branch ceiling",new Vector3((left+right)/2,H+.05f,(z0+z1)/2),new Vector3(right-left+.6f,.55f,z1-z0),shadow);
        for(int z=(int)z0+1;z<z1;z+=2)for(int x=(int)left+1;x<right;x+=2)Box("Side passage flagstone",new Vector3(x,-.005f,z),new Vector3(1.92f,.08f,1.88f),floor);
        BuildArchesOn(left,right,z0,z1);
    }
    void BuildBranches(){
        // Short parallel detours (3.4m wide), not rooms. Both reconnect to the main hall.
        foreach(int side in new int[]{-1,1}){
            float cx=side*4.65f, outer=side*6.7f;
            Box("Narrow detour floor",new Vector3(cx,-.22f,20),new Vector3(3.5f,.44f,18),floor);
            Box("Detour outer wall",new Vector3(outer,H/2,20),new Vector3(.45f,H,18),wall);
            Box("Detour inner divider",new Vector3(side*2.75f,H/2,20),new Vector3(.35f,H,12.6f),wall);
            Box("Detour ceiling",new Vector3(cx,H+.05f,20),new Vector3(3.7f,.5f,18),shadow);
            // The cross walls make two clear doorways at the split and reunion.
            Box("Detour entrance cheek",new Vector3(side*3.15f,H/2,11.1f),new Vector3(.42f,H,1.8f),wall);
            Box("Detour exit cheek",new Vector3(side*3.15f,H/2,28.9f),new Vector3(.42f,H,1.8f),wall);
            for(int z=12;z<29;z+=2)Box("Detour flagstone",new Vector3(cx,-.005f,z),new Vector3(3.35f,.08f,1.85f),floor);
            // Offset rubble barricades leave a visible dog-leg opening that requires a turn.
            float blockX=side*4.05f;
            Box("Detour rubble barricade",new Vector3(blockX,1.35f,19),new Vector3(1.75f,2.7f,1.15f),stone);
            Ball("Loose rubble",new Vector3(blockX,2.7f,19),new Vector3(1.35f,.75f,1.0f),wall);
            Box("Detour warning torch",new Vector3(outer-side*.45f,3.05f,15),new Vector3(.16f,.5f,.22f),flame);
        }
        Box("Junction marker",new Vector3(0,.03f,11.9f),new Vector3(W,.12f,.35f),gold);
        Box("Rejoin marker",new Vector3(0,.03f,28.1f),new Vector3(W,.12f,.35f),gold);
        Sign("LEFT",new Vector3(-2.4f,3.45f,11.4f),Quaternion.Euler(0,90,0));Sign("RIGHT",new Vector3(2.4f,3.45f,11.4f),Quaternion.Euler(0,-90,0));
        // Close the straight route: broken stone fills the center of each main-hall segment.
        for(int z=16;z<=24;z+=8){float side=z==16?-1:1;Box("Main hall collapse blocks straight path",new Vector3(side*.55f,1.2f,z),new Vector3(4.25f,2.4f,1.8f),stone);Ball("Collapsed ceiling boulder",new Vector3(-side*.7f,2.5f,z+.15f),new Vector3(1.65f,1.1f,1.6f),wall);}
        Box("Main hall collapsed ceiling beam",new Vector3(0,3.45f,22.5f),new Vector3(5.2f,.55f,1.1f),trim);
        Box("Final passage rubble left",new Vector3(-1.75f,1.05f,34),new Vector3(2.05f,2.1f,1.25f),stone);
        Box("Final passage rubble right",new Vector3(1.7f,1.25f,39.5f),new Vector3(1.7f,2.5f,1.3f),stone);
    }
    void BuildArches(){BuildArchesOn(-W/2,W/2,0,44);}
    void BuildArchesOn(float left,float right,float z0,float z1){
        for(float z=z0+2;z<z1;z+=6){
            Box("Arch left pier",new Vector3(left+.22f,H/2,z),new Vector3(.48f,H, .62f),trim);
            Box("Arch right pier",new Vector3(right-.22f,H/2,z),new Vector3(.48f,H,.62f),trim);
            Box("Arch cross beam",new Vector3((left+right)/2,H-.35f,z),new Vector3(right-left,.55f,.68f),trim);
            Box("Arch brass inset",new Vector3((left+right)/2,H-.64f,z-.02f),new Vector3(right-left-.6f,.08f,.12f),gold);
        }
    }
    void BuildTorches(){
        for(int z=5;z<42;z+=9)for(int side=-1;side<=1;side+=2){
            float x=side*(W/2-.5f);Box("Torch sconce",new Vector3(x,2.7f,z),new Vector3(.22f,.6f,.3f),trim);Ball("Torch flame",new Vector3(x,3.15f,z),new Vector3(.24f,.42f,.24f),flame);
            var l=new GameObject("Flickering amber torch light");l.transform.SetParent(transform,true);var light=l.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1f,.39f,.13f);light.intensity=2.4f;light.range=8;l.transform.position=new Vector3(x,3.1f,z);
        }
        for(int side=-1;side<=1;side+=2){float x=side*6.2f;for(int z=14;z<29;z+=7){Ball("Detour torch flame",new Vector3(x,3.2f,z),new Vector3(.22f,.38f,.22f),flame);var lg=new GameObject("Detour torchlight");lg.transform.SetParent(transform,true);var l=lg.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.35f,.12f);l.intensity=2;l.range=5;l.transform.position=new Vector3(x,3,z);}}
    }
    void BuildTraps(){
        foreach(float z in new float[]{7,31,37}){
            Box("Sunken trap seam",new Vector3(0,-.02f,z),new Vector3(3.8f,.07f,1.25f),shadow);
            for(int i=0;i<7;i++){var spike=Box("Retracted floor spike",new Vector3(-1.55f+i*.52f,.15f,z),new Vector3(.18f,.3f,.18f),stone);spike.transform.rotation=Quaternion.Euler(0,0,45);}
            for(int side=-1;side<=1;side+=2){Box("Trap warning rune",new Vector3(side*2.35f,.07f,z),new Vector3(.32f,.06f,.32f),hazard);}
        }
        foreach(int side in new int[]{-1,1}){Box("Detour pressure plate",new Vector3(side*4.65f,.055f,23),new Vector3(2.25f,.08f,1.2f),hazard);}
    }
    void Sign(string s,Vector3 p,Quaternion r){var go=new GameObject(s+" route marker");go.transform.SetParent(transform,true);go.transform.position=p;go.transform.rotation=r;var tm=go.AddComponent<TextMesh>();tm.text=s;tm.fontSize=52;tm.characterSize=.045f;tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;tm.color=new Color(1,.68f,.35f);}
    void BuildEndGate(){
        // The old straight-ahead exit is now a left-turn junction into the extended maze corridor.
        Box("Turn junction floor",new Vector3(-1.1f,-.18f,42.7f),new Vector3(7.8f,.36f,6.2f),floor);
        Box("Turn direction marker",new Vector3(-2.1f,.035f,42.7f),new Vector3(1.1f,.08f,1.1f),gold);
        Sign("LEFT TURN",new Vector3(-1.5f,3.45f,41.2f),Quaternion.Euler(0,90,0));
    }
    void BuildSecondLeg(){
        // Additional ~44m run, entered by turning left at the former exit location.
        const float leg=44f;float z=42.7f;
        Box("Second maze leg floor",new Vector3(-leg/2,-.22f,z),new Vector3(leg,.44f,W),floor);
        // Leave a narrow opening at the far left for the next right turn.
        Box("Second leg north wall main",new Vector3(-22,H/2,z+W/2),new Vector3(40,H,.55f),wall);
        Box("Second leg north wall end",new Vector3(-2,H/2,z+W/2),new Vector3(4,H,.55f),wall);
        Box("Second leg south wall",new Vector3(-leg/2,H/2,z-W/2),new Vector3(leg,H,.55f),wall);
        Box("Second leg ceiling",new Vector3(-leg/2,H+.05f,z),new Vector3(leg,.55f,W),shadow);
        for(int x=-2;x>-44;x-=2)for(int side=-2;side<=2;side+=2)Box("Second leg flagstone",new Vector3(x,-.005f,z+side),new Vector3(1.9f,.08f,1.85f),floor);
        // Interleaved rubble leaves alternating gaps, producing a visible left-right slalom.
        for(int i=0;i<5;i++){
            float x=-8-i*7.2f;float blockZ=z+(i%2==0?1.45f:-1.45f);
            Box("Maze leg rubble barrier",new Vector3(x,1.25f,blockZ),new Vector3(2.7f,2.5f,2.5f),stone);
            Ball("Maze leg fallen boulder",new Vector3(x-.35f,2.55f,blockZ),new Vector3(1.5f,1.0f,1.45f),wall);
            Box("Maze leg trap seam",new Vector3(x-3.3f,.015f,z-(i%2==0?1.5f:-1.5f)),new Vector3(2.8f,.06f,1.05f),hazard);
        }
        for(int i=0;i<5;i++){
            float x=-5-i*8f;Box("Maze leg arch crossbeam",new Vector3(x,H-.3f,z),new Vector3(.55f,.5f,W),trim);
            for(int side=-1;side<=1;side+=2){Box("Maze leg arch pier",new Vector3(x,H/2,z+side*(W/2-.25f)),new Vector3(.5f,H,.5f),trim);}
        }
        for(int i=0;i<5;i++){
            float x=-5-i*8.2f,side=i%2==0?-1:1;var orb=Ball("Maze torch",new Vector3(x,3.1f,z+side*2.3f),new Vector3(.22f,.4f,.22f),flame);
            var lg=new GameObject("Maze torch point light");lg.transform.SetParent(transform,true);var l=lg.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.36f,.12f);l.intensity=2.1f;l.range=6;l.transform.position=orb.transform.position;
        }
        Box("Right turn landing",new Vector3(-43.7f,.0f,z),new Vector3(4.6f,.16f,5.8f),stone);
        Sign("TURN RIGHT",new Vector3(-44.1f,3.55f,z+1.1f),Quaternion.Euler(0,180,0));
    }
    void BuildThirdLeg(){
        // Third run: a narrower, wall-defined serpentine route. Every cross-wall has one offset opening,
        // so sprinting straight down the center cannot skip the turns.
        const float cx=-42f, width=4.2f, length=44f;const float startZ=45.4f;
        Box("Narrow random maze floor",new Vector3(cx,-.22f,startZ+length/2),new Vector3(width,.44f,length),floor);
        Box("Random maze west wall",new Vector3(cx-width/2,H/2,startZ+length/2),new Vector3(.45f,H,length),wall);
        Box("Random maze east wall",new Vector3(cx+width/2,H/2,startZ+length/2),new Vector3(.45f,H,length),wall);
        Box("Random maze ceiling",new Vector3(cx,H+.05f,startZ+length/2),new Vector3(width+.5f,.55f,length),shadow);
        for(int z=47;z<startZ+length;z+=2)for(int x=-43;x<=-41;x++)Box("Narrow maze flagstone",new Vector3(x,-.005f,z),new Vector3(1.1f,.08f,1.85f),floor);
        float[] offsets={-.92f,.88f,.18f,-.84f,.76f,-.12f,.96f,-.72f};
        int gate=0;
        for(float z=startZ+4.2f;z<startZ+length-2;z+=4.8f){
            float doorCenter=cx+offsets[gate%offsets.Length];float gap=1.18f;float left=cx-width/2,right=cx+width/2;
            float leftLen=(doorCenter-gap/2)-left, rightLen=right-(doorCenter+gap/2);
            Box("Maze crosswall - left section",new Vector3(left+leftLen/2,H/2,z),new Vector3(leftLen,H,.42f),stone);
            Box("Maze crosswall - right section",new Vector3(doorCenter+gap/2+rightLen/2,H/2,z),new Vector3(rightLen,H,.42f),stone);
            Box("Maze doorway lintel",new Vector3(doorCenter,H-.25f,z),new Vector3(gap,.5f,.5f),trim);
            Box("Maze doorway floor marker",new Vector3(doorCenter,.03f,z),new Vector3(gap,.08f,.45f),gold);
            if(gate%2==0)Box("Maze floor pressure trap",new Vector3(cx-offsets[(gate+3)%offsets.Length],.04f,z-1.4f),new Vector3(1.15f,.08f,1.05f),hazard);
            var flameObj=Ball("Maze sconce flame",new Vector3(cx+(gate%2==0?-1:1)*1.7f,3.1f,z-2.2f),new Vector3(.2f,.36f,.2f),flame);
            var lg=new GameObject("Maze sconce point light");lg.transform.SetParent(transform,true);var l=lg.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.36f,.12f);l.intensity=1.7f;l.range=4.5f;l.transform.position=flameObj.transform.position;
            gate++;
        }
        float endZ=startZ+length;
        Box("Final exit lintel",new Vector3(cx,4.55f,endZ-.2f),new Vector3(width,.55f,.65f),stone);
        Box("Final exit west post",new Vector3(cx-width/2+.2f,2.2f,endZ-.2f),new Vector3(.45f,4.4f,.65f),stone);
        Box("Final exit east post",new Vector3(cx+width/2-.2f,2.2f,endZ-.2f),new Vector3(.45f,4.4f,.65f),stone);
        // Close the world boundary behind the exit arch so the Game camera never sees the skybox.
        Box("Sealed corridor end wall",new Vector3(cx,H/2,endZ+.08f),new Vector3(width,H,.5f),wall);
        Box("Dark sealed exit panel",new Vector3(cx,2.05f,endZ-.18f),new Vector3(width-1.0f,3.6f,.12f),shadow);
        Ball("Escape beacon",new Vector3(cx,3.1f,endZ-1f),new Vector3(.5f,.7f,.22f),flame);
        Sign("ESCAPE",new Vector3(cx,4f,endZ-1.4f),Quaternion.identity);
    }
    void BuildCamera(){var go=new GameObject("Scene Preview Camera");go.transform.SetParent(transform,true);go.tag="MainCamera";var c=go.AddComponent<Camera>();go.transform.position=new Vector3(0,2.1f,-6.5f);go.transform.rotation=Quaternion.Euler(2,0,0);c.fieldOfView=72;c.farClipPlane=65;c.clearFlags=CameraClearFlags.Skybox;var marker=GameObject.CreatePrimitive(PrimitiveType.Sphere);marker.name="Camera Start Marker";marker.transform.SetParent(transform,true);marker.transform.position=new Vector3(0,.2f,-6.5f);marker.transform.localScale=Vector3.one*.4f;marker.GetComponent<Renderer>().sharedMaterial=gold;}
}
