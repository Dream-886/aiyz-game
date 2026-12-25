using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    public static class StageScreen {
        static bool registered;
        public static void Register(){if(registered)return;registered=true;App.Screens["Stage"]=Build;}
        static void Build(RectTransform root){root.gameObject.AddComponent<StageRuntime>().Init(root);}
        class StageRuntime:MonoBehaviour{
            RectTransform ui;Camera cam;Transform player;Text hud,hint;float time,vy;int checkpoint;bool ended;GameObject goal;SweetJoystick stick;
            Vector3[] points={new Vector3(-5,.35f,-4),new Vector3(-2,1.5f,-1),new Vector3(1,.9f,2),new Vector3(4,1.8f,4),new Vector3(6,.7f,6)};
            public void Init(RectTransform r){ui=r;GunScreen.BeginWorld(r, "Stage");WorldStage.Ensure().gameObject.SetActive(false);cam=Camera.main;if(cam!=null)cam.fieldOfView=52;stick=SweetJoystick.Create(r, App.Left+10f, SweetJoystick.BottomY());BuildWorld();hud=UiKit.Label(r,"闯关  ·  计时 0s",App.Left,App.Top,360,42,24,Theme.Ink,TextAnchor.MiddleCenter,true);hint=UiKit.Label(r,"移动并跳上每个平台，到达终点",App.Left,App.H-68,440,28,15,Theme.Ink,TextAnchor.MiddleCenter);UiKit.Button(r,"‹ 返回模式",App.Left,App.Top+52,160,44,()=>GunScreen.Exit(cam),false,17);UiKit.CandyButton(r,"跳跃",App.W-App.Right-190,App.H-116,190,68,Jump,Theme.Yellow,Theme.YellowShade,Theme.AmberDeep,25);}
            void BuildWorld(){for(int i=0;i<points.Length;i++){var p=GunScreen.Box("Platform"+i,points[i],new Vector3(2.4f,.3f,1.8f),i%2==0?new Color(1f,.72f,.45f):new Color(.57f,.78f,1f));}goal=GameObject.CreatePrimitive(PrimitiveType.Sphere);GunScreen.Parent(goal);goal.name="GoalStar";goal.transform.position=points[points.Length-1]+Vector3.up*1.2f;goal.transform.localScale=Vector3.one*.55f;var rr=goal.GetComponent<Renderer>();var mm=SweetMat.New(Theme.Yellow);if(rr!=null&&mm!=null)rr.material=mm;player=GunScreen.Egg("StagePlayer",points[0]+Vector3.up*.85f);}
            void OnDestroy(){GunScreen.EndWorld();if(WorldStage.Instance!=null)WorldStage.Instance.gameObject.SetActive(true);if(cam!=null){cam.transform.position=new Vector3(0f,1.2f,-10f);cam.transform.rotation=Quaternion.identity;cam.fieldOfView=40f;}}
             void Update(){if(ended)return;time+=Time.deltaTime;float x=Input.GetAxisRaw("Horizontal") + (stick!=null?stick.Value.x:0f),z=Input.GetAxisRaw("Vertical") + (stick!=null?stick.Value.y:0f);Vector3 d=new Vector3(Mathf.Clamp(x,-1f,1f),0,Mathf.Clamp(z,-1f,1f));if(d.sqrMagnitude>.01f){player.position+=d.normalized*3f*Time.deltaTime;player.forward=d.normalized;}if(player.position.y>.8f){vy-=12f*Time.deltaTime;player.position+=Vector3.up*vy*Time.deltaTime;}if(player.position.y<-.4f){player.position=points[checkpoint]+Vector3.up*.85f;vy=0;}for(int i=checkpoint+1;i<points.Length;i++)if(Vector3.Distance(player.position,points[i])<1.3f)checkpoint=i;if(Vector3.Distance(player.position,points[points.Length-1])<1.4f)End();if(hud!=null)hud.text="闯关  ·  计时 "+Mathf.FloorToInt(time)+"s   进度 "+(checkpoint+1)+"/"+points.Length;}
            void Jump(){if(player!=null&&player.position.y<=points[checkpoint].y+1.1f)vy=6.5f;}
            void End(){ended=true;if(hint!=null)hint.text="到达终点，用时 "+Mathf.FloorToInt(time)+"s";UiKit.Panel(ui,(App.W-500)/2,220,500,220,Color.white,Theme.Mint,24,3);UiKit.Label(ui,"闯关完成",(App.W-440)/2,245,440,42,28,Theme.Ink,TextAnchor.MiddleCenter,true);UiKit.Label(ui,"用时："+Mathf.FloorToInt(time)+" 秒",(App.W-440)/2,295,440,32,20,Theme.Mint,TextAnchor.MiddleCenter,true);UiKit.Button(ui,"再来一局",(App.W-400)/2,345,190,54,()=>App.Instance.Show("Stage"),true,18);UiKit.Button(ui,"返回模式",(App.W-400)/2+210,345,190,54,()=>GunScreen.Exit(cam),false,18);}
        }
    }
}
