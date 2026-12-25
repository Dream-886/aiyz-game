using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SweetOnline {
    public static class MazeScreen {
        static bool registered;
        public static void Register(){if(registered)return;registered=true;App.Screens["Maze"]=Build;}
        static void Build(RectTransform root){root.gameObject.AddComponent<MazeRuntime>().Init(root);}
        class MazeRuntime:MonoBehaviour{
            RectTransform ui;Camera cam;Transform player;Text hud,hint;Vector3 exit;float time;bool ended;readonly int size=9;readonly float cell=1.35f;readonly List<GameObject> walls=new List<GameObject>();SweetJoystick stick;
            public void Init(RectTransform r){ui=r;GunScreen.BeginWorld(r, "Maze");WorldStage.Ensure().gameObject.SetActive(false);cam=Camera.main;if(cam!=null)cam.fieldOfView=52;stick=SweetJoystick.Create(r, App.Left+10f, SweetJoystick.BottomY());BuildWorld();hud=UiKit.Label(r,"迷宫解密  ·  计时 0s",App.Left,App.Top,400,42,24,Theme.Ink,TextAnchor.MiddleCenter,true);hint=UiKit.Label(r,"走到发光出口，找到迷宫终点",App.Left,App.H-68,440,28,15,Theme.Ink,TextAnchor.MiddleCenter);UiKit.Button(r,"‹ 返回模式",App.Left,App.Top+52,160,44,()=>GunScreen.Exit(cam),false,17);UiKit.Button(r,"重新生成",App.W-App.Right-190,App.Top+52,190,44,()=>App.Instance.Show("Maze"),true,17);}
            void BuildWorld(){for(int x=-1;x<=size;x++)for(int z=-1;z<=size;z++){bool boundary=x<0||z<0||x>=size||z>=size;bool carve=(z==0)||(x==size-1); // 沿底边＋右边留一条必通的路，保证从起点一定能走到出口
                if(boundary||(!carve&&((x*17+z*31+x*z)%7==0)&&!(x==0&&z==0)&&!(x==size-1&&z==size-1))){var wall=GunScreen.Box("MazeWall",new Vector3((x-size/2f)*cell, .7f,(z-size/2f)*cell),new Vector3(cell,.9f,cell),new Color(.67f,.52f,.9f));walls.Add(wall);}}player=GunScreen.Egg("MazePlayer",new Vector3((-size/2f)*cell,.75f,(-size/2f)*cell));exit=new Vector3((size/2f-.5f)*cell,.2f,(size/2f-.5f)*cell);var goal=GameObject.CreatePrimitive(PrimitiveType.Cylinder);GunScreen.Parent(goal);goal.name="MazeExit";goal.transform.position=exit;goal.transform.localScale=new Vector3(.7f,.08f,.7f);var rr=goal.GetComponent<Renderer>();var mm=SweetMat.New(Theme.Mint);if(rr!=null&&mm!=null)rr.material=mm;}
            void OnDestroy(){GunScreen.EndWorld();if(WorldStage.Instance!=null)WorldStage.Instance.gameObject.SetActive(true);if(cam!=null){cam.transform.position=new Vector3(0f,1.2f,-10f);cam.transform.rotation=Quaternion.identity;cam.fieldOfView=40f;}}
             void Update(){if(ended)return;time+=Time.deltaTime;float x=Input.GetAxisRaw("Horizontal") + (stick!=null?stick.Value.x:0f),z=Input.GetAxisRaw("Vertical") + (stick!=null?stick.Value.y:0f);Vector3 d=new Vector3(Mathf.Clamp(x,-1f,1f),0,Mathf.Clamp(z,-1f,1f));if(d.sqrMagnitude>.01f){Vector3 next=player.position+d.normalized*2.6f*Time.deltaTime;bool blocked=false;foreach(var w in walls)if(w!=null&&Vector2.Distance(new Vector2(next.x,next.z),new Vector2(w.transform.position.x,w.transform.position.z))<.65f)blocked=true;if(!blocked){player.position=next;player.forward=d.normalized;}}if(Vector2.Distance(new Vector2(player.position.x,player.position.z),new Vector2(exit.x,exit.z))<.8f)End();if(hud!=null)hud.text="迷宫解密  ·  计时 "+Mathf.FloorToInt(time)+"s";}
            void End(){ended=true;if(hint!=null)hint.text="找到出口，用时 "+Mathf.FloorToInt(time)+"s";UiKit.Panel(ui,(App.W-500)/2,220,500,220,Color.white,Theme.Mint,24,3);UiKit.Label(ui,"迷宫完成",(App.W-440)/2,245,440,42,28,Theme.Ink,TextAnchor.MiddleCenter,true);UiKit.Label(ui,"用时："+Mathf.FloorToInt(time)+" 秒",(App.W-440)/2,295,440,32,20,Theme.Mint,TextAnchor.MiddleCenter,true);UiKit.Button(ui,"再来一局",(App.W-400)/2,345,190,54,()=>App.Instance.Show("Maze"),true,18);UiKit.Button(ui,"返回模式",(App.W-400)/2+210,345,190,54,()=>GunScreen.Exit(cam),false,18);}
        }
    }
}
